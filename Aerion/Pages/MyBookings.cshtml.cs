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

    public void OnGet()
    {
        Dictionary<string, object?> ps = new Dictionary<string, object?>();
        ps.Add("@p", PassengerId);
        DataTable table = Db.Select(
            "SELECT b.BookingID, t.TicketID, t.FlightID, f.FlightNumber, a.Code AS FromCode, c.Code AS ToCode, f.DepartureDateTime, " +
            "t.SeatNumber AS Seat, t.FarePaid, b.Status " +
            "FROM Booking b JOIN Ticket t ON t.BookingID = b.BookingID JOIN Flight f ON f.FlightID = t.FlightID " +
            "JOIN Route r ON r.RouteID = f.RouteID JOIN Airport a ON a.AirportID = r.DepAirportID JOIN Airport c ON c.AirportID = r.ArrAirportID " +
            "WHERE b.PassengerID = @p ORDER BY f.DepartureDateTime DESC", ps);

        List<BookingRow> all = new List<BookingRow>();
        foreach (DataRow row in table.Rows)
        {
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

        foreach (BookingRow booking in all)
        {
            if (booking.Dep > DateTime.Now && booking.Status == "confirmed") Upcoming.Add(booking);
            else Past.Add(booking);
        }
        SortByDate(Upcoming);

        if (ChangeTicket != null)
        {
            // Only seats of the same class as the current seat can be chosen.
            Dictionary<string, object?> psSeats = new Dictionary<string, object?>();
            psSeats.Add("@t", ChangeTicket);
            psSeats.Add("@p", PassengerId);
            DataTable seats = Db.Select(
                "SELECT s2.SeatNumber FROM Ticket t JOIN Booking b ON b.BookingID = t.BookingID " +
                "JOIN Seat s1 ON s1.FlightID = t.FlightID AND s1.SeatNumber = t.SeatNumber " +
                "JOIN Seat s2 ON s2.FlightID = t.FlightID AND s2.FareClassID = s1.FareClassID " +
                "WHERE t.TicketID = @t AND b.PassengerID = @p " +
                "AND NOT EXISTS (SELECT 1 FROM Ticket x WHERE x.FlightID = s2.FlightID AND x.SeatNumber = s2.SeatNumber AND x.Status <> 'cancelled') " +
                "ORDER BY LEN(s2.SeatNumber), s2.SeatNumber", psSeats);
            foreach (DataRow row in seats.Rows)
            {
                FreeSeats.Add(Row.Str(row, "SeatNumber"));
            }
        }
    }

    private static void SortByDate(List<BookingRow> rows)
    {
        for (int i = 0; i < rows.Count - 1; i++)
        {
            for (int j = i + 1; j < rows.Count; j++)
            {
                if (rows[j].Dep < rows[i].Dep)
                {
                    BookingRow temp = rows[i];
                    rows[i] = rows[j];
                    rows[j] = temp;
                }
            }
        }
    }

    public IActionResult OnPostCancel(int id)
    {
        BookResult res = _svc.Cancel(id, PassengerId);
        if (res.Ok) Ok(res.Message); else Err(res.Message);
        return RedirectToPage();
    }

    public IActionResult OnPostChange(int ticketId, string seat)
    {
        BookResult res = _svc.ChangeSeat(ticketId, seat, PassengerId);
        if (res.Ok) Ok(res.Message); else Err(res.Message);
        return RedirectToPage();
    }
}
