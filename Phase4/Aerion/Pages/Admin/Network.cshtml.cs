namespace Aerion.Pages.Admin;

public class NetworkModel : AppPage
{
    public NetworkModel(Db db) : base(db) { }
    protected override string[] AllowedRoles => new[] { "admin" };

    public List<(int Id, string Text)> Airports { get; set; } = new();
    public List<(string Route, int Km, decimal Fare)> Routes { get; set; } = new();
    public List<(int Id, string Model, int Seats)> Aircraft { get; set; } = new();

    public void OnGet()
    {
        Airports = Db.Query("SELECT AirportID, City + ' (' + Code + ')' AS T FROM Airport ORDER BY City", r => (r.Int("AirportID"), r.Str("T")));
        Routes = Db.Query("SELECT a.Code + ' → ' + b.Code AS R, r.Distance, r.BaseFare FROM Route r JOIN Airport a ON a.AirportID = r.DepAirportID JOIN Airport b ON b.AirportID = r.ArrAirportID ORDER BY a.Code, b.Code", r => (r.Str("R"), r.Int("Distance"), r.Dec("BaseFare")));
        Aircraft = Db.Query("SELECT AircraftID, Model, SeatCount FROM Aircraft ORDER BY Model, AircraftID", r => (r.Int("AircraftID"), r.Str("Model"), r.Int("SeatCount")));
    }

    public IActionResult OnPostAirport(string code, string name, string city)
    {
        code = (code ?? "").Trim().ToUpper();
        if (code.Length < 3 || code.Length > 5 || string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(city)) Err("Fill code, name and city.");
        else if (Db.Int("SELECT COUNT(*) FROM Airport WHERE Code = @c", ("@c", code)) > 0) Err("That airport code exists.");
        else { Db.Execute("INSERT INTO Airport (Code, Name, City) VALUES (@c,@n,@t)", ("@c", code), ("@n", name.Trim()), ("@t", city.Trim())); Ok("Airport added."); }
        return RedirectToPage();
    }

    public IActionResult OnPostRoute(int from, int to, int km, decimal fare)
    {
        if (from == to || km <= 0 || fare <= 0) Err("Choose two different airports, a distance and a fare.");
        else if (Db.Int("SELECT COUNT(*) FROM Route WHERE DepAirportID=@a AND ArrAirportID=@b", ("@a", from), ("@b", to)) > 0) Err("That route exists.");
        else { Db.Execute("INSERT INTO Route (DepAirportID, ArrAirportID, Distance, BaseFare) VALUES (@a,@b,@k,@f)", ("@a", from), ("@b", to), ("@k", km), ("@f", fare)); Ok("Route added."); }
        return RedirectToPage();
    }

    public IActionResult OnPostAircraft(string model, int seats)
    {
        if (string.IsNullOrWhiteSpace(model) || seats < 20 || seats > 500) Err("Fill the model and the seats (20-500).");
        else { Db.Execute("INSERT INTO Aircraft (Model, SeatCount) VALUES (@m,@s)", ("@m", model.Trim()), ("@s", seats)); Ok("Aircraft added."); }
        return RedirectToPage();
    }
}
