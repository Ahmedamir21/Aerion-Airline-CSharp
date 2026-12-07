namespace Aerion.Pages.Admin;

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

public class HistoryModel : AppPage
{
    public HistoryModel(Db db) : base(db) { }
    protected override string[] AllowedRoles => new[] { "admin" };

    [BindProperty(SupportsGet = true)] public string? Status { get; set; }
    public List<HistoryRow> Rows { get; set; } = new();

    public void OnGet()
    {
        Dictionary<string, object?> ps = new Dictionary<string, object?>();
        ps.Add("@s", string.IsNullOrEmpty(Status) ? null : Status);
        DataTable table = Db.Select(
            "SELECT TOP 100 b.BookingID, p.Name, MIN(f.FlightNumber) AS FlightNumber, b.BookingDate, ISNULL(SUM(t.FarePaid),0) AS Amount, b.Status, COUNT(t.TicketID) AS Tickets " +
            "FROM Booking b JOIN Person p ON p.PersonID = b.PassengerID LEFT JOIN Ticket t ON t.BookingID = b.BookingID LEFT JOIN Flight f ON f.FlightID = t.FlightID " +
            "WHERE (@s IS NULL OR b.Status = @s) " +
            "GROUP BY b.BookingID, p.Name, b.BookingDate, b.Status ORDER BY b.BookingDate DESC", ps);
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
