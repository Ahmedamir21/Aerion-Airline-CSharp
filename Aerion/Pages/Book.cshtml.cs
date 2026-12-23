namespace Aerion.Pages;

public class BookModel : AppPage
{
    private readonly BookingService _svc;

    // Inject the database context and booking service.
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

    // Check whether the requested seat is already taken on this flight.
    public bool IsSeatTaken(string seat)
    {
        // Scan the list of taken seat numbers.
        for (int i = 0; i < Taken.Count; i++)
        {
            // Return true as soon as a matching seat is found.
            if (Taken[i] == seat) return true;
        }
        // Seat is not in the taken list.
        return false;
    }

    // Check whether the row number is an exit row.
    public bool IsExitRow(int number)
    {
        // Scan the list of exit row numbers.
        for (int i = 0; i < ExitRows.Count; i++)
        {
            // Return true as soon as the row matches an exit row.
            if (ExitRows[i] == number) return true;
        }
        // Row is not an exit row.
        return false;
    }

    // Handle GET by loading the flight or redirecting back to search.
    public IActionResult OnGet()
    {
        // Render the page when loading succeeds, otherwise redirect to search.
        return Load() ? Page() : RedirectToPage("/Search");
    }

    // Handle POST by validating seats, resolving the passenger and booking.
    public IActionResult OnPost()
    {
        // Split the comma-separated seat input into raw parts.
        string[] parts = Seats.Split(',');
        // Hold the cleaned, de-duplicated seat selections.
        List<string> seats = new List<string>();
        // Normalize each part and skip blanks or duplicates.
        foreach (string part in parts)
        {
            // Trim surrounding whitespace.
            string seat = part.Trim();
            // Skip empty entries.
            if (seat == "") continue;
            // Track whether this seat was already added.
            bool exists = false;
            // Check earlier selections for a duplicate.
            for (int i = 0; i < seats.Count; i++)
            {
                // Mark the seat as duplicate when an earlier match is found.
                if (seats[i] == seat) exists = true;
            }
            // Add only unique seat numbers.
            if (!exists) seats.Add(seat);
        }

        // Start with the signed-in passenger and detect counter booking mode.
        int? passengerId = PassengerId;
        bool counter = CounterMode;
        // Resolve the target passenger from username when staff books at the counter.
        if (counter)
        {
            // Counter booking: the staff member books on behalf of an existing passenger.
            // Bind the requested username for the passenger lookup.
            Dictionary<string, object?> ps = new Dictionary<string, object?>();
            ps.Add("@u", PassengerUsername ?? "");
            // Look up the passenger matching the entered username.
            DataTable passengers = Db.Select(
                "SELECT ps.PersonID FROM Passenger ps JOIN Person pe ON pe.PersonID = ps.PersonID JOIN UserAccount u ON u.UserID = pe.UserID WHERE u.Username = @u", ps);
            // Reject unknown usernames and redirect back to the flight page.
            if (passengers.Rows.Count == 0)
            {
                Err("Enter the username of an existing passenger.");
                // Preserve the flight ID in the redirect route.
                RouteValueDictionary route = new RouteValueDictionary();
                route.Add("Id", Id);
                return RedirectToPage(route);
            }
            // Use the found passenger's PersonID as the booking passenger.
            passengerId = Row.Int(passengers.Rows[0], "PersonID");
        }
        // Book the seats with counter or online payment settings.
        BookResult result = _svc.Book(Id, passengerId!.Value, seats, counter ? "cash" : Method, counter ? 0 : MilesUnits,
            staffDiscount: !counter && StaffDiscount > 0);
        // Handle a failed booking by reporting the error and returning to the flight.
        if (!result.Ok)
        {
            Err(result.Message);
            // Preserve the flight ID in the redirect route.
            RouteValueDictionary route = new RouteValueDictionary();
            route.Add("Id", Id);
            return RedirectToPage(route);
        }
        // Report success and redirect to the staff dashboard or bookings list.
        Ok(result.Message);
        return RedirectToPage(counter ? "/Staff/Index" : "/MyBookings");
    }

    // Load flight details, seat layout and loyalty data for the page.
    private bool Load()
    {
        // Bind the flight ID as the query parameter.
        Dictionary<string, object?> ps = new Dictionary<string, object?>();
        ps.Add("@f", Id);
        // Fetch the flight with its route, aircraft and base fare.
        DataTable flights = Db.Select(
            "SELECT f.FlightNumber, f.DepartureDateTime, f.Status, ac.Model, ac.SeatCount, r.BaseFare, a.Code AS FromCode, b.Code AS ToCode " +
            "FROM Flight f JOIN Route r ON r.RouteID = f.RouteID JOIN Airport a ON a.AirportID = r.DepAirportID " +
            "JOIN Airport b ON b.AirportID = r.ArrAirportID JOIN Aircraft ac ON ac.AircraftID = f.AircraftID WHERE f.FlightID = @f", ps);
        // Stop when the flight does not exist.
        if (flights.Rows.Count == 0)
        {
            Err("This flight is not open for booking.");
            return false;
        }
        // Read the flight's status and departure time.
        DataRow flight = flights.Rows[0];
        string status = Row.Str(flight, "Status");
        DateTime dep = Row.Date(flight, "DepartureDateTime");
        // Reject cancelled flights and flights that have already departed.
        if (status == "cancelled" || dep <= DateTime.Now)
        {
            Err("This flight is not open for booking.");
            return false;
        }

        // Populate the flight summary and cabin prices shown on the page.
        FlightNumber = Row.Str(flight, "FlightNumber");
        RouteText = Row.Str(flight, "FromCode") + " → " + Row.Str(flight, "ToCode");
        Dep = dep;
        Model = Row.Str(flight, "Model");
        decimal fare = Row.Dec(flight, "BaseFare");
        Economy = fare * BookingService.PriceFactor("Economy");
        Business = fare * BookingService.PriceFactor("Business");
        // Build the seat layout and collect its exit row numbers.
        int totalSeats = Row.Int(flight, "SeatCount");
        // Holds the exit rows returned by the layout builder.
        List<int> exits;
        Cabins = SeatLayout.Build(totalSeats, out exits);
        ExitRows = exits;

        // Load active tickets so their seats can be marked as taken.
        DataTable takenSeats = Db.Select("SELECT SeatNumber FROM Ticket WHERE FlightID = @f AND Status <> 'cancelled'", ps);
        // Add each taken seat number to the lookup list.
        foreach (DataRow row in takenSeats.Rows)
        {
            Taken.Add(Row.Str(row, "SeatNumber"));
        }

        // Load loyalty miles and redeemable units for signed-in passengers.
        if (PassengerId != null)
        {
            Miles = _svc.MilesBalance(PassengerId.Value);
            MaxUnits = Math.Min(BookingService.MaxDiscountUnits, Miles / BookingService.MilesPerDiscount);
        }
        return true;
    }
}
