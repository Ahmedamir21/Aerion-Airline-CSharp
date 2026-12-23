namespace Aerion.Pages.Staff;

// Ticket and baggage row shown in staff search results.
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

// Staff page for searching bookings and handling check-in, seats and baggage.
public class IndexModel : AppPage
{
    // Service used for seat changes and booking results.
    private readonly BookingService _svc;

    // Inject the database helper and booking service.
    public IndexModel(Db db, BookingService svc) : base(db)
    {
        // Store the booking service for seat-change requests.
        _svc = svc;
    }

    // Restrict staff tools to staff members.
    protected override string[] AllowedRoles => new[] { "staff" };

    // Search text entered by staff for a booking number or passenger name.
    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    // Matching ticket rows loaded for the view.
    public List<TicketRow> Rows { get; set; } = new();

    // Search bookings by booking number or passenger name.
    public void OnGet()
    {
        // Wait until staff enter a search term.
        if (string.IsNullOrWhiteSpace(Q)) return;
        // Search by booking number or by part of the passenger's name.
        int.TryParse(Q.Trim().TrimStart('#'), out int number);
        // Build the numeric booking identifier and name pattern parameters.
        Dictionary<string, object?> ps = new Dictionary<string, object?>();
        ps.Add("@n", number);
        ps.Add("@like", "%" + Q.Trim() + "%");
        // Query matching bookings with tickets and any baggage details.
        DataTable table = Db.Select(
            "SELECT TOP 50 b.BookingID, t.TicketID, p.Name, f.FlightNumber, f.DepartureDateTime, t.SeatNumber AS Seat, t.Status, b.Status AS BStatus, " +
            "g.BagID, g.TagNumber, g.Status AS BagStatus, g.CurrentLocation AS BagLocation " +
            "FROM Booking b JOIN Person p ON p.PersonID = b.PassengerID JOIN Ticket t ON t.BookingID = b.BookingID " +
            "JOIN Flight f ON f.FlightID = t.FlightID LEFT JOIN Baggage g ON g.TicketID = t.TicketID " +
            "WHERE b.BookingID = @n OR p.Name LIKE @like ORDER BY f.DepartureDateTime DESC", ps);
        // Map each result row for the staff table.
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

    // Build a redirect to the search page with the original query string.
    private IActionResult BackToSearch(string? q)
    {
        // Build the redirect route with the original search query.
        RouteValueDictionary route = new RouteValueDictionary();
        route.Add("q", q);
        // Return to the search results page.
        return RedirectToPage(route);
    }

    // Check in a ticket when it is issued and its booking is confirmed.
    public IActionResult OnPostCheckIn(int ticketId, string q)
    {
        // Bind the ticket identifier.
        Dictionary<string, object?> ps = new Dictionary<string, object?>();
        ps.Add("@t", ticketId);
        // Mark an issued ticket as checked in for a confirmed booking.
        int n = Db.Execute(
            "UPDATE t SET t.Status = 'checked in' FROM Ticket t JOIN Booking b ON b.BookingID = t.BookingID " +
            "WHERE t.TicketID = @t AND t.Status = 'issued' AND b.Status = 'confirmed'", ps);
        // Check in any not-yet-checked baggage after a successful ticket update.
        if (n == 1)
        {
            Db.Execute("UPDATE Baggage SET Status = 'checked in' WHERE TicketID = @t AND Status = 'not checked in'", ps);
            Ok("Passenger checked in.");
        }
        // Report that the ticket could not be checked in.
        else Err("This ticket cannot be checked in.");
        // Return to the search results.
        return BackToSearch(q);
    }

    // Change the seat assigned to a ticket and report the service result.
    public IActionResult OnPostMoveSeat(int ticketId, string seat, string q)
    {
        // Normalize the seat code and ask the booking service to move it.
        BookResult res = _svc.ChangeSeat(ticketId, (seat ?? "").Trim().ToUpper(), null);
        // Show the success or error message from the service.
        if (res.Ok) Ok(res.Message); else Err(res.Message);
        // Return to the search results.
        return BackToSearch(q);
    }

    // Update baggage status and optionally its weight and location.
    public IActionResult OnPostBag(int bagId, string status, decimal? weight, string? location, string q)
    {
        // Check whether the requested status is one of the allowed baggage states.
        bool allowed = status == "checked in" || status == "loaded" || status == "delayed" || status == "lost" || status == "delivered";
        // Reject an unsupported baggage status before updating.
        if (!allowed) { Err("Choose a valid bag status."); return BackToSearch(q); }

        // Registering the weight happens at check-in; later this form marks delayed or lost.
        Dictionary<string, object?> ps = new Dictionary<string, object?>();
        ps.Add("@s", status);
        ps.Add("@w", weight);
        ps.Add("@l", string.IsNullOrWhiteSpace(location) ? null : location.Trim());
        ps.Add("@b", bagId);
        // Update the bag while preserving weight and location when omitted.
        Db.Execute("UPDATE Baggage SET Status = @s, Weight = CASE WHEN @w IS NULL THEN Weight ELSE @w END, " +
            "CurrentLocation = CASE WHEN @l IS NULL THEN CurrentLocation ELSE @l END WHERE BagID = @b", ps);
        Ok("Bag updated.");
        // Return to the search results.
        return BackToSearch(q);
    }
}
