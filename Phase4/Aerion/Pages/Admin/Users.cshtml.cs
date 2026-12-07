using System.Text.RegularExpressions;

namespace Aerion.Pages.Admin;

public class AccountRow
{
    public string Username { get; set; } = "";
    public string Role { get; set; } = "";
    public string Name { get; set; } = "";
}

public class UsersModel : AppPage
{
    public UsersModel(Db db) : base(db) { }
    protected override string[] AllowedRoles => new[] { "admin" };

    public List<AccountRow> Accounts { get; set; } = new();

    public void OnGet()
    {
        DataTable table = Db.Select("SELECT u.Username, u.Role, p.Name FROM UserAccount u JOIN Person p ON p.UserID = u.UserID WHERE u.Role <> 'passenger' ORDER BY u.Role, u.Username");
        foreach (DataRow row in table.Rows)
        {
            AccountRow account = new AccountRow();
            account.Username = Row.Str(row, "Username");
            account.Role = Row.Str(row, "Role");
            account.Name = Row.Str(row, "Name");
            Accounts.Add(account);
        }
    }

    public IActionResult OnPost(string username, string name, string role, string password)
    {
        string user = username ?? "";
        if (role != "staff" && role != "admin") Err("Choose staff or admin.");
        else if (!Regex.IsMatch(user, "^[A-Za-z0-9_.-]{3,50}$") || string.IsNullOrWhiteSpace(name)) Err("Enter a valid username and name.");
        else if ((password ?? "").Length < 8) Err("Password must be at least 8 characters.");
        else
        {
            Dictionary<string, object?> ps = new Dictionary<string, object?>();
            ps.Add("@u", user);
            if (Db.Int("SELECT COUNT(*) FROM UserAccount WHERE Username = @u", ps) > 0) Err("Username already exists.");
            else
            {
                Seeder.AddUser(Db, user, password!, role, name.Trim(), role == "admin" ? "Administrator" : "Airline staff");
                Ok("Account created.");
            }
        }
        return RedirectToPage();
    }
}
