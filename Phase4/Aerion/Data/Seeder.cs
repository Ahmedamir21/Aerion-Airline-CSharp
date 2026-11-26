namespace Aerion.Data;

// First run only: makes sure the fare classes and the first admin exist.
// The sample data (airports, flights, bookings ...) comes from Database/02_AirlineDB_Data.sql.
public static class Seeder
{
    public static void Run(Db db, IConfiguration config, bool isDevelopment)
    {
        if (db.Int("SELECT COUNT(*) FROM FareClass") == 0)
            db.Execute("INSERT INTO FareClass (ClassName, MilesRate) VALUES ('Economy',1),('Business',2)");

        if (db.Int("SELECT COUNT(*) FROM UserAccount") > 0) return;

        // Only the first admin is created by hand. The password comes from configuration (Seed:AdminPassword).
        // Without it a random one is generated and printed once, so no default password exists.
        string adminPassword = config["Seed:AdminPassword"] ?? "";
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
        db.InTransaction(tx =>
        {
            int id = Convert.ToInt32(tx.Scalar(
                "INSERT INTO Flight (FlightNumber, DepartureDateTime, ArrivalDateTime, RouteID, AircraftID) OUTPUT INSERTED.FlightID VALUES (@n,@d,@t,@r,@a)",
                ("@n", flightNumber), ("@d", dep), ("@t", arr), ("@r", routeId), ("@a", aircraftId)));
            foreach (var (seat, cls) in SeatLayout.SeatList(totalSeats))
                tx.Execute("INSERT INTO Seat (FlightID, SeatNumber, FareClassID) SELECT @f, @s, FareClassID FROM FareClass WHERE ClassName=@c",
                    ("@f", id), ("@s", seat), ("@c", cls));
            return id;
        });
    }

    // Staff or admin: user account + person + employee. Returns the PersonID.
    public static int AddUser(Db db, string username, string password, string role, string name, string position)
    {
        return db.InTransaction(tx =>
        {
            int uid = Convert.ToInt32(tx.Scalar("INSERT INTO UserAccount (Username, PasswordHash, Role) OUTPUT INSERTED.UserID VALUES (@u,@p,@r)",
                ("@u", username), ("@p", Security.Hash(password)), ("@r", role)));
            int pid = Convert.ToInt32(tx.Scalar("INSERT INTO Person (Name, UserID) OUTPUT INSERTED.PersonID VALUES (@n,@u)", ("@n", name), ("@u", uid)));
            tx.Execute("INSERT INTO Employee (PersonID, Position) VALUES (@p,@pos)", ("@p", pid), ("@pos", position));
            return pid;
        });
    }

    // Sign up: user account + person + passenger + loyalty account. Returns the PersonID.
    public static int AddPassenger(Db db, string username, string password, string name, string passport, string? contact)
    {
        return db.InTransaction(tx =>
        {
            int uid = Convert.ToInt32(tx.Scalar("INSERT INTO UserAccount (Username, PasswordHash, Role) OUTPUT INSERTED.UserID VALUES (@u,@p,'passenger')",
                ("@u", username), ("@p", Security.Hash(password))));
            int pid = Convert.ToInt32(tx.Scalar("INSERT INTO Person (Name, Passport, Contact, UserID) OUTPUT INSERTED.PersonID VALUES (@n,@pp,@c,@u)",
                ("@n", name), ("@pp", passport), ("@c", contact), ("@u", uid)));
            tx.Execute("INSERT INTO Passenger (PersonID) VALUES (@p)", ("@p", pid));
            tx.Execute("INSERT INTO LoyaltyAccount (PassengerID, MilesBalance) VALUES (@p,0)", ("@p", pid));
            return pid;
        });
    }

    // Staff or admin who wants to fly: the person already exists, so only the passport and the passenger rows are added.
    public static void AddPassengerProfile(Db db, int personId, string passport, string? contact)
    {
        db.InTransaction(tx =>
        {
            tx.Execute("UPDATE Person SET Passport = @pp, Contact = COALESCE(@c, Contact) WHERE PersonID = @p", ("@pp", passport), ("@c", contact), ("@p", personId));
            tx.Execute("INSERT INTO Passenger (PersonID) VALUES (@p)", ("@p", personId));
            tx.Execute("INSERT INTO LoyaltyAccount (PassengerID, MilesBalance) VALUES (@p,0)", ("@p", personId));
            return 0;
        });
    }
}
