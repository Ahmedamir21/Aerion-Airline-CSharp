namespace Aerion.Pages.Admin;

public class NetworkAirportRow
{
    public int Id { get; set; }
    public string Text { get; set; } = "";
}

public class NetworkRouteRow
{
    public string Route { get; set; } = "";
    public int Km { get; set; }
    public decimal Fare { get; set; }
}

public class NetworkAircraftRow
{
    public int Id { get; set; }
    public string Model { get; set; } = "";
    public int Seats { get; set; }
}

public class NetworkModel : AppPage
{
    public NetworkModel(Db db) : base(db) { }
    protected override string[] AllowedRoles => new[] { "admin" };

    public List<NetworkAirportRow> Airports { get; set; } = new();
    public List<NetworkRouteRow> Routes { get; set; } = new();
    public List<NetworkAircraftRow> Aircraft { get; set; } = new();
    public string AirportList { get; set; } = "";

    public void OnGet()
    {
        DataTable airports = Db.Select("SELECT AirportID, City + ' (' + Code + ')' AS T FROM Airport ORDER BY City");
        foreach (DataRow row in airports.Rows)
        {
            NetworkAirportRow airport = new NetworkAirportRow();
            airport.Id = Row.Int(row, "AirportID");
            airport.Text = Row.Str(row, "T");
            Airports.Add(airport);

            if (AirportList != "") AirportList += ", ";
            AirportList += airport.Text;
        }

        DataTable routes = Db.Select("SELECT a.Code + N' → ' + b.Code AS R, r.Distance, r.BaseFare FROM Route r JOIN Airport a ON a.AirportID = r.DepAirportID JOIN Airport b ON b.AirportID = r.ArrAirportID ORDER BY a.Code, b.Code");
        foreach (DataRow row in routes.Rows)
        {
            NetworkRouteRow route = new NetworkRouteRow();
            route.Route = Row.Str(row, "R");
            route.Km = Row.Int(row, "Distance");
            route.Fare = Row.Dec(row, "BaseFare");
            Routes.Add(route);
        }

        DataTable aircraft = Db.Select("SELECT AircraftID, Model, SeatCount FROM Aircraft ORDER BY Model, AircraftID");
        foreach (DataRow row in aircraft.Rows)
        {
            NetworkAircraftRow plane = new NetworkAircraftRow();
            plane.Id = Row.Int(row, "AircraftID");
            plane.Model = Row.Str(row, "Model");
            plane.Seats = Row.Int(row, "SeatCount");
            Aircraft.Add(plane);
        }
    }

    public IActionResult OnPostAirport(string code, string name, string city)
    {
        code = (code ?? "").Trim().ToUpper();
        if (code.Length < 3 || code.Length > 5 || string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(city)) Err("Fill code, name and city.");
        else
        {
            Dictionary<string, object?> ps = new Dictionary<string, object?>();
            ps.Add("@c", code);
            if (Db.Int("SELECT COUNT(*) FROM Airport WHERE Code = @c", ps) > 0) Err("That airport code exists.");
            else
            {
                ps.Add("@n", name.Trim());
                ps.Add("@t", city.Trim());
                Db.Execute("INSERT INTO Airport (Code, Name, City) VALUES (@c,@n,@t)", ps);
                Ok("Airport added.");
            }
        }
        return RedirectToPage();
    }

    public IActionResult OnPostRoute(int from, int to, int km, decimal fare)
    {
        if (from == to || km <= 0 || fare <= 0) Err("Choose two different airports, a distance and a fare.");
        else
        {
            Dictionary<string, object?> ps = new Dictionary<string, object?>();
            ps.Add("@a", from);
            ps.Add("@b", to);
            if (Db.Int("SELECT COUNT(*) FROM Route WHERE DepAirportID=@a AND ArrAirportID=@b", ps) > 0) Err("That route exists.");
            else
            {
                ps.Add("@k", km);
                ps.Add("@f", fare);
                Db.Execute("INSERT INTO Route (DepAirportID, ArrAirportID, Distance, BaseFare) VALUES (@a,@b,@k,@f)", ps);
                Ok("Route added.");
            }
        }
        return RedirectToPage();
    }

    public IActionResult OnPostAircraft(string model, int seats)
    {
        if (string.IsNullOrWhiteSpace(model) || seats < 20 || seats > 500) Err("Fill the model and the seats (20-500).");
        else
        {
            Dictionary<string, object?> ps = new Dictionary<string, object?>();
            ps.Add("@m", model.Trim());
            ps.Add("@s", seats);
            Db.Execute("INSERT INTO Aircraft (Model, SeatCount) VALUES (@m,@s)", ps);
            Ok("Aircraft added.");
        }
        return RedirectToPage();
    }
}
