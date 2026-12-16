namespace Aerion.Pages.Staff;

public class FlightStatusRow
{
    public int Id { get; set; }
    public string Number { get; set; } = "";
    public string Route { get; set; } = "";
    public DateTime Dep { get; set; }
    public string Status { get; set; } = "";
}

public class PassengerRow
{
    public string Name { get; set; } = "";
    public string Passport { get; set; } = "";
    public string Seat { get; set; } = "";
    public string Status { get; set; } = "";
}

public class FlightStatusModel : AppPage
{
    public FlightStatusModel(Db db) : base(db) { }

    protected override string[] AllowedRoles => new[] { "staff" };

    public List<FlightStatusRow> Flights { get; set; } = new();
    public List<PassengerRow> Passengers { get; set; } = new();
    [BindProperty(SupportsGet = true)] public int? List { get; set; }

    public void OnGet()
    {
        DataTable flights = Db.Select(
            "SELECT TOP 60 f.FlightID, f.FlightNumber, a.Code + N' → ' + b.Code AS Route, f.DepartureDateTime, f.Status FROM Flight f " +
            "JOIN Route r ON r.RouteID = f.RouteID JOIN Airport a ON a.AirportID = r.DepAirportID JOIN Airport b ON b.AirportID = r.ArrAirportID " +
            "WHERE f.DepartureDateTime > DATEADD(day, -1, SYSDATETIME()) ORDER BY f.DepartureDateTime");
        foreach (DataRow row in flights.Rows)
        {
            FlightStatusRow flight = new FlightStatusRow();
            flight.Id = Row.Int(row, "FlightID");
            flight.Number = Row.Str(row, "FlightNumber");
            flight.Route = Row.Str(row, "Route");
            flight.Dep = Row.Date(row, "DepartureDateTime");
            flight.Status = Row.Str(row, "Status");
            Flights.Add(flight);
        }

        if (List != null)
        {
            Dictionary<string, object?> ps = new Dictionary<string, object?>();
            ps.Add("@f", List);
            DataTable passengers = Db.Select(
                "SELECT p.Name, p.Passport, t.SeatNumber AS Seat, t.Status FROM Ticket t JOIN Booking b ON b.BookingID = t.BookingID " +
                "JOIN Person p ON p.PersonID = b.PassengerID WHERE t.FlightID = @f AND t.Status <> 'cancelled' ORDER BY LEN(t.SeatNumber), t.SeatNumber", ps);
            foreach (DataRow row in passengers.Rows)
            {
                PassengerRow passenger = new PassengerRow();
                passenger.Name = Row.Str(row, "Name");
                passenger.Passport = Row.Str(row, "Passport");
                passenger.Seat = Row.Str(row, "Seat");
                passenger.Status = Row.Str(row, "Status");
                Passengers.Add(passenger);
            }
        }
    }

    public IActionResult OnPostStatus(int id, string status)
    {
        if (status != "on time" && status != "delayed" && status != "cancelled") { Err("Invalid status."); return RedirectToPage(); }
        Dictionary<string, object?> ps = new Dictionary<string, object?>();
        ps.Add("@s", status);
        ps.Add("@f", id);
        Db.Execute("UPDATE Flight SET Status = @s WHERE FlightID = @f", ps);
        Ok("Flight status updated.");
        return RedirectToPage();
    }
}
