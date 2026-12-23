using System.Text.RegularExpressions;

namespace Aerion.Pages.Admin;

// Staff or admin account row displayed in the user list.
public class AccountRow
{
    public string Username { get; set; } = "";
    public string Role { get; set; } = "";
    public string Name { get; set; } = "";
}

// Admin page for listing staff accounts and creating new ones.
public class UsersModel : AppPage
{
    // Inject the database helper through the base page model.
    public UsersModel(Db db) : base(db) { }
    // Restrict user management to administrators.
    protected override string[] AllowedRoles => new[] { "admin" };

    // Staff and admin accounts loaded for the list.
    public List<AccountRow> Accounts { get; set; } = new();

    // Load all non-passenger accounts for the user list.
    public void OnGet()
    {
        // Query staff and admin accounts with their linked person names.
        DataTable table = Db.Select("SELECT u.Username, u.Role, p.Name FROM UserAccount u JOIN Person p ON p.UserID = u.UserID WHERE u.Role <> 'passenger' ORDER BY u.Role, u.Username");
        // Map each account row for the view.
        foreach (DataRow row in table.Rows)
        {
            AccountRow account = new AccountRow();
            account.Username = Row.Str(row, "Username");
            account.Role = Row.Str(row, "Role");
            account.Name = Row.Str(row, "Name");
            Accounts.Add(account);
        }
    }

    // Validate the form and create a new staff or admin account.
    public IActionResult OnPost(string username, string name, string role, string password)
    {
        // Normalize the username before validation.
        string user = username ?? "";
        // Restrict new accounts to the staff or admin roles.
        if (role != "staff" && role != "admin") Err("Choose staff or admin.");
        // Require a valid username format and a non-empty name.
        else if (!Regex.IsMatch(user, "^[A-Za-z0-9_.-]{3,50}$") || string.IsNullOrWhiteSpace(name)) Err("Enter a valid username and name.");
        // Require a password of at least eight characters.
        else if ((password ?? "").Length < 8) Err("Password must be at least 8 characters.");
        // Check uniqueness before creating the account.
        else
        {
            // Bind the username parameter.
            Dictionary<string, object?> ps = new Dictionary<string, object?>();
            ps.Add("@u", user);
            // Reject a username that is already taken.
            if (Db.Int("SELECT COUNT(*) FROM UserAccount WHERE Username = @u", ps) > 0) Err("Username already exists.");
            // Create the account with a role-specific display title.
            else
            {
                Seeder.AddUser(Db, user, password!, role, name.Trim(), role == "admin" ? "Administrator" : "Airline staff");
                Ok("Account created.");
            }
        }
        // Return to the users page.
        return RedirectToPage();
    }
}
