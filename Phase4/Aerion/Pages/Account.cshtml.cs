namespace Aerion.Pages;

public class AccountModel : AppPage
{
    public AccountModel(Db db) : base(db) { }

    protected override string[] AllowedRoles => SignedInRoles;
    protected override bool RequiresPassengerProfile => true;

    public int Balance { get; set; }
    public List<(DateTime When, int Miles, string Reason)> History { get; set; } = new();

    public void OnGet()
    {
        Balance = Db.Int("SELECT MilesBalance FROM LoyaltyAccount WHERE PassengerID = @p", ("@p", PassengerId));
        History = Db.Query(
            "SELECT TOP 30 m.EntryDate, m.Miles, m.Note FROM LoyaltyMiles m JOIN LoyaltyAccount la ON la.LoyaltyID = m.LoyaltyID " +
            "WHERE la.PassengerID = @p ORDER BY m.EntryDate DESC, m.EntryNo DESC",
            r => (r.Date("EntryDate"), r.Int("Miles"), r.Str("Note")), ("@p", PassengerId));
    }
}
