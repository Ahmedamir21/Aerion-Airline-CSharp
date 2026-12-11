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
    public SearchModel(Db db) : base(db) { }

    [BindProperty(SupportsGet = true)] public string? Origin { get; set; }
    [BindProperty(SupportsGet = true)] public string? Destination { get; set; }
    [BindProperty(SupportsGet = true)] public DateTime? Date { get; set; }

    public List<FlightRow> Flights { get; set; } = new();
    public List<AirportRow> Airports { get; set; } = new();
    public bool Searched { get; set; }
    public bool Fallback { get; set; }

    public void OnGet()
    {
        DataTable airports = Db.Select("SELECT Code, City FROM Airport ORDER BY City");
        foreach (DataRow row in airports.Rows)
        {
            AirportRow airport = new AirportRow();
            airport.Code = Row.Str(row, "Code");
            airport.City = Row.Str(row, "City");
            Airports.Add(airport);
        }

        string o = (Origin ?? "").Trim().ToUpper();
        string d = (Destination ?? "").Trim().ToUpper();
        if (o == "" && d == "") return;
        if (o != "" && o == d)
        {
            Err("Choose different departure and arrival airports.");
            return;
        }
        Searched = true;
        DateTime start = Date.HasValue && Date.Value > DateTime.Now ? Date.Value.Date : DateTime.Now;
        Flights = Load(o, d, start);
        if (Date.HasValue && Flights.Count == 0)
        {
            Fallback = true;
            Flights = Load(o, d, DateTime.Now);
        }
    }

    private List<FlightRow> Load(string o, string d, DateTime start)
    {
        // Origin and destination are optional filters: an empty value matches everything.
        Dictionary<string, object?> ps = new Dictionary<string, object?>();
        ps.Add("@start", start);
        ps.Add("@o", o);
        ps.Add("@d", d);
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

        List<FlightRow> list = new List<FlightRow>();
        foreach (DataRow row in table.Rows)
        {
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
            flight.Business = Math.Round(Row.Dec(row, "BaseFare") * BookingService.BusinessFareFactor, 2);
            flight.Free = Row.Int(row, "Free");
            list.Add(flight);
        }
        return list;
    }
}
