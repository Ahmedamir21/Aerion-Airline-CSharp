namespace Aerion.Pages.Admin;

public class CrewModel : AppPage
{
    public CrewModel(Db db) : base(db) { }
    protected override string[] AllowedRoles => new[] { "admin" };

    [BindProperty(SupportsGet = true)] public int? FlightId { get; set; }
    public List<(int Id, string Text)> Flights { get; set; } = new();
    public List<(int Id, string Name, string Role)> Assigned { get; set; } = new();
    public List<(int Id, string Name, string Role)> Available { get; set; } = new();

    public void OnGet()
    {
        Flights = Db.Query("SELECT TOP 80 f.FlightID, f.FlightNumber + ' ' + FORMAT(f.DepartureDateTime, 'dd MMM HH:mm') AS T FROM Flight f WHERE f.DepartureDateTime > SYSDATETIME() ORDER BY f.DepartureDateTime", r => (r.Int("FlightID"), r.Str("T")));
        if (FlightId == null) return;
        Assigned = Db.Query("SELECT c.CrewID, c.Name, c.Role FROM CrewAssignment ca JOIN CrewMember c ON c.CrewID = ca.CrewID WHERE ca.FlightID = @f", r => (r.Int("CrewID"), r.Str("Name"), r.Str("Role")), ("@f", FlightId));
        // A crew member already on another flight at the same time is not offered.
        Available = Db.Query(
            "SELECT c.CrewID, c.Name, c.Role FROM CrewMember c WHERE c.CrewID NOT IN (SELECT CrewID FROM CrewAssignment WHERE FlightID = @f) " +
            "AND NOT EXISTS (SELECT 1 FROM CrewAssignment x JOIN Flight f2 ON f2.FlightID = x.FlightID, Flight f1 " +
            "WHERE x.CrewID = c.CrewID AND f1.FlightID = @f AND f2.DepartureDateTime < f1.ArrivalDateTime AND f2.ArrivalDateTime > f1.DepartureDateTime) ORDER BY c.Role, c.Name",
            r => (r.Int("CrewID"), r.Str("Name"), r.Str("Role")), ("@f", FlightId));
    }

    public IActionResult OnPostAdd(int flightId, int crewId)
    {
        // the crew member must exist, the flight must exist and they must not already be on a flight at the same time
        int busy = Db.Int("SELECT COUNT(*) FROM CrewAssignment x JOIN Flight f2 ON f2.FlightID = x.FlightID, Flight f1 " +
                          "WHERE x.CrewID = @c AND f1.FlightID = @f AND f2.DepartureDateTime < f1.ArrivalDateTime AND f2.ArrivalDateTime > f1.DepartureDateTime",
                          ("@c", crewId), ("@f", flightId));
        int exists = Db.Int("SELECT (SELECT COUNT(*) FROM CrewMember WHERE CrewID=@c) * (SELECT COUNT(*) FROM Flight WHERE FlightID=@f)",
                            ("@c", crewId), ("@f", flightId));
        if (exists == 0) Err("Choose a flight and a crew member.");
        else if (busy > 0) Err("This crew member is already on a flight at that time.");
        else
        {
            Db.Execute("INSERT INTO CrewAssignment (FlightID, CrewID) VALUES (@f,@c)", ("@f", flightId), ("@c", crewId));
            Ok("Crew member assigned.");
        }
        return RedirectToPage(new { flightId });
    }

    public IActionResult OnPostRemove(int flightId, int crewId)
    {
        Db.Execute("DELETE FROM CrewAssignment WHERE FlightID=@f AND CrewID=@c", ("@f", flightId), ("@c", crewId));
        Ok("Crew member removed.");
        return RedirectToPage(new { flightId });
    }
}
