namespace Aerion.Pages.Admin;

// Dropdown option for a route.
public class RouteOption
{
    public int Id { get; set; }
    public string Text { get; set; } = "";
}

// Dropdown option for an aircraft, including its seat count.
public class AircraftOption
{
    public int Id { get; set; }
    public string Text { get; set; } = "";
    public int Seats { get; set; }
}

// Flight row displayed in the admin flight table.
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

// Admin page for listing, creating and editing flights.
public class FlightsModel : AppPage
{
    // Inject the database helper through the base page model.
    public FlightsModel(Db db) : base(db) { }
    // Restrict flight management to administrators.
    protected override string[] AllowedRoles => new[] { "admin" };

    // Flight being edited, or null when creating a new flight.
    [BindProperty] public int? EditId { get; set; }
    // Selected route for the flight form.
    [BindProperty] public int RouteId { get; set; }
    // Selected aircraft for the flight form.
    [BindProperty] public int AircraftId { get; set; }
    // Flight number entered in the form.
    [BindProperty] public string FlightNumber { get; set; } = "";
    // Scheduled departure time.
    [BindProperty] public DateTime Departure { get; set; } = DateTime.Today.AddDays(1).AddHours(9);
    // Scheduled arrival time.
    [BindProperty] public DateTime Arrival { get; set; } = DateTime.Today.AddDays(1).AddHours(12);

    // Routes available in the form dropdown.
    public List<RouteOption> Routes { get; set; } = new();
    // Aircraft available in the form dropdown.
    public List<AircraftOption> Aircraft { get; set; } = new();
    // Recent flights shown in the admin table.
    public List<AdminFlightRow> Flights { get; set; } = new();

    // Load form options and populate the form when editing an existing flight.
    public void OnGet(int? edit)
    {
        // Load routes, aircraft and recent flights.
        Load();
        // Populate the form when an edit identifier was supplied.
        if (edit != null)
        {
            // Find the requested flight in the loaded list.
            AdminFlightRow? found = null;
            // Scan the flight list for the requested identifier.
            foreach (AdminFlightRow flight in Flights)
            {
                // Remember the matching flight when found.
                if (flight.Id == edit) found = flight;
            }
            // Copy the flight values into the form when found.
            if (found != null)
            {
                EditId = found.Id; RouteId = found.RouteId; AircraftId = found.PlaneId; FlightNumber = found.Number; Departure = found.Dep; Arrival = found.Arr;
            }
        }
    }

    // Validate the form and create a new flight or update the selected one.
    public IActionResult OnPost()
    {
        // Reject a missing or overly long flight number.
        if (string.IsNullOrWhiteSpace(FlightNumber) || FlightNumber.Length > 10) Err("Enter a flight number (up to 10 characters).");
        // Reject an arrival that is not after departure.
        else if (Arrival <= Departure) Err("Arrival must be after departure.");
        // Create a new flight when no edit identifier is present.
        else if (EditId == null)
        {
            // Require the new flight to depart in the future.
            if (Departure <= DateTime.Now) { Err("Departure must be in the future."); return RedirectToPage(); }

            // Look up the selected aircraft's seat count.
            Dictionary<string, object?> psAircraft = new Dictionary<string, object?>();
            psAircraft.Add("@a", AircraftId);
            int seats = Db.Int("SELECT SeatCount FROM Aircraft WHERE AircraftID = @a", psAircraft);

            // Verify that the selected route exists.
            Dictionary<string, object?> psRoute = new Dictionary<string, object?>();
            psRoute.Add("@r", RouteId);
            // Reject a missing aircraft or route.
            if (seats == 0 || Db.Int("SELECT COUNT(*) FROM Route WHERE RouteID = @r", psRoute) == 0) { Err("Choose a valid route and aircraft."); return RedirectToPage(); }
            // Seats are created from the aircraft size, so the cabin map always matches the plane.
            Seeder.AddFlight(Db, RouteId, AircraftId, seats, FlightNumber.Trim().ToUpper(), Departure, Arrival);
            Ok("Flight added with its seats.");
        }
        // Update an existing flight when an edit identifier is present.
        else
        {
            // The aircraft is not changed after seats exist; times, number and route can be.
            Dictionary<string, object?> ps = new Dictionary<string, object?>();
            ps.Add("@r", RouteId);
            ps.Add("@n", FlightNumber.Trim().ToUpper());
            ps.Add("@d", Departure);
            ps.Add("@a", Arrival);
            ps.Add("@f", EditId);
            // Update the editable flight fields and report success.
            Db.Execute("UPDATE Flight SET RouteID=@r, FlightNumber=@n, DepartureDateTime=@d, ArrivalDateTime=@a WHERE FlightID=@f", ps);
            Ok("Flight updated.");
        }
        // Return to the flights page after handling the post.
        return RedirectToPage();
    }

    // Load route, aircraft and flight data into the page lists.
    private void Load()
    {
        // Query routes with readable departure and arrival labels.
        DataTable routes = Db.Select("SELECT r.RouteID, a.City + N' (' + a.Code + N') → ' + b.City + ' (' + b.Code + ')' AS T FROM Route r JOIN Airport a ON a.AirportID = r.DepAirportID JOIN Airport b ON b.AirportID = r.ArrAirportID ORDER BY a.City, b.City");
        // Map each route row into a dropdown option.
        foreach (DataRow row in routes.Rows)
        {
            RouteOption option = new RouteOption();
            option.Id = Row.Int(row, "RouteID");
            option.Text = Row.Str(row, "T");
            Routes.Add(option);
        }

        // Query aircraft with labels and seat counts.
        DataTable aircraft = Db.Select("SELECT AircraftID, Model + ' #' + CAST(AircraftID AS NVARCHAR(10)) AS T, SeatCount FROM Aircraft");
        // Map each aircraft row into a dropdown option.
        foreach (DataRow row in aircraft.Rows)
        {
            AircraftOption option = new AircraftOption();
            option.Id = Row.Int(row, "AircraftID");
            option.Text = Row.Str(row, "T");
            option.Seats = Row.Int(row, "SeatCount");
            Aircraft.Add(option);
        }

        // Query recent flights with route, status and aircraft details.
        DataTable flights = Db.Select(
            "SELECT TOP 80 f.FlightID, f.FlightNumber, a.Code + N' → ' + b.Code AS Route, f.DepartureDateTime, f.ArrivalDateTime, f.Status, ac.Model, f.RouteID, f.AircraftID " +
            "FROM Flight f JOIN Route r ON r.RouteID = f.RouteID JOIN Airport a ON a.AirportID = r.DepAirportID JOIN Airport b ON b.AirportID = r.ArrAirportID " +
            "JOIN Aircraft ac ON ac.AircraftID = f.AircraftID ORDER BY f.DepartureDateTime DESC");
        // Map each flight row for the admin table and edit form.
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
