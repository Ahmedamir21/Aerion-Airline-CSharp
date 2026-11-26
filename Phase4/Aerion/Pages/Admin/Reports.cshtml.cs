namespace Aerion.Pages.Admin;

public class ReportsModel : AppPage
{
    public ReportsModel(Db db) : base(db) { }
    protected override string[] AllowedRoles => new[] { "admin" };

    public List<(string Route, int Sold, decimal Revenue)> ByRoute { get; set; } = new();
    public List<(string Flight, string Route, DateTime Dep, int Total, int Sold, double Percent)> Fill { get; set; } = new();
    public List<(string Route, int Sold)> TopRoutes { get; set; } = new();
    public decimal TotalRevenue { get; set; }
    public int Bookings { get; set; }
    public int Cancelled { get; set; }

    public void OnGet()
    {
        // Revenue per route (only tickets that were not cancelled).
        ByRoute = Db.Query(
            "SELECT a.Code + ' → ' + b.Code AS Route, COUNT(t.TicketID) AS Sold, ISNULL(SUM(t.FarePaid),0) AS Revenue " +
            "FROM Route r JOIN Airport a ON a.AirportID = r.DepAirportID JOIN Airport b ON b.AirportID = r.ArrAirportID " +
            "JOIN Flight f ON f.RouteID = r.RouteID LEFT JOIN Ticket t ON t.FlightID = f.FlightID AND t.Status <> 'cancelled' " +
            "GROUP BY a.Code, b.Code ORDER BY Revenue DESC",
            r => (r.Str("Route"), r.Int("Sold"), r.Dec("Revenue")));
        // How full each flight is.
        Fill = Db.Query(
            "SELECT TOP 40 f.FlightNumber, a.Code + ' → ' + b.Code AS Route, f.DepartureDateTime, ac.SeatCount AS Total, COUNT(t.TicketID) AS Sold " +
            "FROM Flight f JOIN Route r ON r.RouteID = f.RouteID JOIN Airport a ON a.AirportID = r.DepAirportID JOIN Airport b ON b.AirportID = r.ArrAirportID " +
            "JOIN Aircraft ac ON ac.AircraftID = f.AircraftID LEFT JOIN Ticket t ON t.FlightID = f.FlightID AND t.Status <> 'cancelled' " +
            "GROUP BY f.FlightID, f.FlightNumber, a.Code, b.Code, f.DepartureDateTime, ac.SeatCount ORDER BY 100.0 * COUNT(t.TicketID) / ac.SeatCount DESC",
            r => (r.Str("FlightNumber"), r.Str("Route"), r.Date("DepartureDateTime"), r.Int("Total"), r.Int("Sold"), r.Int("Total") == 0 ? 0 : 100.0 * r.Int("Sold") / r.Int("Total")));
        // The five routes that sell most tickets.
        TopRoutes = ByRoute.OrderByDescending(x => x.Sold).ThenBy(x => x.Route).Take(5).Select(x => (x.Route, x.Sold)).ToList();
        TotalRevenue = ByRoute.Sum(x => x.Revenue);
        Bookings = Db.Int("SELECT COUNT(*) FROM Booking WHERE Status = 'confirmed'");
        Cancelled = Db.Int("SELECT COUNT(*) FROM Booking WHERE Status = 'cancelled'");
    }
}
