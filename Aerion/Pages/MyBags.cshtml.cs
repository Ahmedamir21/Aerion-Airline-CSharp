namespace Aerion.Pages;

public class BagRow
{
    public int Id { get; set; }
    public string Tag { get; set; } = "";
    public string Flight { get; set; } = "";
    public string Seat { get; set; } = "";
    public string Status { get; set; } = "";
    public string? Location { get; set; }
}

public class MyBagsModel : AppPage
{
    // Inject the database access helper for this page.
    public MyBagsModel(Db db) : base(db) { }

    protected override string[] AllowedRoles => SignedInRoles;
    protected override bool RequiresPassengerProfile => true;

    public List<BagRow> Bags { get; set; } = new();

    // Load every bag belonging to the signed-in passenger.
    public void OnGet()
    {
        // Build query parameters with the current passenger ID.
        Dictionary<string, object?> ps = new Dictionary<string, object?>();
        ps.Add("@p", PassengerId);
        // Fetch each bag with its ticket, flight and seat details.
        DataTable table = Db.Select(
            "SELECT g.BagID, g.TagNumber, g.Status, g.CurrentLocation, f.FlightNumber, t.SeatNumber AS Seat " +
            "FROM Baggage g JOIN Ticket t ON t.TicketID = g.TicketID JOIN Booking b ON b.BookingID = t.BookingID " +
            "JOIN Flight f ON f.FlightID = t.FlightID WHERE b.PassengerID = @p AND t.Status <> 'cancelled' ORDER BY f.DepartureDateTime", ps);
        // Map each database row into a view row.
        foreach (DataRow row in table.Rows)
        {
            // Create the row and copy the column values into it.
            BagRow bag = new BagRow();
            bag.Id = Row.Int(row, "BagID");
            bag.Tag = Row.Str(row, "TagNumber");
            bag.Status = Row.Str(row, "Status");
            bag.Flight = Row.Str(row, "FlightNumber");
            bag.Seat = Row.Str(row, "Seat");
            bag.Location = Row.NStr(row, "CurrentLocation");
            Bags.Add(bag);
        }
    }

    // Report one of the passenger's checked-in bags as lost.
    public IActionResult OnPostLost(int id)
    {
        // The join on the passenger makes sure nobody can report someone else's bag.
        // Bind the bag ID and owning passenger as query parameters.
        Dictionary<string, object?> ps = new Dictionary<string, object?>();
        ps.Add("@g", id);
        ps.Add("@p", PassengerId);
        // Update only a bag owned by this passenger in a reportable state.
        int n = Db.Execute(
            "UPDATE g SET g.Status = 'lost' FROM Baggage g JOIN Ticket t ON t.TicketID = g.TicketID JOIN Booking b ON b.BookingID = t.BookingID " +
            "WHERE g.BagID = @g AND b.PassengerID = @p AND g.Status IN ('checked in','loaded','delayed')", ps);
        // Report success or error based on the affected row count, then reload the page.
        if (n == 1) Ok("Bag reported lost. The airline staff will look for it."); else Err("Only a checked-in bag can be reported lost.");
        return RedirectToPage();
    }
}
