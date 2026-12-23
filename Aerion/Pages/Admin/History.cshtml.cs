namespace Aerion.Pages.Admin;

// Booking history row shown in the admin table.
public class HistoryRow
{
    public int Id { get; set; }
    public string Passenger { get; set; } = "";
    public string Flight { get; set; } = "";
    public DateTime Booked { get; set; }
    public decimal Amount { get; set; }
    public string Status { get; set; } = "";
    public int Tickets { get; set; }
}

// Admin page listing booking history with an optional status filter.
public class HistoryModel : AppPage
{
    // Inject the database helper through the base page model.
    public HistoryModel(Db db) : base(db) { }
    // Restrict booking history to administrators.
    protected override string[] AllowedRoles => new[] { "admin" };

    // Optional booking status filter taken from the query string.
    [BindProperty(SupportsGet = true)] public string? Status { get; set; }
    // Booking history rows loaded for the view.
    public List<HistoryRow> Rows { get; set; } = new();

    // Load booking history, optionally filtered by status.
    public void OnGet()
    {
        // Build the optional status filter parameter.
        Dictionary<string, object?> ps = new Dictionary<string, object?>();
        ps.Add("@s", string.IsNullOrEmpty(Status) ? null : Status);
        // Query booking history with ticket counts and total amounts.
        DataTable table = Db.Select(
            "SELECT TOP 100 b.BookingID, p.Name, MIN(f.FlightNumber) AS FlightNumber, b.BookingDate, ISNULL(SUM(t.FarePaid),0) AS Amount, b.Status, COUNT(t.TicketID) AS Tickets " +
            "FROM Booking b JOIN Person p ON p.PersonID = b.PassengerID LEFT JOIN Ticket t ON t.BookingID = b.BookingID LEFT JOIN Flight f ON f.FlightID = t.FlightID " +
            "WHERE (@s IS NULL OR b.Status = @s) " +
            "GROUP BY b.BookingID, p.Name, b.BookingDate, b.Status ORDER BY b.BookingDate DESC", ps);
        // Map each booking row for the history table.
        foreach (DataRow row in table.Rows)
        {
            HistoryRow item = new HistoryRow();
            item.Id = Row.Int(row, "BookingID");
            item.Passenger = Row.Str(row, "Name");
            item.Flight = Row.Str(row, "FlightNumber");
            item.Booked = Row.Date(row, "BookingDate");
            item.Amount = Row.Dec(row, "Amount");
            item.Status = Row.Str(row, "Status");
            item.Tickets = Row.Int(row, "Tickets");
            Rows.Add(item);
        }
    }
}
