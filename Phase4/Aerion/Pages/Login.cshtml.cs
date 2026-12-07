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
            List<DateTime> recent;
            if (Failures.ContainsKey(key)) recent = Failures[key];
            else recent = new List<DateTime>();

            List<DateTime> fresh = new List<DateTime>();
            foreach (DateTime time in recent)
            {
                if (time > DateTime.Now.AddMinutes(-5)) fresh.Add(time);
            }
            Failures[key] = fresh;
            if (Failures.Count > 5000) Failures.Clear();
            if (fresh.Count >= 5)
            {
                Err("Too many failed attempts. Try again in a few minutes.");
                return Page();
            }
        }

        Dictionary<string, object?> ps = new Dictionary<string, object?>();
        ps.Add("@u", Username);
        DataTable users = Db.Select("SELECT UserID, PasswordHash, Role FROM UserAccount WHERE Username = @u", ps);
        if (users.Rows.Count == 0)
        {
            lock (Failures) { Failures[key].Add(DateTime.Now); }
            Err("Invalid username or password.");
            return Page();
        }
        DataRow user = users.Rows[0];
        int userId = Row.Int(user, "UserID");
        string userRole = Row.Str(user, "Role");
        if (!Security.Verify(Password, Row.Str(user, "PasswordHash")))
        {
            lock (Failures) { Failures[key].Add(DateTime.Now); }
            Err("Invalid username or password.");
            return Page();
        }

        HttpContext.Session.Clear();
        HttpContext.Session.SetInt32("uid", userId);
        HttpContext.Session.SetString("role", userRole);
        // One Person row per account. The same PersonID is the key of Employee and of Passenger,
        // so a staff member who also flies simply has both rows.
        Dictionary<string, object?> psPerson = new Dictionary<string, object?>();
        psPerson.Add("@u", userId);
        DataTable people = Db.Select(
            "SELECT p.PersonID, p.Name, " +
            "CASE WHEN e.PersonID IS NOT NULL THEN 1 ELSE 0 END AS IsEmployee, " +
            "CASE WHEN ps.PersonID IS NOT NULL THEN 1 ELSE 0 END AS IsPassenger " +
            "FROM Person p LEFT JOIN Employee e ON e.PersonID = p.PersonID LEFT JOIN Passenger ps ON ps.PersonID = p.PersonID " +
            "WHERE p.UserID = @u", psPerson);
        if (people.Rows.Count == 0)
        {
            Err("This account has no profile. Ask an administrator.");
            return Page();
        }
        DataRow person = people.Rows[0];
        int personId = Row.Int(person, "PersonID");
        HttpContext.Session.SetString("name", Row.Str(person, "Name"));
        if (Row.Int(person, "IsEmployee") == 1) HttpContext.Session.SetInt32("eid", personId);
        if (Row.Int(person, "IsPassenger") == 1) HttpContext.Session.SetInt32("pid", personId);

        // Only local paths are allowed, so nobody can bounce a user to another site.
        if (!string.IsNullOrEmpty(Next) && Url.IsLocalUrl(Next) && userRole != "admin") return LocalRedirect(Next);
        return RedirectToPage(userRole == "admin" ? "/Admin/Index" : userRole == "staff" ? "/Staff/Index" : "/MyBookings");
    }
}
