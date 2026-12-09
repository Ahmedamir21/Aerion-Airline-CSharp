namespace Aerion.Pages.Admin;

public class RouteRevenue
{
    public string Route { get; set; } = "";
    public int Sold { get; set; }
    public decimal Revenue { get; set; }
}

public class FlightFill
{
    public string Flight { get; set; } = "";
    public string Route { get; set; } = "";
    public DateTime Dep { get; set; }
    public int Total { get; set; }
    public int Sold { get; set; }
    public double Percent { get; set; }
}

public class RouteSold
{
    public string Route { get; set; } = "";
    public int Sold { get; set; }
}

public class ReportsModel : AppPage
{
    public ReportsModel(Db db) : base(db) { }
    protected override string[] AllowedRoles => new[] { "admin" };

    public List<RouteRevenue> ByRoute { get; set; } = new();
    public List<FlightFill> Fill { get; set; } = new();
    public List<RouteSold> TopRoutes { get; set; } = new();
    public decimal TotalRevenue { get; set; }
    public int Bookings { get; set; }
    public int Cancelled { get; set; }

    public void OnGet()
    {
        // Revenue per route (only tickets that were not cancelled).
        DataTable routes = Db.Select(
            "SELECT a.Code + N' → ' + b.Code AS Route, COUNT(t.TicketID) AS Sold, ISNULL(SUM(t.FarePaid),0) AS Revenue " +
            "FROM Route r JOIN Airport a ON a.AirportID = r.DepAirportID JOIN Airport b ON b.AirportID = r.ArrAirportID " +
            "JOIN Flight f ON f.RouteID = r.RouteID LEFT JOIN Ticket t ON t.FlightID = f.FlightID AND t.Status <> 'cancelled' " +
            "GROUP BY a.Code, b.Code ORDER BY Revenue DESC");
        foreach (DataRow row in routes.Rows)
        {
            RouteRevenue item = new RouteRevenue();
            item.Route = Row.Str(row, "Route");
            item.Sold = Row.Int(row, "Sold");
            item.Revenue = Row.Dec(row, "Revenue");
            ByRoute.Add(item);
        }

        // How full each flight is.
        DataTable flights = Db.Select(
            "SELECT TOP 40 f.FlightNumber, a.Code + N' → ' + b.Code AS Route, f.DepartureDateTime, ac.SeatCount AS Total, COUNT(t.TicketID) AS Sold " +
            "FROM Flight f JOIN Route r ON r.RouteID = f.RouteID JOIN Airport a ON a.AirportID = r.DepAirportID JOIN Airport b ON b.AirportID = r.ArrAirportID " +
            "JOIN Aircraft ac ON ac.AircraftID = f.AircraftID LEFT JOIN Ticket t ON t.FlightID = f.FlightID AND t.Status <> 'cancelled' " +
            "GROUP BY f.FlightID, f.FlightNumber, a.Code, b.Code, f.DepartureDateTime, ac.SeatCount ORDER BY 100.0 * COUNT(t.TicketID) / ac.SeatCount DESC");
        foreach (DataRow row in flights.Rows)
        {
            FlightFill item = new FlightFill();
            item.Flight = Row.Str(row, "FlightNumber");
            item.Route = Row.Str(row, "Route");
            item.Dep = Row.Date(row, "DepartureDateTime");
            item.Total = Row.Int(row, "Total");
            item.Sold = Row.Int(row, "Sold");
            if (item.Total == 0) item.Percent = 0;
            else item.Percent = 100.0 * item.Sold / item.Total;
            Fill.Add(item);
        }

        // The five routes that sell most tickets.
        List<RouteRevenue> sorted = new List<RouteRevenue>();
        foreach (RouteRevenue route in ByRoute) sorted.Add(route);
        for (int i = 0; i < sorted.Count - 1; i++)
        {
            for (int j = i + 1; j < sorted.Count; j++)
            {
                if (sorted[j].Sold > sorted[i].Sold ||
                    (sorted[j].Sold == sorted[i].Sold && string.Compare(sorted[j].Route, sorted[i].Route) < 0))
                {
                    RouteRevenue temp = sorted[i];
                    sorted[i] = sorted[j];
                    sorted[j] = temp;
                }
            }
        }
        for (int i = 0; i < sorted.Count && i < 5; i++)
        {
            RouteSold item = new RouteSold();
            item.Route = sorted[i].Route;
            item.Sold = sorted[i].Sold;
            TopRoutes.Add(item);
        }

        foreach (RouteRevenue route in ByRoute) TotalRevenue += route.Revenue;
        Bookings = Db.Int("SELECT COUNT(*) FROM Booking WHERE Status = 'confirmed'");
        Cancelled = Db.Int("SELECT COUNT(*) FROM Booking WHERE Status = 'cancelled'");
    }
}
