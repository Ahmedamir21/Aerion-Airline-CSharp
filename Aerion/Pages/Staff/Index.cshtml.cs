namespace Aerion.Pages.Staff;

public class TicketRow
{
    public int BookingId { get; set; }
    public int TicketId { get; set; }
    public string Passenger { get; set; } = "";
    public string Flight { get; set; } = "";
    public DateTime Dep { get; set; }
    public string Seat { get; set; } = "";
    public string Status { get; set; } = "";
    public string BookingStatus { get; set; } = "";
    public int? BagId { get; set; }
    public string? BagTag { get; set; }
    public string? BagStatus { get; set; }
    public string? BagLocation { get; set; }
}

public class IndexModel : AppPage
{
    private readonly BookingService _svc;

    public IndexModel(Db db, BookingService svc) : base(db)
    {
        _svc = svc;
    }

    protected override string[] AllowedRoles => new[] { "staff" };

    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    public List<TicketRow> Rows { get; set; } = new();

    public void OnGet()
    {
        if (string.IsNullOrWhiteSpace(Q)) return;
        // Search by booking number or by part of the passenger's name.
        int.TryParse(Q.Trim().TrimStart('#'), out int number);
        Dictionary<string, object?> ps = new Dictionary<string, object?>();
        ps.Add("@n", number);
        ps.Add("@like", "%" + Q.Trim() + "%");
        DataTable table = Db.Select(
            "SELECT TOP 50 b.BookingID, t.TicketID, p.Name, f.FlightNumber, f.DepartureDateTime, t.SeatNumber AS Seat, t.Status, b.Status AS BStatus, " +
            "g.BagID, g.TagNumber, g.Status AS BagStatus, g.CurrentLocation AS BagLocation " +
            "FROM Booking b JOIN Person p ON p.PersonID = b.PassengerID JOIN Ticket t ON t.BookingID = b.BookingID " +
            "JOIN Flight f ON f.FlightID = t.FlightID LEFT JOIN Baggage g ON g.TicketID = t.TicketID " +
            "WHERE b.BookingID = @n OR p.Name LIKE @like ORDER BY f.DepartureDateTime DESC", ps);
        foreach (DataRow row in table.Rows)
        {
            TicketRow ticket = new TicketRow();
            ticket.BookingId = Row.Int(row, "BookingID");
            ticket.TicketId = Row.Int(row, "TicketID");
            ticket.Passenger = Row.Str(row, "Name");
            ticket.Flight = Row.Str(row, "FlightNumber");
            ticket.Dep = Row.Date(row, "DepartureDateTime");
            ticket.Seat = Row.Str(row, "Seat");
            ticket.Status = Row.Str(row, "Status");
            ticket.BookingStatus = Row.Str(row, "BStatus");
            ticket.BagId = Row.NInt(row, "BagID");
            ticket.BagTag = Row.NStr(row, "TagNumber");
            ticket.BagStatus = Row.NStr(row, "BagStatus");
            ticket.BagLocation = Row.NStr(row, "BagLocation");
            Rows.Add(ticket);
        }
    }

    private IActionResult BackToSearch(string? q)
    {
        RouteValueDictionary route = new RouteValueDictionary();
        route.Add("q", q);
        return RedirectToPage(route);
    }

    public IActionResult OnPostCheckIn(int ticketId, string q)
    {
        Dictionary<string, object?> ps = new Dictionary<string, object?>();
        ps.Add("@t", ticketId);
        int n = Db.Execute(
            "UPDATE t SET t.Status = 'checked in' FROM Ticket t JOIN Booking b ON b.BookingID = t.BookingID " +
            "WHERE t.TicketID = @t AND t.Status = 'issued' AND b.Status = 'confirmed'", ps);
        if (n == 1)
        {
            Db.Execute("UPDATE Baggage SET Status = 'checked in' WHERE TicketID = @t AND Status = 'not checked in'", ps);
            Ok("Passenger checked in.");
        }
        else Err("This ticket cannot be checked in.");
        return BackToSearch(q);
    }

    public IActionResult OnPostMoveSeat(int ticketId, string seat, string q)
    {
        BookResult res = _svc.ChangeSeat(ticketId, (seat ?? "").Trim().ToUpper(), null);
        if (res.Ok) Ok(res.Message); else Err(res.Message);
        return BackToSearch(q);
    }

    public IActionResult OnPostBag(int bagId, string status, decimal? weight, string? location, string q)
    {
        bool allowed = status == "checked in" || status == "loaded" || status == "delayed" || status == "lost" || status == "delivered";
        if (!allowed) { Err("Choose a valid bag status."); return BackToSearch(q); }

        // Registering the weight happens at check-in; later this form marks delayed or lost.
        Dictionary<string, object?> ps = new Dictionary<string, object?>();
        ps.Add("@s", status);
        ps.Add("@w", weight);
        ps.Add("@l", string.IsNullOrWhiteSpace(location) ? null : location.Trim());
        ps.Add("@b", bagId);
        Db.Execute("UPDATE Baggage SET Status = @s, Weight = CASE WHEN @w IS NULL THEN Weight ELSE @w END, " +
            "CurrentLocation = CASE WHEN @l IS NULL THEN CurrentLocation ELSE @l END WHERE BagID = @b", ps);
        Ok("Bag updated.");
        return BackToSearch(q);
    }
}
