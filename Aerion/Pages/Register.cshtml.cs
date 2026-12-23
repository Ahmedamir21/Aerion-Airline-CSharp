using System.Text.RegularExpressions;

namespace Aerion.Pages;

public class RegisterModel : AppPage
{
    // Create the page model with the database helper.
    public RegisterModel(Db db) : base(db) { }

    [BindProperty(SupportsGet = true)] public string? Next { get; set; }
    [BindProperty] public string Name { get; set; } = "";
    [BindProperty] public string Username { get; set; } = "";
    [BindProperty] public string Passport { get; set; } = "";
    [BindProperty] public string? Contact { get; set; }
    [BindProperty] public string Password { get; set; } = "";
    [BindProperty] public string Confirm { get; set; } = "";

    // Render the registration page.
    public void OnGet() { }

    // Validate the form, create the passenger account and sign the user in.
    public IActionResult OnPost()
    {
        // Normalize the submitted values before validation.
        string name = (Name ?? "").Trim();
        string username = Username ?? "";
        string passport = (Passport ?? "").ToUpper();
        string? error = null;
        // Require a non-empty name of at most 100 characters.
        if (string.IsNullOrWhiteSpace(name) || name.Length > 100) error = "Enter your full name.";
        // Require a username of 3-50 letters, digits, dot, dash or underscore.
        else if (!Regex.IsMatch(username, "^[A-Za-z0-9_.-]{3,50}$")) error = "Username: 3-50 letters, digits, dot, dash or underscore.";
        // Require a password of at least 8 characters.
        else if (Password.Length < 8) error = "Password must be at least 8 characters.";
        // Require both password fields to match.
        else if (Password != Confirm) error = "Passwords do not match.";
        // Require a valid passport number format.
        else if (!Regex.IsMatch(passport, "^[A-Z0-9]{5,20}$")) error = "Enter a valid passport number.";
        // Check username uniqueness only when the basic checks passed.
        else
        {
            // Reject a username that is already taken.
            Dictionary<string, object?> psUser = new Dictionary<string, object?>();
            psUser.Add("@u", username);
            if (Db.Int("SELECT COUNT(*) FROM UserAccount WHERE Username = @u", psUser) > 0) error = "Username already exists.";
        }
        // Check passport uniqueness when no error has been found yet.
        if (error == null)
        {
            // Reject a passport number that is already registered.
            Dictionary<string, object?> psPassport = new Dictionary<string, object?>();
            psPassport.Add("@p", passport);
            if (Db.Int("SELECT COUNT(*) FROM Person WHERE Passport = @p", psPassport) > 0) error = "That passport number is already registered.";
        }

        // Show the first validation error and redisplay the form.
        if (error != null)
        {
            Err(error);
            return Page();
        }

        // Create the passenger account and profile.
        int pid = Seeder.AddPassenger(Db, username, Password, name, passport,
            string.IsNullOrWhiteSpace(Contact) ? null : Contact.Trim());

        // Look up the new user ID and start a signed-in session.
        Dictionary<string, object?> ps = new Dictionary<string, object?>();
        ps.Add("@p", pid);
        int uid = Db.Int("SELECT UserID FROM Person WHERE PersonID = @p", ps);
        HttpContext.Session.Clear();
        HttpContext.Session.SetInt32("uid", uid);
        HttpContext.Session.SetString("role", "passenger");
        HttpContext.Session.SetInt32("pid", pid);
        HttpContext.Session.SetString("name", name);
        Ok("Account created. Welcome aboard.");
        // Return to a local next page when one is provided.
        if (!string.IsNullOrEmpty(Next) && Url.IsLocalUrl(Next)) return LocalRedirect(Next);
        // Otherwise send the new passenger to their bookings.
        return RedirectToPage("/MyBookings");
    }
}
