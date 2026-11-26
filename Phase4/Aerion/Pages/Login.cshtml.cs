namespace Aerion.Pages;

public class LoginModel : AppPage
{
    private static readonly Dictionary<string, List<DateTime>> Failures = new();

    public LoginModel(Db db) : base(db) { }

    [BindProperty(SupportsGet = true)] public string? Next { get; set; }
    [BindProperty] public string Username { get; set; } = "";
    [BindProperty] public string Password { get; set; } = "";

    public void OnGet() { }

    public IActionResult OnPost()
    {
        string key = (Request.HttpContext.Connection.RemoteIpAddress?.ToString() ?? "") + "|" + Username.ToLower();
        lock (Failures)
        {
            var recent = Failures.GetValueOrDefault(key, new()).Where(t => t > DateTime.Now.AddMinutes(-5)).ToList();
            Failures[key] = recent;
            if (Failures.Count > 5000) Failures.Clear();
            if (recent.Count >= 5)
            {
                Err("Too many failed attempts. Try again in a few minutes.");
                return Page();
            }
        }

        var user = Db.One("SELECT UserID, PasswordHash, Role FROM UserAccount WHERE Username = @u",
            r => new { Id = r.Int("UserID"), Hash = r.Str("PasswordHash"), Role = r.Str("Role") }, ("@u", Username));
        if (user == null || !Security.Verify(Password, user.Hash))
        {
            lock (Failures) { Failures[key].Add(DateTime.Now); }
            Err("Invalid username or password.");
            return Page();
        }

        HttpContext.Session.Clear();
        HttpContext.Session.SetInt32("uid", user.Id);
        HttpContext.Session.SetString("role", user.Role);
        // One Person row per account. The same PersonID is the key of Employee and of Passenger,
        // so a staff member who also flies simply has both rows.
        var person = Db.One(
            "SELECT p.PersonID, p.Name, " +
            "CASE WHEN e.PersonID IS NOT NULL THEN 1 ELSE 0 END AS IsEmployee, " +
            "CASE WHEN ps.PersonID IS NOT NULL THEN 1 ELSE 0 END AS IsPassenger " +
            "FROM Person p LEFT JOIN Employee e ON e.PersonID = p.PersonID LEFT JOIN Passenger ps ON ps.PersonID = p.PersonID " +
            "WHERE p.UserID = @u",
            r => new { Id = r.Int("PersonID"), Name = r.Str("Name"), IsEmployee = r.Int("IsEmployee") == 1, IsPassenger = r.Int("IsPassenger") == 1 },
            ("@u", user.Id));
        if (person == null)
        {
            Err("This account has no profile. Ask an administrator.");
            return Page();
        }
        HttpContext.Session.SetString("name", person.Name);
        if (person.IsEmployee) HttpContext.Session.SetInt32("eid", person.Id);
        if (person.IsPassenger) HttpContext.Session.SetInt32("pid", person.Id);

        // Only local paths are allowed, so nobody can bounce a user to another site.
        if (!string.IsNullOrEmpty(Next) && Url.IsLocalUrl(Next) && user.Role != "admin") return LocalRedirect(Next);
        return RedirectToPage(user.Role == "admin" ? "/Admin/Index" : user.Role == "staff" ? "/Staff/Index" : "/MyBookings");
    }
}
