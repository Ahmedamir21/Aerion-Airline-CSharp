namespace Aerion.Pages;

public class MileRow
{
    public DateTime When { get; set; }
    public int Miles { get; set; }
    public string Reason { get; set; } = "";
}

public class AccountModel : AppPage
{
    public AccountModel(Db db) : base(db) { }

    protected override string[] AllowedRoles => SignedInRoles;
    protected override bool RequiresPassengerProfile => true;

    public int Balance { get; set; }
    public List<MileRow> History { get; set; } = new();

    public void OnGet()
    {
        Dictionary<string, object?> ps = new Dictionary<string, object?>();
        ps.Add("@p", PassengerId);
        Balance = Db.Int("SELECT MilesBalance FROM LoyaltyAccount WHERE PassengerID = @p", ps);

        DataTable table = Db.Select(
            "SELECT TOP 30 m.EntryDate, m.Miles, m.Note FROM LoyaltyMiles m JOIN LoyaltyAccount la ON la.LoyaltyID = m.LoyaltyID " +
            "WHERE la.PassengerID = @p ORDER BY m.EntryDate DESC, m.EntryNo DESC", ps);
        foreach (DataRow row in table.Rows)
        {
            MileRow item = new MileRow();
            item.When = Row.Date(row, "EntryDate");
            item.Miles = Row.Int(row, "Miles");
            item.Reason = Row.Str(row, "Note");
            History.Add(item);
        }
    }
}
