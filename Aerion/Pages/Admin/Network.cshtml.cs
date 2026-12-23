namespace Aerion.Pages.Admin;

// Airport option with an identifier and display label.
public class NetworkAirportRow
{
    public int Id { get; set; }
    public string Text { get; set; } = "";
}

// Route summary row showing distance and base fare.
public class NetworkRouteRow
{
    public string Route { get; set; } = "";
    public int Km { get; set; }
    public decimal Fare { get; set; }
}

// Aircraft summary row showing model and seat count.
public class NetworkAircraftRow
{
    public int Id { get; set; }
    public string Model { get; set; } = "";
    public int Seats { get; set; }
}

// Admin page for viewing and adding airports, routes and aircraft.
public class NetworkModel : AppPage
{
    // Inject the database helper through the base page model.
    public NetworkModel(Db db) : base(db) { }
    // Restrict network management to administrators.
    protected override string[] AllowedRoles => new[] { "admin" };

    // Airports loaded for the network view.
    public List<NetworkAirportRow> Airports { get; set; } = new();
    // Routes loaded for the network view.
    public List<NetworkRouteRow> Routes { get; set; } = new();
    // Aircraft loaded for the network view.
    public List<NetworkAircraftRow> Aircraft { get; set; } = new();
    // Comma-separated airport display list shown on the page.
    public string AirportList { get; set; } = "";

    // Load airports, routes and aircraft for the network overview.
    public void OnGet()
    {
        // Query airports with display labels ordered by city.
        DataTable airports = Db.Select("SELECT AirportID, City + ' (' + Code + ')' AS T FROM Airport ORDER BY City");
        // Map each airport row and build the comma-separated list.
        foreach (DataRow row in airports.Rows)
        {
            NetworkAirportRow airport = new NetworkAirportRow();
            airport.Id = Row.Int(row, "AirportID");
            airport.Text = Row.Str(row, "T");
            Airports.Add(airport);

            // Add a separator before appending another airport to the list.
            if (AirportList != "") AirportList += ", ";
            AirportList += airport.Text;
        }

        // Query routes with airport codes, distance and base fare.
        DataTable routes = Db.Select("SELECT a.Code + N' → ' + b.Code AS R, r.Distance, r.BaseFare FROM Route r JOIN Airport a ON a.AirportID = r.DepAirportID JOIN Airport b ON b.AirportID = r.ArrAirportID ORDER BY a.Code, b.Code");
        // Map each route row for the view.
        foreach (DataRow row in routes.Rows)
        {
            NetworkRouteRow route = new NetworkRouteRow();
            route.Route = Row.Str(row, "R");
            route.Km = Row.Int(row, "Distance");
            route.Fare = Row.Dec(row, "BaseFare");
            Routes.Add(route);
        }

        // Query aircraft ordered by model.
        DataTable aircraft = Db.Select("SELECT AircraftID, Model, SeatCount FROM Aircraft ORDER BY Model, AircraftID");
        // Map each aircraft row for the view.
        foreach (DataRow row in aircraft.Rows)
        {
            NetworkAircraftRow plane = new NetworkAircraftRow();
            plane.Id = Row.Int(row, "AircraftID");
            plane.Model = Row.Str(row, "Model");
            plane.Seats = Row.Int(row, "SeatCount");
            Aircraft.Add(plane);
        }
    }

    // Add a new airport after validating its code, name and city.
    public IActionResult OnPostAirport(string code, string name, string city)
    {
        // Normalize the airport code before validation.
        code = (code ?? "").Trim().ToUpper();
        // Validate the code length and required name and city.
        if (code.Length < 3 || code.Length > 5 || string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(city)) Err("Fill code, name and city.");
        // Check for a duplicate code before inserting.
        else
        {
            // Bind the airport code parameter.
            Dictionary<string, object?> ps = new Dictionary<string, object?>();
            ps.Add("@c", code);
            // Reject an airport code that already exists.
            if (Db.Int("SELECT COUNT(*) FROM Airport WHERE Code = @c", ps) > 0) Err("That airport code exists.");
            // Insert the new airport with trimmed name and city.
            else
            {
                ps.Add("@n", name.Trim());
                ps.Add("@t", city.Trim());
                Db.Execute("INSERT INTO Airport (Code, Name, City) VALUES (@c,@n,@t)", ps);
                Ok("Airport added.");
            }
        }
        // Return to the network page.
        return RedirectToPage();
    }

    // Add a route between two different airports after validating input.
    public IActionResult OnPostRoute(int from, int to, int km, decimal fare)
    {
        // Reject identical airports or non-positive distance and fare.
        if (from == to || km <= 0 || fare <= 0) Err("Choose two different airports, a distance and a fare.");
        // Check for an existing route before inserting.
        else
        {
            // Bind the departure and arrival airport parameters.
            Dictionary<string, object?> ps = new Dictionary<string, object?>();
            ps.Add("@a", from);
            ps.Add("@b", to);
            // Reject a route that already exists in this direction.
            if (Db.Int("SELECT COUNT(*) FROM Route WHERE DepAirportID=@a AND ArrAirportID=@b", ps) > 0) Err("That route exists.");
            // Insert the new route with its distance and base fare.
            else
            {
                ps.Add("@k", km);
                ps.Add("@f", fare);
                Db.Execute("INSERT INTO Route (DepAirportID, ArrAirportID, Distance, BaseFare) VALUES (@a,@b,@k,@f)", ps);
                Ok("Route added.");
            }
        }
        // Return to the network page.
        return RedirectToPage();
    }

    // Add a new aircraft after validating its model and seat count.
    public IActionResult OnPostAircraft(string model, int seats)
    {
        // Require a model name and seat count in the allowed range.
        if (string.IsNullOrWhiteSpace(model) || seats < 20 || seats > 500) Err("Fill the model and the seats (20-500).");
        // Insert a valid aircraft.
        else
        {
            // Bind the trimmed model and seat count.
            Dictionary<string, object?> ps = new Dictionary<string, object?>();
            ps.Add("@m", model.Trim());
            ps.Add("@s", seats);
            Db.Execute("INSERT INTO Aircraft (Model, SeatCount) VALUES (@m,@s)", ps);
            Ok("Aircraft added.");
        }
        // Return to the network page.
        return RedirectToPage();
    }
}
