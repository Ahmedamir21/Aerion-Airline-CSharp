namespace Aerion.Pages.Admin;

public class RouteOption
{
    public int Id { get; set; }
    public string Text { get; set; } = "";
}

public class AircraftOption
{
    public int Id { get; set; }
    public string Text { get; set; } = "";
    public int Seats { get; set; }
}

public class AdminFlightRow
{
    public int Id { get; set; }
    public string Number { get; set; } = "";
    public string Route { get; set; } = "";
    public DateTime Dep { get; set; }
    public DateTime Arr { get; set; }
    public string Status { get; set; } = "";
    public string Plane { get; set; } = "";
    public int RouteId { get; set; }
    public int PlaneId { get; set; }
}

public class FlightsModel : AppPage
{
    public FlightsModel(Db db) : base(db) { }
    protected override string[] AllowedRoles => new[] { "admin" };

    [BindProperty] public int? EditId { get; set; }
    [BindProperty] public int RouteId { get; set; }
    [BindProperty] public int AircraftId { get; set; }
    [BindProperty] public string FlightNumber { get; set; } = "";
    [BindProperty] public DateTime Departure { get; set; } = DateTime.Today.AddDays(1).AddHours(9);
    [BindProperty] public DateTime Arrival { get; set; } = DateTime.Today.AddDays(1).AddHours(12);

    public List<RouteOption> Routes { get; set; } = new();
    public List<AircraftOption> Aircraft { get; set; } = new();
    public List<AdminFlightRow> Flights { get; set; } = new();

    public void OnGet(int? edit)
    {
        Load();
        if (edit != null)
        {
            AdminFlightRow? found = null;
            foreach (AdminFlightRow flight in Flights)
            {
                if (flight.Id == edit) found = flight;
            }
            if (found != null)
            {
                EditId = found.Id; RouteId = found.RouteId; AircraftId = found.PlaneId; FlightNumber = found.Number; Departure = found.Dep; Arrival = found.Arr;
            }
        }
    }

    public IActionResult OnPost()
    {
        if (string.IsNullOrWhiteSpace(FlightNumber) || FlightNumber.Length > 10) Err("Enter a flight number (up to 10 characters).");
        else if (Arrival <= Departure) Err("Arrival must be after departure.");
        else if (EditId == null)
        {
            if (Departure <= DateTime.Now) { Err("Departure must be in the future."); return RedirectToPage(); }

            Dictionary<string, object?> psAircraft = new Dictionary<string, object?>();
            psAircraft.Add("@a", AircraftId);
            int seats = Db.Int("SELECT SeatCount FROM Aircraft WHERE AircraftID = @a", psAircraft);

            Dictionary<string, object?> psRoute = new Dictionary<string, object?>();
            psRoute.Add("@r", RouteId);
            if (seats == 0 || Db.Int("SELECT COUNT(*) FROM Route WHERE RouteID = @r", psRoute) == 0) { Err("Choose a valid route and aircraft."); return RedirectToPage(); }
            // Seats are created from the aircraft size, so the cabin map always matches the plane.
            Seeder.AddFlight(Db, RouteId, AircraftId, seats, FlightNumber.Trim().ToUpper(), Departure, Arrival);
            Ok("Flight added with its seats.");
        }
        else
        {
            // The aircraft is not changed after seats exist; times, number and route can be.
            Dictionary<string, object?> ps = new Dictionary<string, object?>();
            ps.Add("@r", RouteId);
            ps.Add("@n", FlightNumber.Trim().ToUpper());
            ps.Add("@d", Departure);
            ps.Add("@a", Arrival);
            ps.Add("@f", EditId);
            Db.Execute("UPDATE Flight SET RouteID=@r, FlightNumber=@n, DepartureDateTime=@d, ArrivalDateTime=@a WHERE FlightID=@f", ps);
            Ok("Flight updated.");
        }
        return RedirectToPage();
    }

    private void Load()
    {
        DataTable routes = Db.Select("SELECT r.RouteID, a.City + N' (' + a.Code + N') → ' + b.City + ' (' + b.Code + ')' AS T FROM Route r JOIN Airport a ON a.AirportID = r.DepAirportID JOIN Airport b ON b.AirportID = r.ArrAirportID ORDER BY a.City, b.City");
        foreach (DataRow row in routes.Rows)
        {
            RouteOption option = new RouteOption();
            option.Id = Row.Int(row, "RouteID");
            option.Text = Row.Str(row, "T");
            Routes.Add(option);
        }

        DataTable aircraft = Db.Select("SELECT AircraftID, Model + ' #' + CAST(AircraftID AS NVARCHAR(10)) AS T, SeatCount FROM Aircraft");
        foreach (DataRow row in aircraft.Rows)
        {
            AircraftOption option = new AircraftOption();
            option.Id = Row.Int(row, "AircraftID");
            option.Text = Row.Str(row, "T");
            option.Seats = Row.Int(row, "SeatCount");
            Aircraft.Add(option);
        }

        DataTable flights = Db.Select(
            "SELECT TOP 80 f.FlightID, f.FlightNumber, a.Code + N' → ' + b.Code AS Route, f.DepartureDateTime, f.ArrivalDateTime, f.Status, ac.Model, f.RouteID, f.AircraftID " +
            "FROM Flight f JOIN Route r ON r.RouteID = f.RouteID JOIN Airport a ON a.AirportID = r.DepAirportID JOIN Airport b ON b.AirportID = r.ArrAirportID " +
            "JOIN Aircraft ac ON ac.AircraftID = f.AircraftID ORDER BY f.DepartureDateTime DESC");
        foreach (DataRow row in flights.Rows)
        {
            AdminFlightRow flight = new AdminFlightRow();
            flight.Id = Row.Int(row, "FlightID");
            flight.Number = Row.Str(row, "FlightNumber");
            flight.Route = Row.Str(row, "Route");
            flight.Dep = Row.Date(row, "DepartureDateTime");
            flight.Arr = Row.Date(row, "ArrivalDateTime");
            flight.Status = Row.Str(row, "Status");
            flight.Plane = Row.Str(row, "Model");
            flight.RouteId = Row.Int(row, "RouteID");
            flight.PlaneId = Row.Int(row, "AircraftID");
            Flights.Add(flight);
        }
    }
}
