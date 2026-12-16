using System.Text.RegularExpressions;

namespace Aerion.Pages;

public class RegisterModel : AppPage
{
    public RegisterModel(Db db) : base(db) { }

    [BindProperty(SupportsGet = true)] public string? Next { get; set; }
    [BindProperty] public string Name { get; set; } = "";
    [BindProperty] public string Username { get; set; } = "";
    [BindProperty] public string Passport { get; set; } = "";
    [BindProperty] public string? Contact { get; set; }
    [BindProperty] public string Password { get; set; } = "";
    [BindProperty] public string Confirm { get; set; } = "";

    public void OnGet() { }

    public IActionResult OnPost()
    {
        string name = (Name ?? "").Trim();
        string username = Username ?? "";
        string passport = (Passport ?? "").ToUpper();
        string? error = null;
        if (string.IsNullOrWhiteSpace(name) || name.Length > 100) error = "Enter your full name.";
        else if (!Regex.IsMatch(username, "^[A-Za-z0-9_.-]{3,50}$")) error = "Username: 3-50 letters, digits, dot, dash or underscore.";
        else if (Password.Length < 8) error = "Password must be at least 8 characters.";
        else if (Password != Confirm) error = "Passwords do not match.";
        else if (!Regex.IsMatch(passport, "^[A-Z0-9]{5,20}$")) error = "Enter a valid passport number.";
        else
        {
            Dictionary<string, object?> psUser = new Dictionary<string, object?>();
            psUser.Add("@u", username);
            if (Db.Int("SELECT COUNT(*) FROM UserAccount WHERE Username = @u", psUser) > 0) error = "Username already exists.";
        }
        if (error == null)
        {
            Dictionary<string, object?> psPassport = new Dictionary<string, object?>();
            psPassport.Add("@p", passport);
            if (Db.Int("SELECT COUNT(*) FROM Person WHERE Passport = @p", psPassport) > 0) error = "That passport number is already registered.";
        }

        if (error != null)
        {
            Err(error);
            return Page();
        }

        int pid = Seeder.AddPassenger(Db, username, Password, name, passport,
            string.IsNullOrWhiteSpace(Contact) ? null : Contact.Trim());

        Dictionary<string, object?> ps = new Dictionary<string, object?>();
        ps.Add("@p", pid);
        int uid = Db.Int("SELECT UserID FROM Person WHERE PersonID = @p", ps);
        HttpContext.Session.Clear();
        HttpContext.Session.SetInt32("uid", uid);
        HttpContext.Session.SetString("role", "passenger");
        HttpContext.Session.SetInt32("pid", pid);
        HttpContext.Session.SetString("name", name);
        Ok("Account created. Welcome aboard.");
        if (!string.IsNullOrEmpty(Next) && Url.IsLocalUrl(Next)) return LocalRedirect(Next);
        return RedirectToPage("/MyBookings");
    }
}
