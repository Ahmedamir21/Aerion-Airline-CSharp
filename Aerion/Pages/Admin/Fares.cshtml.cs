namespace Aerion.Pages.Admin;

// Fare class row with its price factor and miles multiplier.
public class FareRow
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
    public decimal Miles { get; set; }
}

// Admin page for viewing fare classes and updating their miles multipliers.
public class FaresModel : AppPage
{
    // Inject the database helper through the base page model.
    public FaresModel(Db db) : base(db) { }
    // Restrict fare management to administrators.
    protected override string[] AllowedRoles => new[] { "admin" };

    // Fare classes loaded for the view.
    public List<FareRow> Classes { get; set; } = new();

    // Load every fare class and compute its displayed price factor.
    public void OnGet()
    {
        // Query fare classes and their miles rates.
        DataTable table = Db.Select("SELECT FareClassID, ClassName, MilesRate FROM FareClass");
        // Map each fare class row for the view.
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

    // Update one fare class's miles multiplier after validation.
    public IActionResult OnPost(int id, decimal miles)
    {
        // Reject multipliers outside the allowed range.
        if (miles <= 0 || miles > 10) Err("Miles multiplier must be between 0 and 10.");
        // Save a valid multiplier.
        else
        {
            // Bind the multiplier and fare class identifier.
            Dictionary<string, object?> ps = new Dictionary<string, object?>();
            ps.Add("@m", miles);
            ps.Add("@i", id);
            // Update the fare class and report success.
            Db.Execute("UPDATE FareClass SET MilesRate = @m WHERE FareClassID = @i", ps);
            Ok("Saved.");
        }
        // Return to the fare classes page.
        return RedirectToPage();
    }
}
