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
        Dictionary<string, object?> psFlight = new Dictionary<string, object?>();
        psFlight.Add("@n", flightNumber);
        psFlight.Add("@d", dep);
        psFlight.Add("@t", arr);
        psFlight.Add("@r", routeId);
        psFlight.Add("@a", aircraftId);
        int id = Convert.ToInt32(db.Scalar(
            "INSERT INTO Flight (FlightNumber, DepartureDateTime, ArrivalDateTime, RouteID, AircraftID) " +
            "VALUES (@n,@d,@t,@r,@a); SELECT CAST(SCOPE_IDENTITY() AS INT);", psFlight));

        foreach (SeatInfo seat in SeatLayout.SeatList(totalSeats))
        {
            Dictionary<string, object?> psSeat = new Dictionary<string, object?>();
            psSeat.Add("@f", id);
            psSeat.Add("@s", seat.Number);
            psSeat.Add("@c", seat.ClassName);
            db.Execute("INSERT INTO Seat (FlightID, SeatNumber, FareClassID) SELECT @f, @s, FareClassID FROM FareClass WHERE ClassName=@c", psSeat);
        }
    }

    // Staff or admin: user account + person + employee. Returns the PersonID.
    public static int AddUser(Db db, string username, string password, string role, string name, string position)
    {
        Dictionary<string, object?> psUser = new Dictionary<string, object?>();
        psUser.Add("@u", username);
        psUser.Add("@p", Security.Hash(password));
        psUser.Add("@r", role);
        int uid = Convert.ToInt32(db.Scalar(
            "INSERT INTO UserAccount (Username, PasswordHash, Role) VALUES (@u,@p,@r); SELECT CAST(SCOPE_IDENTITY() AS INT);", psUser));

        Dictionary<string, object?> psPerson = new Dictionary<string, object?>();
        psPerson.Add("@n", name);
        psPerson.Add("@u", uid);
        int pid = Convert.ToInt32(db.Scalar(
            "INSERT INTO Person (Name, UserID) VALUES (@n,@u); SELECT CAST(SCOPE_IDENTITY() AS INT);", psPerson));

        Dictionary<string, object?> psEmployee = new Dictionary<string, object?>();
        psEmployee.Add("@p", pid);
        psEmployee.Add("@pos", position);
        db.Execute("INSERT INTO Employee (PersonID, Position) VALUES (@p,@pos)", psEmployee);

        return pid;
    }

    // Sign up: user account + person + passenger + loyalty account. Returns the PersonID.
    public static int AddPassenger(Db db, string username, string password, string name, string passport, string? contact)
    {
        Dictionary<string, object?> psUser = new Dictionary<string, object?>();
        psUser.Add("@u", username);
        psUser.Add("@p", Security.Hash(password));
        int uid = Convert.ToInt32(db.Scalar(
            "INSERT INTO UserAccount (Username, PasswordHash, Role) VALUES (@u,@p,'passenger'); SELECT CAST(SCOPE_IDENTITY() AS INT);", psUser));

        Dictionary<string, object?> psPerson = new Dictionary<string, object?>();
        psPerson.Add("@n", name);
        psPerson.Add("@pp", passport);
        psPerson.Add("@c", contact);
        psPerson.Add("@u", uid);
        int pid = Convert.ToInt32(db.Scalar(
            "INSERT INTO Person (Name, Passport, Contact, UserID) VALUES (@n,@pp,@c,@u); SELECT CAST(SCOPE_IDENTITY() AS INT);", psPerson));

        Dictionary<string, object?> psPassenger = new Dictionary<string, object?>();
        psPassenger.Add("@p", pid);
        db.Execute("INSERT INTO Passenger (PersonID) VALUES (@p)", psPassenger);
        db.Execute("INSERT INTO LoyaltyAccount (PassengerID, MilesBalance) VALUES (@p,0)", psPassenger);

        return pid;
    }

    // Staff or admin who wants to fly: the person already exists, so only the passport and the passenger rows are added.
    public static void AddPassengerProfile(Db db, int personId, string passport, string? contact)
    {
        Dictionary<string, object?> psPerson = new Dictionary<string, object?>();
        psPerson.Add("@pp", passport);
        psPerson.Add("@c", contact);
        psPerson.Add("@p", personId);
        db.Execute("UPDATE Person SET Passport = @pp, Contact = COALESCE(@c, Contact) WHERE PersonID = @p", psPerson);

        Dictionary<string, object?> psPassenger = new Dictionary<string, object?>();
        psPassenger.Add("@p", personId);
        db.Execute("INSERT INTO Passenger (PersonID) VALUES (@p)", psPassenger);
        db.Execute("INSERT INTO LoyaltyAccount (PassengerID, MilesBalance) VALUES (@p,0)", psPassenger);
    }
}
