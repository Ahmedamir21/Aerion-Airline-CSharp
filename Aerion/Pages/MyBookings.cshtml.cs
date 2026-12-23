namespace Aerion.Pages;

public class BookingRow
{
    public int Id { get; set; }
    public int TicketId { get; set; }
    public string Flight { get; set; } = "";
    public string Route { get; set; } = "";
    public DateTime Dep { get; set; }
    public string Seat { get; set; } = "";
    public decimal Paid { get; set; }
    public string Status { get; set; } = "";
    public int FlightId { get; set; }
}

public class MyBookingsModel : AppPage
{
    private readonly BookingService _svc;

    // Inject the database context and booking service.
    public MyBookingsModel(Db db, BookingService svc) : base(db)
    {
        _svc = svc;
    }

    protected override string[] AllowedRoles => SignedInRoles;
    protected override bool RequiresPassengerProfile => true;

    public List<BookingRow> Upcoming { get; set; } = new();
    public List<BookingRow> Past { get; set; } = new();
    [BindProperty(SupportsGet = true)] public int? ChangeTicket { get; set; }
    public List<string> FreeSeats { get; set; } = new();

    // Load the passenger's bookings and any seat-change options.
    public void OnGet()
    {
        // Bind the current passenger ID as the query parameter.
        Dictionary<string, object?> ps = new Dictionary<string, object?>();
        ps.Add("@p", PassengerId);
        // Fetch all bookings with flight, route and ticket details.
        DataTable table = Db.Select(
            "SELECT b.BookingID, t.TicketID, t.FlightID, f.FlightNumber, a.Code AS FromCode, c.Code AS ToCode, f.DepartureDateTime, " +
            "t.SeatNumber AS Seat, t.FarePaid, b.Status " +
            "FROM Booking b JOIN Ticket t ON t.BookingID = b.BookingID JOIN Flight f ON f.FlightID = t.FlightID " +
            "JOIN Route r ON r.RouteID = f.RouteID JOIN Airport a ON a.AirportID = r.DepAirportID JOIN Airport c ON c.AirportID = r.ArrAirportID " +
            "WHERE b.PassengerID = @p ORDER BY f.DepartureDateTime DESC", ps);

        // Hold every booking before splitting it into upcoming and past lists.
        List<BookingRow> all = new List<BookingRow>();
        // Map each database row into a booking row.
        foreach (DataRow row in table.Rows)
        {
            // Create a row and copy the column values into it.
            BookingRow booking = new BookingRow();
            booking.Id = Row.Int(row, "BookingID");
            booking.TicketId = Row.Int(row, "TicketID");
            booking.FlightId = Row.Int(row, "FlightID");
            booking.Flight = Row.Str(row, "FlightNumber");
            booking.Route = Row.Str(row, "FromCode") + " → " + Row.Str(row, "ToCode");
            booking.Dep = Row.Date(row, "DepartureDateTime");
            booking.Seat = Row.Str(row, "Seat");
            booking.Paid = Row.Dec(row, "FarePaid");
            booking.Status = Row.Str(row, "Status");
            all.Add(booking);
        }

        // Split bookings into upcoming confirmed flights and past or inactive ones.
        foreach (BookingRow booking in all)
        {
            // Upcoming confirmed flights belong in the upcoming list.
            if (booking.Dep > DateTime.Now && booking.Status == "confirmed") Upcoming.Add(booking);
            // Everything else belongs in the past list.
            else Past.Add(booking);
        }
        // Sort upcoming bookings by departure date ascending.
        SortByDate(Upcoming);

        // Load available seats when the user is changing a ticket's seat.
        if (ChangeTicket != null)
        {
            // Only seats of the same class as the current seat can be chosen.
            // Bind the ticket ID and passenger ID for the seat query.
            Dictionary<string, object?> psSeats = new Dictionary<string, object?>();
            psSeats.Add("@t", ChangeTicket);
            psSeats.Add("@p", PassengerId);
            // Fetch free seats in the same fare class on the ticket's flight.
            DataTable seats = Db.Select(
                "SELECT s2.SeatNumber FROM Ticket t JOIN Booking b ON b.BookingID = t.BookingID " +
                "JOIN Seat s1 ON s1.FlightID = t.FlightID AND s1.SeatNumber = t.SeatNumber " +
                "JOIN Seat s2 ON s2.FlightID = t.FlightID AND s2.FareClassID = s1.FareClassID " +
                "WHERE t.TicketID = @t AND b.PassengerID = @p " +
                "AND NOT EXISTS (SELECT 1 FROM Ticket x WHERE x.FlightID = s2.FlightID AND x.SeatNumber = s2.SeatNumber AND x.Status <> 'cancelled') " +
                "ORDER BY LEN(s2.SeatNumber), s2.SeatNumber", psSeats);
            // Add each free seat number to the list.
            foreach (DataRow row in seats.Rows)
            {
                FreeSeats.Add(Row.Str(row, "SeatNumber"));
            }
        }
    }

    // Sort booking rows in place by departure date ascending.
    private static void SortByDate(List<BookingRow> rows)
    {
        // Compare each row against all rows after it.
        for (int i = 0; i < rows.Count - 1; i++)
        {
            // Scan later rows for an earlier departure.
            for (int j = i + 1; j < rows.Count; j++)
            {
                // Swap the rows when the later one departs earlier.
                if (rows[j].Dep < rows[i].Dep)
                {
                    BookingRow temp = rows[i];
                    rows[i] = rows[j];
                    rows[j] = temp;
                }
            }
        }
    }

    // Handle POST to cancel one of the passenger's bookings.
    public IActionResult OnPostCancel(int id)
    {
        // Cancel the booking through the service.
        BookResult res = _svc.Cancel(id, PassengerId);
        // Show the service result as a success or error message.
        if (res.Ok) Ok(res.Message); else Err(res.Message);
        return RedirectToPage();
    }

    // Handle POST to change the seat on one of the passenger's tickets.
    public IActionResult OnPostChange(int ticketId, string seat)
    {
        // Change the seat through the service.
        BookResult res = _svc.ChangeSeat(ticketId, seat, PassengerId);
        // Show the service result as a success or error message.
        if (res.Ok) Ok(res.Message); else Err(res.Message);
        return RedirectToPage();
    }
}
