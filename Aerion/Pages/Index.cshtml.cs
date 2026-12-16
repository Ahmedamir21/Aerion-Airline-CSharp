namespace Aerion.Pages;

public class IndexModel : AppPage
{
    public IndexModel(Db db) : base(db) { }

    public List<AirportRow> Airports { get; private set; } = new();

    public void OnGet()
    {
        DataTable table = Db.Select("SELECT Code, City FROM Airport ORDER BY City");
        foreach (DataRow row in table.Rows)
        {
            AirportRow airport = new AirportRow();
            airport.Code = Row.Str(row, "Code");
            airport.City = Row.Str(row, "City");
            Airports.Add(airport);
        }
    }
}
