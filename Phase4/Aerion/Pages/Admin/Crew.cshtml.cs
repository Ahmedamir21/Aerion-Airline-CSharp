namespace Aerion.Pages.Admin;

public class FlightOption
{
    public int Id { get; set; }
    public string Text { get; set; } = "";
}

public class CrewRow
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Role { get; set; } = "";
}

public class CrewModel : AppPage
{
    public CrewModel(Db db) : base(db) { }
    protected override string[] AllowedRoles => new[] { "admin" };

    [BindProperty(SupportsGet = true)] public int? FlightId { get; set; }
    public List<FlightOption> Flights { get; set; } = new();
    public List<CrewRow> Assigned { get; set; } = new();
    public List<CrewRow> Available { get; set; } = new();

    public void OnGet()
    {
        DataTable flights = Db.Select("SELECT TOP 80 f.FlightID, f.FlightNumber + ' ' + FORMAT(f.DepartureDateTime, 'dd MMM HH:mm') AS T FROM Flight f WHERE f.DepartureDateTime > SYSDATETIME() ORDER BY f.DepartureDateTime");
        foreach (DataRow row in flights.Rows)
        {
            FlightOption option = new FlightOption();
            option.Id = Row.Int(row, "FlightID");
            option.Text = Row.Str(row, "T");
            Flights.Add(option);
        }
        if (FlightId == null) return;

        Dictionary<string, object?> ps = new Dictionary<string, object?>();
        ps.Add("@f", FlightId);
        DataTable assigned = Db.Select("SELECT c.CrewID, c.Name, c.Role FROM CrewAssignment ca JOIN CrewMember c ON c.CrewID = ca.CrewID WHERE ca.FlightID = @f", ps);
        foreach (DataRow row in assigned.Rows)
        {
            CrewRow crew = new CrewRow();
            crew.Id = Row.Int(row, "CrewID");
            crew.Name = Row.Str(row, "Name");
            crew.Role = Row.Str(row, "Role");
            Assigned.Add(crew);
        }

        // A crew member already on another flight at the same time is not offered.
        DataTable available = Db.Select(
            "SELECT c.CrewID, c.Name, c.Role FROM CrewMember c WHERE c.CrewID NOT IN (SELECT CrewID FROM CrewAssignment WHERE FlightID = @f) " +
            "AND NOT EXISTS (SELECT 1 FROM CrewAssignment x JOIN Flight f2 ON f2.FlightID = x.FlightID, Flight f1 " +
            "WHERE x.CrewID = c.CrewID AND f1.FlightID = @f AND f2.DepartureDateTime < f1.ArrivalDateTime AND f2.ArrivalDateTime > f1.DepartureDateTime) ORDER BY c.Role, c.Name", ps);
        foreach (DataRow row in available.Rows)
        {
            CrewRow crew = new CrewRow();
            crew.Id = Row.Int(row, "CrewID");
            crew.Name = Row.Str(row, "Name");
            crew.Role = Row.Str(row, "Role");
            Available.Add(crew);
        }
    }

    public IActionResult OnPostAdd(int flightId, int crewId)
    {
        // the crew member must exist, the flight must exist and they must not already be on a flight at the same time
        Dictionary<string, object?> ps = new Dictionary<string, object?>();
        ps.Add("@c", crewId);
        ps.Add("@f", flightId);
        int busy = Db.Int("SELECT COUNT(*) FROM CrewAssignment x JOIN Flight f2 ON f2.FlightID = x.FlightID, Flight f1 " +
                          "WHERE x.CrewID = @c AND f1.FlightID = @f AND f2.DepartureDateTime < f1.ArrivalDateTime AND f2.ArrivalDateTime > f1.DepartureDateTime", ps);
        int exists = Db.Int("SELECT (SELECT COUNT(*) FROM CrewMember WHERE CrewID=@c) * (SELECT COUNT(*) FROM Flight WHERE FlightID=@f)", ps);
        if (exists == 0) Err("Choose a flight and a crew member.");
        else if (busy > 0) Err("This crew member is already on a flight at that time.");
        else
        {
            Db.Execute("INSERT INTO CrewAssignment (FlightID, CrewID) VALUES (@f,@c)", ps);
            Ok("Crew member assigned.");
        }
        RouteValueDictionary route = new RouteValueDictionary();
        route.Add("flightId", flightId);
        return RedirectToPage(route);
    }

    public IActionResult OnPostRemove(int flightId, int crewId)
    {
        Dictionary<string, object?> ps = new Dictionary<string, object?>();
        ps.Add("@f", flightId);
        ps.Add("@c", crewId);
        Db.Execute("DELETE FROM CrewAssignment WHERE FlightID=@f AND CrewID=@c", ps);
        Ok("Crew member removed.");
        RouteValueDictionary route = new RouteValueDictionary();
        route.Add("flightId", flightId);
        return RedirectToPage(route);
    }
}
