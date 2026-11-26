namespace Aerion.Pages.Admin;

public class HistoryModel : AppPage
{
    public HistoryModel(Db db) : base(db) { }
    protected override string[] AllowedRoles => new[] { "admin" };

    [BindProperty(SupportsGet = true)] public string? Status { get; set; }
    public List<(int Id, string Passenger, string Flight, DateTime Booked, decimal Amount, string Status, int Tickets)> Rows { get; set; } = new();

    public void OnGet()
    {
        Rows = Db.Query(
            "SELECT TOP 100 b.BookingID, p.Name, MIN(f.FlightNumber) AS FlightNumber, b.BookingDate, ISNULL(SUM(t.FarePaid),0) AS Amount, b.Status, COUNT(t.TicketID) AS Tickets " +
            "FROM Booking b JOIN Person p ON p.PersonID = b.PassengerID LEFT JOIN Ticket t ON t.BookingID = b.BookingID LEFT JOIN Flight f ON f.FlightID = t.FlightID " +
            "WHERE (@s IS NULL OR b.Status = @s) " +
            "GROUP BY b.BookingID, p.Name, b.BookingDate, b.Status ORDER BY b.BookingDate DESC",
            r => (r.Int("BookingID"), r.Str("Name"), r.Str("FlightNumber"), r.Date("BookingDate"), r.Dec("Amount"), r.Str("Status"), r.Int("Tickets")),
            ("@s", string.IsNullOrEmpty(Status) ? null : Status));
    }
}
