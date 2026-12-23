namespace Aerion.Pages.Admin;

// Aggregated ticket count and revenue for one route.
public class RouteRevenue
{
    public string Route { get; set; } = "";
    public int Sold { get; set; }
    public decimal Revenue { get; set; }
}

// Occupancy summary for one flight.
public class FlightFill
{
    public string Flight { get; set; } = "";
    public string Route { get; set; } = "";
    public DateTime Dep { get; set; }
    public int Total { get; set; }
    public int Sold { get; set; }
    public double Percent { get; set; }
}

// Route and sold-ticket count used in the top-routes list.
public class RouteSold
{
    public string Route { get; set; } = "";
    public int Sold { get; set; }
}

// Admin reporting page with revenue, flight fill and top-route summaries.
public class ReportsModel : AppPage
{
    // Inject the database helper through the base page model.
    public ReportsModel(Db db) : base(db) { }
    // Restrict reports to administrators.
    protected override string[] AllowedRoles => new[] { "admin" };

    // Revenue and ticket counts grouped by route.
    public List<RouteRevenue> ByRoute { get; set; } = new();
    // Seat occupancy for the busiest flights.
    public List<FlightFill> Fill { get; set; } = new();
    // Five routes with the most tickets sold.
    public List<RouteSold> TopRoutes { get; set; } = new();
    // Total revenue across all routes.
    public decimal TotalRevenue { get; set; }
    // Count of confirmed bookings.
    public int Bookings { get; set; }
    // Count of cancelled bookings.
    public int Cancelled { get; set; }

    // Build the revenue, flight-fill and top-route reports.
    public void OnGet()
    {
        // Revenue per route (only tickets that were not cancelled).
        DataTable routes = Db.Select(
            "SELECT a.Code + N' → ' + b.Code AS Route, COUNT(t.TicketID) AS Sold, ISNULL(SUM(t.FarePaid),0) AS Revenue " +
            "FROM Route r JOIN Airport a ON a.AirportID = r.DepAirportID JOIN Airport b ON b.AirportID = r.ArrAirportID " +
            "JOIN Flight f ON f.RouteID = r.RouteID LEFT JOIN Ticket t ON t.FlightID = f.FlightID AND t.Status <> 'cancelled' " +
            "GROUP BY a.Code, b.Code ORDER BY Revenue DESC");
        // Map each route row into the revenue report.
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
        // Map each flight row and calculate its occupancy percentage.
        foreach (DataRow row in flights.Rows)
        {
            FlightFill item = new FlightFill();
            item.Flight = Row.Str(row, "FlightNumber");
            item.Route = Row.Str(row, "Route");
            item.Dep = Row.Date(row, "DepartureDateTime");
            item.Total = Row.Int(row, "Total");
            item.Sold = Row.Int(row, "Sold");
            // Avoid division by zero for an aircraft with no seats.
            if (item.Total == 0) item.Percent = 0;
            // Compute the percentage of seats sold for this flight.
            else item.Percent = 100.0 * item.Sold / item.Total;
            // Store the completed flight fill row.
            Fill.Add(item);
        }

        // The five routes that sell most tickets.
        List<RouteRevenue> sorted = new List<RouteRevenue>();
        // Copy the routes so the original report order stays intact.
        foreach (RouteRevenue route in ByRoute) sorted.Add(route);
        // Sort routes by tickets sold using an in-place selection sort.
        for (int i = 0; i < sorted.Count - 1; i++)
        {
            // Compare the current route with each later route.
            for (int j = i + 1; j < sorted.Count; j++)
            {
                // Swap when a later route has more sales or ties alphabetically first.
                if (sorted[j].Sold > sorted[i].Sold ||
                    (sorted[j].Sold == sorted[i].Sold && string.Compare(sorted[j].Route, sorted[i].Route) < 0))
                {
                    // Exchange the two routes in the sorted list.
                    RouteRevenue temp = sorted[i];
                    sorted[i] = sorted[j];
                    sorted[j] = temp;
                }
            }
        }
        // Take at most the first five routes for the top-routes list.
        for (int i = 0; i < sorted.Count && i < 5; i++)
        {
            RouteSold item = new RouteSold();
            item.Route = sorted[i].Route;
            item.Sold = sorted[i].Sold;
            TopRoutes.Add(item);
        }

        // Sum all route revenue into the overall total.
        foreach (RouteRevenue route in ByRoute) TotalRevenue += route.Revenue;
        // Count confirmed and cancelled bookings for the summary cards.
        Bookings = Db.Int("SELECT COUNT(*) FROM Booking WHERE Status = 'confirmed'");
        Cancelled = Db.Int("SELECT COUNT(*) FROM Booking WHERE Status = 'cancelled'");
    }
}
