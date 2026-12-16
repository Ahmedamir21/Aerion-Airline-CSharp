namespace Aerion.Pages;

public class BookModel : AppPage
{
    private readonly BookingService _svc;

    public BookModel(Db db, BookingService svc) : base(db)
    {
        _svc = svc;
    }

    protected override string[] AllowedRoles => SignedInRoles;

    // Staff can still book at the counter without a passenger profile.
    protected override bool RequiresPassengerProfile => Role != "staff";

    [BindProperty(SupportsGet = true)] public int Id { get; set; }
    [BindProperty] public string Seats { get; set; } = "";
    [BindProperty] public string Method { get; set; } = "card";
    [BindProperty] public int MilesUnits { get; set; }
    [BindProperty] public string? PassengerUsername { get; set; }
    [BindProperty] public string BookingFor { get; set; } = "self";

    public string FlightNumber { get; set; } = "";
    public string RouteText { get; set; } = "";
    public DateTime Dep { get; set; }
    public string Model { get; set; } = "";
    public decimal Economy { get; set; }
    public decimal Business { get; set; }
    public List<Cabin> Cabins { get; set; } = new();
    public List<int> ExitRows { get; set; } = new();
    public List<string> Taken { get; set; } = new();
    public int Miles { get; set; }
    public int MaxUnits { get; set; }
    public bool CanCounter => Role == "staff";
    public bool HasProfile => PassengerId != null;
    public bool CounterMode => CanCounter && (!HasProfile || BookingFor == "other");
    public int StaffDiscount => Role == "staff" || Role == "admin" ? BookingService.StaffDiscountPercent : 0;

    public bool IsSeatTaken(string seat)
    {
        for (int i = 0; i < Taken.Count; i++)
        {
            if (Taken[i] == seat) return true;
        }
        return false;
    }

    public bool IsExitRow(int number)
    {
        for (int i = 0; i < ExitRows.Count; i++)
        {
            if (ExitRows[i] == number) return true;
        }
        return false;
    }

    public IActionResult OnGet()
    {
        return Load() ? Page() : RedirectToPage("/Search");
    }

    public IActionResult OnPost()
    {
        string[] parts = Seats.Split(',');
        List<string> seats = new List<string>();
        foreach (string part in parts)
        {
            string seat = part.Trim();
            if (seat == "") continue;
            bool exists = false;
            for (int i = 0; i < seats.Count; i++)
            {
                if (seats[i] == seat) exists = true;
            }
            if (!exists) seats.Add(seat);
        }

        int? passengerId = PassengerId;
        bool counter = CounterMode;
        if (counter)
        {
            // Counter booking: the staff member books on behalf of an existing passenger.
            Dictionary<string, object?> ps = new Dictionary<string, object?>();
            ps.Add("@u", PassengerUsername ?? "");
            DataTable passengers = Db.Select(
                "SELECT ps.PersonID FROM Passenger ps JOIN Person pe ON pe.PersonID = ps.PersonID JOIN UserAccount u ON u.UserID = pe.UserID WHERE u.Username = @u", ps);
            if (passengers.Rows.Count == 0)
            {
                Err("Enter the username of an existing passenger.");
                RouteValueDictionary route = new RouteValueDictionary();
                route.Add("Id", Id);
                return RedirectToPage(route);
            }
            passengerId = Row.Int(passengers.Rows[0], "PersonID");
        }
        BookResult result = _svc.Book(Id, passengerId!.Value, seats, counter ? "cash" : Method, counter ? 0 : MilesUnits,
            staffDiscount: !counter && StaffDiscount > 0);
        if (!result.Ok)
        {
            Err(result.Message);
            RouteValueDictionary route = new RouteValueDictionary();
            route.Add("Id", Id);
            return RedirectToPage(route);
        }
        Ok(result.Message);
        return RedirectToPage(counter ? "/Staff/Index" : "/MyBookings");
    }

    private bool Load()
    {
        Dictionary<string, object?> ps = new Dictionary<string, object?>();
        ps.Add("@f", Id);
        DataTable flights = Db.Select(
            "SELECT f.FlightNumber, f.DepartureDateTime, f.Status, ac.Model, ac.SeatCount, r.BaseFare, a.Code AS FromCode, b.Code AS ToCode " +
            "FROM Flight f JOIN Route r ON r.RouteID = f.RouteID JOIN Airport a ON a.AirportID = r.DepAirportID " +
            "JOIN Airport b ON b.AirportID = r.ArrAirportID JOIN Aircraft ac ON ac.AircraftID = f.AircraftID WHERE f.FlightID = @f", ps);
        if (flights.Rows.Count == 0)
        {
            Err("This flight is not open for booking.");
            return false;
        }
        DataRow flight = flights.Rows[0];
        string status = Row.Str(flight, "Status");
        DateTime dep = Row.Date(flight, "DepartureDateTime");
        if (status == "cancelled" || dep <= DateTime.Now)
        {
            Err("This flight is not open for booking.");
            return false;
        }

        FlightNumber = Row.Str(flight, "FlightNumber");
        RouteText = Row.Str(flight, "FromCode") + " → " + Row.Str(flight, "ToCode");
        Dep = dep;
        Model = Row.Str(flight, "Model");
        decimal fare = Row.Dec(flight, "BaseFare");
        Economy = fare * BookingService.PriceFactor("Economy");
        Business = fare * BookingService.PriceFactor("Business");
        int totalSeats = Row.Int(flight, "SeatCount");
        List<int> exits;
        Cabins = SeatLayout.Build(totalSeats, out exits);
        ExitRows = exits;

        DataTable takenSeats = Db.Select("SELECT SeatNumber FROM Ticket WHERE FlightID = @f AND Status <> 'cancelled'", ps);
        foreach (DataRow row in takenSeats.Rows)
        {
            Taken.Add(Row.Str(row, "SeatNumber"));
        }

        if (PassengerId != null)
        {
            Miles = _svc.MilesBalance(PassengerId.Value);
            MaxUnits = Math.Min(BookingService.MaxDiscountUnits, Miles / BookingService.MilesPerDiscount);
        }
        return true;
    }
}
