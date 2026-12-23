namespace Aerion.Data;

// First run only: makes sure the fare classes and the first admin exist.
// The sample data (airports, flights, bookings ...) comes from Database/02_AirlineDB_Data.sql.
public static class Seeder
{
    // Seeds the two fare classes and creates the first admin when the database is empty.
    public static void Run(Db db, IConfiguration config, bool isDevelopment)
    {
        // Make sure the two fare classes exist before any flight seats reference them.
        if (db.Int("SELECT COUNT(*) FROM FareClass") == 0)
            db.Execute("INSERT INTO FareClass (ClassName, MilesRate) VALUES ('Economy',1),('Business',2)");

        // Stop when at least one account already exists (the database was seeded before).
        if (db.Int("SELECT COUNT(*) FROM UserAccount") > 0) return;

        // Only the first admin is created by hand. The password comes from configuration (Seed:AdminPassword).
        // Without it a random one is generated and printed once, so no default password exists.
        string adminPassword = config["Seed:AdminPassword"] ?? "";
        // Generate a one-time random password when no strong configured password is given.
        if (adminPassword.Length < 10)
        {
            adminPassword = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(12)).Replace('+', 'A').Replace('/', 'B');
            Console.WriteLine("FIRST ADMIN: username admin1, password " + adminPassword + " (change it after logging in)");
        }
        AddUser(db, "admin1", adminPassword, "admin", "Aerion Admin", "Administrator");
    }

    // A flight comes with one Seat row per seat of its aircraft, so the cabin map always matches the plane.
    public static void AddFlight(Db db, int routeId, int aircraftId, int totalSeats, string flightNumber, DateTime dep, DateTime arr)
    {
        DbTransaction tx = db.BeginTransaction();
        // Insert the flight and all its seats as one transaction.
        try
        {
            // Insert the flight row and read the generated FlightID.
            Dictionary<string, object?> psFlight = new Dictionary<string, object?>();
            psFlight.Add("@n", flightNumber);
            psFlight.Add("@d", dep);
            psFlight.Add("@t", arr);
            psFlight.Add("@r", routeId);
            psFlight.Add("@a", aircraftId);
            int id = Convert.ToInt32(tx.Scalar(
                "INSERT INTO Flight (FlightNumber, DepartureDateTime, ArrivalDateTime, RouteID, AircraftID) OUTPUT INSERTED.FlightID VALUES (@n,@d,@t,@r,@a)",
                psFlight));

            // Add one seat row for every seat in the aircraft layout.
            foreach (SeatInfo seat in SeatLayout.SeatList(totalSeats))
            {
                Dictionary<string, object?> psSeat = new Dictionary<string, object?>();
                psSeat.Add("@f", id);
                psSeat.Add("@s", seat.Number);
                psSeat.Add("@c", seat.ClassName);
                tx.Execute("INSERT INTO Seat (FlightID, SeatNumber, FareClassID) SELECT @f, @s, FareClassID FROM FareClass WHERE ClassName=@c", psSeat);
            }

            // Save the flight and its seats together.
            tx.Commit();
        }
        // Undo everything when any insert fails.
        catch
        {
            tx.Rollback();
            throw;
        }
        // Always close the transaction connection.
        finally
        {
            tx.Close();
        }
    }

    // Staff or admin: user account + person + employee. Returns the PersonID.
    public static int AddUser(Db db, string username, string password, string role, string name, string position)
    {
        DbTransaction tx = db.BeginTransaction();
        // Create the account, person and employee rows in one transaction.
        try
        {
            // Insert the login account with its hashed password and read the new UserID.
            Dictionary<string, object?> psUser = new Dictionary<string, object?>();
            psUser.Add("@u", username);
            psUser.Add("@p", Security.Hash(password));
            psUser.Add("@r", role);
            int uid = Convert.ToInt32(tx.Scalar("INSERT INTO UserAccount (Username, PasswordHash, Role) OUTPUT INSERTED.UserID VALUES (@u,@p,@r)", psUser));

            // Insert the person linked to the account and read the new PersonID.
            Dictionary<string, object?> psPerson = new Dictionary<string, object?>();
            psPerson.Add("@n", name);
            psPerson.Add("@u", uid);
            int pid = Convert.ToInt32(tx.Scalar("INSERT INTO Person (Name, UserID) OUTPUT INSERTED.PersonID VALUES (@n,@u)", psPerson));

            // Insert the employee row for the same person.
            Dictionary<string, object?> psEmployee = new Dictionary<string, object?>();
            psEmployee.Add("@p", pid);
            psEmployee.Add("@pos", position);
            tx.Execute("INSERT INTO Employee (PersonID, Position) VALUES (@p,@pos)", psEmployee);

            // Save all three rows together and return the PersonID.
            tx.Commit();
            return pid;
        }
        // Undo everything when any insert fails.
        catch
        {
            tx.Rollback();
            throw;
        }
        // Always close the transaction connection.
        finally
        {
            tx.Close();
        }
    }

    // Sign up: user account + person + passenger + loyalty account. Returns the PersonID.
    public static int AddPassenger(Db db, string username, string password, string name, string passport, string? contact)
    {
        DbTransaction tx = db.BeginTransaction();
        // Create the account, person, passenger and loyalty rows in one transaction.
        try
        {
            // Insert the login account with the passenger role and read the new UserID.
            Dictionary<string, object?> psUser = new Dictionary<string, object?>();
            psUser.Add("@u", username);
            psUser.Add("@p", Security.Hash(password));
            int uid = Convert.ToInt32(tx.Scalar("INSERT INTO UserAccount (Username, PasswordHash, Role) OUTPUT INSERTED.UserID VALUES (@u,@p,'passenger')", psUser));

            // Insert the person row linked to the account and read the new PersonID.
            Dictionary<string, object?> psPerson = new Dictionary<string, object?>();
            psPerson.Add("@n", name);
            psPerson.Add("@pp", passport);
            psPerson.Add("@c", contact);
            psPerson.Add("@u", uid);
            int pid = Convert.ToInt32(tx.Scalar("INSERT INTO Person (Name, Passport, Contact, UserID) OUTPUT INSERTED.PersonID VALUES (@n,@pp,@c,@u)", psPerson));

            // Add the passenger profile and an empty loyalty account for this person.
            Dictionary<string, object?> psPassenger = new Dictionary<string, object?>();
            psPassenger.Add("@p", pid);
            tx.Execute("INSERT INTO Passenger (PersonID) VALUES (@p)", psPassenger);
            tx.Execute("INSERT INTO LoyaltyAccount (PassengerID, MilesBalance) VALUES (@p,0)", psPassenger);

            // Save all rows together and return the PersonID.
            tx.Commit();
            return pid;
        }
        // Undo everything when any insert fails.
        catch
        {
            tx.Rollback();
            throw;
        }
        // Always close the transaction connection.
        finally
        {
            tx.Close();
        }
    }

    // Staff or admin who wants to fly: the person already exists, so only the passport and the passenger rows are added.
    public static void AddPassengerProfile(Db db, int personId, string passport, string? contact)
    {
        DbTransaction tx = db.BeginTransaction();
        // Update the existing person and add the passenger rows in one transaction.
        try
        {
            // Save the passport and contact on the existing person row.
            Dictionary<string, object?> psPerson = new Dictionary<string, object?>();
            psPerson.Add("@pp", passport);
            psPerson.Add("@c", contact);
            psPerson.Add("@p", personId);
            tx.Execute("UPDATE Person SET Passport = @pp, Contact = COALESCE(@c, Contact) WHERE PersonID = @p", psPerson);

            // Add the passenger profile and an empty loyalty account for this person.
            Dictionary<string, object?> psPassenger = new Dictionary<string, object?>();
            psPassenger.Add("@p", personId);
            tx.Execute("INSERT INTO Passenger (PersonID) VALUES (@p)", psPassenger);
            tx.Execute("INSERT INTO LoyaltyAccount (PassengerID, MilesBalance) VALUES (@p,0)", psPassenger);

            // Save the update and new rows together.
            tx.Commit();
        }
        // Undo everything when any statement fails.
        catch
        {
            tx.Rollback();
            throw;
        }
        // Always close the transaction connection.
        finally
        {
            tx.Close();
        }
    }
}
