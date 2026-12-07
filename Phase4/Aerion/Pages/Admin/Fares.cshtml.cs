namespace Aerion.Pages.Admin;

public class FareRow
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
    public decimal Miles { get; set; }
}

public class FaresModel : AppPage
{
    public FaresModel(Db db) : base(db) { }
    protected override string[] AllowedRoles => new[] { "admin" };

    public List<FareRow> Classes { get; set; } = new();

    public void OnGet()
    {
        DataTable table = Db.Select("SELECT FareClassID, ClassName, MilesRate FROM FareClass");
        foreach (DataRow row in table.Rows)
        {
            FareRow fare = new FareRow();
            fare.Id = Row.Int(row, "FareClassID");
            fare.Name = Row.Str(row, "ClassName");
            fare.Price = BookingService.PriceFactor(fare.Name);
            fare.Miles = Row.Dec(row, "MilesRate");
            Classes.Add(fare);
        }
    }

    public IActionResult OnPost(int id, decimal miles)
    {
        if (miles <= 0 || miles > 10) Err("Miles multiplier must be between 0 and 10.");
        else
        {
            Dictionary<string, object?> ps = new Dictionary<string, object?>();
            ps.Add("@m", miles);
            ps.Add("@i", id);
            Db.Execute("UPDATE FareClass SET MilesRate = @m WHERE FareClassID = @i", ps);
            Ok("Saved.");
        }
        return RedirectToPage();
    }
}
