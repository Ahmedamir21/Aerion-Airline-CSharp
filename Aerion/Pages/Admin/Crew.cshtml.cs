namespace Aerion.Pages.Admin;

// Dropdown option representing a flight.
public class FlightOption
{
    public int Id { get; set; }
    public string Text { get; set; } = "";
}

// Crew member shown in the assigned or available crew lists.
public class CrewRow
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Role { get; set; } = "";
}

// Admin page for assigning and removing crew members on flights.
public class CrewModel : AppPage
{
    // Inject the database helper through the base page model.
    public CrewModel(Db db) : base(db) { }
    // Restrict crew management to administrators.
    protected override string[] AllowedRoles => new[] { "admin" };

    // Selected flight identifier, optionally supplied in the query string.
    [BindProperty(SupportsGet = true)] public int? FlightId { get; set; }
    // Flights shown in the flight selector.
    public List<FlightOption> Flights { get; set; } = new();
    // Crew members already assigned to the selected flight.
    public List<CrewRow> Assigned { get; set; } = new();
    // Crew members who can still be added to the selected flight.
    public List<CrewRow> Available { get; set; } = new();

    // Load upcoming flights and, when selected, the assigned and available crew.
    public void OnGet()
    {
        // Query upcoming flights for the dropdown.
        DataTable flights = Db.Select("SELECT TOP 80 f.FlightID, f.FlightNumber + ' ' + FORMAT(f.DepartureDateTime, 'dd MMM HH:mm') AS T FROM Flight f WHERE f.DepartureDateTime > SYSDATETIME() ORDER BY f.DepartureDateTime");
        // Map each flight row into a dropdown option.
        foreach (DataRow row in flights.Rows)
        {
            FlightOption option = new FlightOption();
            option.Id = Row.Int(row, "FlightID");
            option.Text = Row.Str(row, "T");
            Flights.Add(option);
        }
        // Stop here until the user selects a flight.
        if (FlightId == null) return;

        // Build the parameter for the selected flight.
        Dictionary<string, object?> ps = new Dictionary<string, object?>();
        ps.Add("@f", FlightId);
        // Query crew members already assigned to the selected flight.
        DataTable assigned = Db.Select("SELECT c.CrewID, c.Name, c.Role FROM CrewAssignment ca JOIN CrewMember c ON c.CrewID = ca.CrewID WHERE ca.FlightID = @f", ps);
        // Map each assigned crew row for the view.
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
        // Map each available crew row for the view.
        foreach (DataRow row in available.Rows)
        {
            CrewRow crew = new CrewRow();
            crew.Id = Row.Int(row, "CrewID");
            crew.Name = Row.Str(row, "Name");
            crew.Role = Row.Str(row, "Role");
            Available.Add(crew);
        }
    }

    // Assign a crew member to a flight after checking for conflicts.
    public IActionResult OnPostAdd(int flightId, int crewId)
    {
        // the crew member must exist, the flight must exist and they must not already be on a flight at the same time
        Dictionary<string, object?> ps = new Dictionary<string, object?>();
        ps.Add("@c", crewId);
        ps.Add("@f", flightId);
        // Count overlapping assignments for this crew member.
        int busy = Db.Int("SELECT COUNT(*) FROM CrewAssignment x JOIN Flight f2 ON f2.FlightID = x.FlightID, Flight f1 " +
                          "WHERE x.CrewID = @c AND f1.FlightID = @f AND f2.DepartureDateTime < f1.ArrivalDateTime AND f2.ArrivalDateTime > f1.DepartureDateTime", ps);
        // Verify that both the crew member and flight exist.
        int exists = Db.Int("SELECT (SELECT COUNT(*) FROM CrewMember WHERE CrewID=@c) * (SELECT COUNT(*) FROM Flight WHERE FlightID=@f)", ps);
        // Reject missing records before checking scheduling conflicts.
        if (exists == 0) Err("Choose a flight and a crew member.");
        // Reject a crew member already assigned to an overlapping flight.
        else if (busy > 0) Err("This crew member is already on a flight at that time.");
        // Otherwise create the assignment.
        else
        {
            // Insert the new crew assignment.
            Db.Execute("INSERT INTO CrewAssignment (FlightID, CrewID) VALUES (@f,@c)", ps);
            Ok("Crew member assigned.");
        }
        // Redirect back to the selected flight.
        RouteValueDictionary route = new RouteValueDictionary();
        route.Add("flightId", flightId);
        return RedirectToPage(route);
    }

    // Remove a crew member from a flight.
    public IActionResult OnPostRemove(int flightId, int crewId)
    {
        // Build the key parameters for the assignment to delete.
        Dictionary<string, object?> ps = new Dictionary<string, object?>();
        ps.Add("@f", flightId);
        ps.Add("@c", crewId);
        // Delete the crew assignment.
        Db.Execute("DELETE FROM CrewAssignment WHERE FlightID=@f AND CrewID=@c", ps);
        Ok("Crew member removed.");
        // Redirect back to the selected flight.
        RouteValueDictionary route = new RouteValueDictionary();
        route.Add("flightId", flightId);
        return RedirectToPage(route);
    }
}
