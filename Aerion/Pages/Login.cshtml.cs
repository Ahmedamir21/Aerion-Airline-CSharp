namespace Aerion.Pages;

public class LoginModel : AppPage
{
    private static readonly Dictionary<string, List<DateTime>> Failures = new();

    // Create the page model with the database helper.
    public LoginModel(Db db) : base(db) { }

    [BindProperty(SupportsGet = true)] public string? Next { get; set; }
    [BindProperty] public string Username { get; set; } = "";
    [BindProperty] public string Password { get; set; } = "";

    // Render the login page.
    public void OnGet() { }

    // Authenticate the user and redirect to their role's start page.
    public IActionResult OnPost()
    {
        // Build the rate-limit key from the client IP and username.
        string key = (Request.HttpContext.Connection.RemoteIpAddress?.ToString() ?? "") + "|" + Username.ToLower();
        // Check and update recent failed attempts under a lock.
        lock (Failures)
        {
            List<DateTime> recent;
            // Load the recorded failures when this key already exists.
            if (Failures.ContainsKey(key)) recent = Failures[key];
            // Otherwise start with an empty list.
            else recent = new List<DateTime>();

            List<DateTime> fresh = new List<DateTime>();
            // Keep only failures from the last five minutes.
            foreach (DateTime time in recent)
            {
                // Copy entries that are still inside the five-minute window.
                if (time > DateTime.Now.AddMinutes(-5)) fresh.Add(time);
            }
            Failures[key] = fresh;
            // Reset the whole map if it grows too large.
            if (Failures.Count > 5000) Failures.Clear();
            // Block the attempt once five recent failures are reached.
            if (fresh.Count >= 5)
            {
                Err("Too many failed attempts. Try again in a few minutes.");
                return Page();
            }
        }

        // Look up the account by username.
        Dictionary<string, object?> ps = new Dictionary<string, object?>();
        ps.Add("@u", Username);
        DataTable users = Db.Select("SELECT UserID, PasswordHash, Role FROM UserAccount WHERE Username = @u", ps);
        // Reject unknown usernames and record the failure.
        if (users.Rows.Count == 0)
        {
            lock (Failures) { Failures[key].Add(DateTime.Now); }
            Err("Invalid username or password.");
            return Page();
        }
        // Read the account's ID, role and password hash.
        DataRow user = users.Rows[0];
        int userId = Row.Int(user, "UserID");
        string userRole = Row.Str(user, "Role");
        // Reject a wrong password and record the failure.
        if (!Security.Verify(Password, Row.Str(user, "PasswordHash")))
        {
            lock (Failures) { Failures[key].Add(DateTime.Now); }
            Err("Invalid username or password.");
            return Page();
        }

        // Start a fresh session for the signed-in account.
        HttpContext.Session.Clear();
        HttpContext.Session.SetInt32("uid", userId);
        HttpContext.Session.SetString("role", userRole);
        // Build the parameter for the account's person lookup.
        // One Person row per account. The same PersonID is the key of Employee and of Passenger,
        // so a staff member who also flies simply has both rows.
        Dictionary<string, object?> psPerson = new Dictionary<string, object?>();
        psPerson.Add("@u", userId);
        // Load the account's person row along with employee and passenger flags.
        DataTable people = Db.Select(
            "SELECT p.PersonID, p.Name, " +
            "CASE WHEN e.PersonID IS NOT NULL THEN 1 ELSE 0 END AS IsEmployee, " +
            "CASE WHEN ps.PersonID IS NOT NULL THEN 1 ELSE 0 END AS IsPassenger " +
            "FROM Person p LEFT JOIN Employee e ON e.PersonID = p.PersonID LEFT JOIN Passenger ps ON ps.PersonID = p.PersonID " +
            "WHERE p.UserID = @u", psPerson);
        // Reject accounts that have no linked person profile.
        if (people.Rows.Count == 0)
        {
            Err("This account has no profile. Ask an administrator.");
            return Page();
        }
        // Store the person's name and any linked employee or passenger IDs.
        DataRow person = people.Rows[0];
        int personId = Row.Int(person, "PersonID");
        HttpContext.Session.SetString("name", Row.Str(person, "Name"));
        // Save the employee ID when the person is also an employee.
        if (Row.Int(person, "IsEmployee") == 1) HttpContext.Session.SetInt32("eid", personId);
        // Save the passenger ID when the person is also a passenger.
        if (Row.Int(person, "IsPassenger") == 1) HttpContext.Session.SetInt32("pid", personId);

        // Only local paths are allowed, so nobody can bounce a user to another site.
        if (!string.IsNullOrEmpty(Next) && Url.IsLocalUrl(Next) && userRole != "admin") return LocalRedirect(Next);
        // Otherwise send the user to their role's default page.
        return RedirectToPage(userRole == "admin" ? "/Admin/Index" : userRole == "staff" ? "/Staff/Index" : "/MyBookings");
    }
}
