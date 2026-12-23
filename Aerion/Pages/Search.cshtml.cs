namespace Aerion.Pages;

public class FlightRow
{
    public int Id { get; set; }
    public string Number { get; set; } = "";
    public string From { get; set; } = "";
    public string To { get; set; } = "";
    public DateTime Dep { get; set; }
    public DateTime Arr { get; set; }
    public string Model { get; set; } = "";
    public decimal Economy { get; set; }
    public decimal Business { get; set; }
    public int Free { get; set; }
    public string Status { get; set; } = "";
}

public class SearchModel : AppPage
{
    // Inject the database access helper for this page.
    public SearchModel(Db db) : base(db) { }

    [BindProperty(SupportsGet = true)] public string? Origin { get; set; }
    [BindProperty(SupportsGet = true)] public string? Destination { get; set; }
    [BindProperty(SupportsGet = true)] public DateTime? Date { get; set; }

    public List<FlightRow> Flights { get; set; } = new();
    public List<AirportRow> Airports { get; set; } = new();
    public bool Searched { get; set; }
    public bool Fallback { get; set; }

    // Load airport options and search results from the query string.
    public void OnGet()
    {
        // Fetch all airports ordered by city for the dropdowns.
        DataTable airports = Db.Select("SELECT Code, City FROM Airport ORDER BY City");
        // Map each airport row into a dropdown option.
        foreach (DataRow row in airports.Rows)
        {
            // Create an option and copy the airport code and city.
            AirportRow airport = new AirportRow();
            airport.Code = Row.Str(row, "Code");
            airport.City = Row.Str(row, "City");
            Airports.Add(airport);
        }

        // Normalize the optional origin and destination filters.
        string o = (Origin ?? "").Trim().ToUpper();
        string d = (Destination ?? "").Trim().ToUpper();
        // Skip the search when both filters are empty.
        if (o == "" && d == "") return;
        // Reject a search where origin and destination are the same airport.
        if (o != "" && o == d)
        {
            Err("Choose different departure and arrival airports.");
            return;
        }
        // Mark that a search ran and choose the starting date.
        Searched = true;
        DateTime start = Date.HasValue && Date.Value > DateTime.Now ? Date.Value.Date : DateTime.Now;
        // Load flights matching the filters from the starting date.
        Flights = Load(o, d, start);
        // Fall back to today's flights when the requested date has no results.
        if (Date.HasValue && Flights.Count == 0)
        {
            // Flag the fallback and reload flights departing from today.
            Fallback = true;
            Flights = Load(o, d, DateTime.Now);
        }
    }

    // Load matching flights departing from the start time onward.
    private List<FlightRow> Load(string o, string d, DateTime start)
    {
        // Origin and destination are optional filters: an empty value matches everything.
        // Bind the search parameters for the flight query.
        Dictionary<string, object?> ps = new Dictionary<string, object?>();
        ps.Add("@start", start);
        ps.Add("@o", o);
        ps.Add("@d", d);
        // Fetch up to 40 matching flights with their free seat counts.
        DataTable table = Db.Select(
            "SELECT TOP 40 f.FlightID, f.FlightNumber, f.DepartureDateTime, f.ArrivalDateTime, f.Status, ac.Model, r.BaseFare, " +
            "a.Code AS FromCode, b.Code AS ToCode, " +
            "(SELECT COUNT(*) FROM Seat s WHERE s.FlightID = f.FlightID) " +
            "- (SELECT COUNT(*) FROM Ticket t WHERE t.FlightID = f.FlightID AND t.Status <> 'cancelled') AS Free " +
            "FROM Flight f JOIN Route r ON r.RouteID = f.RouteID " +
            "JOIN Airport a ON a.AirportID = r.DepAirportID JOIN Airport b ON b.AirportID = r.ArrAirportID " +
            "JOIN Aircraft ac ON ac.AircraftID = f.AircraftID " +
            "WHERE f.DepartureDateTime >= @start AND f.Status <> 'cancelled' " +
            "AND (@o = '' OR a.Code = @o) AND (@d = '' OR b.Code = @d) ORDER BY f.DepartureDateTime", ps);

        // Hold the mapped flight rows.
        List<FlightRow> list = new List<FlightRow>();
        // Map each database row into a flight row.
        foreach (DataRow row in table.Rows)
        {
            // Create a flight row and copy the column values into it.
            FlightRow flight = new FlightRow();
            flight.Id = Row.Int(row, "FlightID");
            flight.Number = Row.Str(row, "FlightNumber");
            flight.From = Row.Str(row, "FromCode");
            flight.To = Row.Str(row, "ToCode");
            flight.Dep = Row.Date(row, "DepartureDateTime");
            flight.Arr = Row.Date(row, "ArrivalDateTime");
            flight.Model = Row.Str(row, "Model");
            flight.Status = Row.Str(row, "Status");
            flight.Economy = Row.Dec(row, "BaseFare");
            // Calculate the business fare from the base fare.
            flight.Business = Math.Round(Row.Dec(row, "BaseFare") * BookingService.BusinessFareFactor, 2);
            flight.Free = Row.Int(row, "Free");
            list.Add(flight);
        }
        return list;
    }
}
