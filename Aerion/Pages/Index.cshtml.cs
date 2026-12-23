namespace Aerion.Pages;

// Landing page model: loads the airports shown on the public home page.
public class IndexModel : AppPage
{
    // Passes the database helper to the base page model.
    public IndexModel(Db db) : base(db) { }

    public List<AirportRow> Airports { get; private set; } = new();

    // Loads every airport sorted by city for the search selects.
    public void OnGet()
    {
        // Read all airports ordered by city.
        DataTable table = Db.Select("SELECT Code, City FROM Airport ORDER BY City");
        // Convert each database row into an AirportRow for the view.
        foreach (DataRow row in table.Rows)
        {
            AirportRow airport = new AirportRow();
            airport.Code = Row.Str(row, "Code");
            airport.City = Row.Str(row, "City");
            Airports.Add(airport);
        }
    }
}
