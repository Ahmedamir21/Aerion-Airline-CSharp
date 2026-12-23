namespace Aerion.Pages.Staff;

// Flight row displayed on the staff flight-status page.
public class FlightStatusRow
{
    public int Id { get; set; }
    public string Number { get; set; } = "";
    public string Route { get; set; } = "";
    public DateTime Dep { get; set; }
    public string Status { get; set; } = "";
}

// Passenger row displayed for a selected flight.
public class PassengerRow
{
    public string Name { get; set; } = "";
    public string Passport { get; set; } = "";
    public string Seat { get; set; } = "";
    public string Status { get; set; } = "";
}

// Staff page for viewing flights and updating their status.
public class FlightStatusModel : AppPage
{
    // Inject the database helper through the base page model.
    public FlightStatusModel(Db db) : base(db) { }

    // Restrict flight status tools to staff members.
    protected override string[] AllowedRoles => new[] { "staff" };

    // Recent and upcoming flights shown in the flight list.
    public List<FlightStatusRow> Flights { get; set; } = new();
    // Passengers on the selected flight.
    public List<PassengerRow> Passengers { get; set; } = new();
    // Selected flight identifier taken from the query string.
    [BindProperty(SupportsGet = true)] public int? List { get; set; }

    // Load recent flights and, when selected, the passengers on that flight.
    public void OnGet()
    {
        // Query flights from the last day onward.
        DataTable flights = Db.Select(
            "SELECT TOP 60 f.FlightID, f.FlightNumber, a.Code + N' → ' + b.Code AS Route, f.DepartureDateTime, f.Status FROM Flight f " +
            "JOIN Route r ON r.RouteID = f.RouteID JOIN Airport a ON a.AirportID = r.DepAirportID JOIN Airport b ON b.AirportID = r.ArrAirportID " +
            "WHERE f.DepartureDateTime > DATEADD(day, -1, SYSDATETIME()) ORDER BY f.DepartureDateTime");
        // Map each flight row for the page list.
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

        // Load passengers when a flight is selected.
        if (List != null)
        {
            // Bind the selected flight identifier.
            Dictionary<string, object?> ps = new Dictionary<string, object?>();
            ps.Add("@f", List);
            // Query active passengers and seats for the selected flight.
            DataTable passengers = Db.Select(
                "SELECT p.Name, p.Passport, t.SeatNumber AS Seat, t.Status FROM Ticket t JOIN Booking b ON b.BookingID = t.BookingID " +
                "JOIN Person p ON p.PersonID = b.PassengerID WHERE t.FlightID = @f AND t.Status <> 'cancelled' ORDER BY LEN(t.SeatNumber), t.SeatNumber", ps);
            // Map each passenger row for the selected flight.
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

    // Validate and update the status of a flight.
    public IActionResult OnPostStatus(int id, string status)
    {
        // Accept only the supported flight status values.
        if (status != "on time" && status != "delayed" && status != "cancelled") { Err("Invalid status."); return RedirectToPage(); }
        // Bind the new status and flight identifier.
        Dictionary<string, object?> ps = new Dictionary<string, object?>();
        ps.Add("@s", status);
        ps.Add("@f", id);
        // Update the flight status and report success.
        Db.Execute("UPDATE Flight SET Status = @s WHERE FlightID = @f", ps);
        Ok("Flight status updated.");
        // Return to the flight-status page.
        return RedirectToPage();
    }
}
