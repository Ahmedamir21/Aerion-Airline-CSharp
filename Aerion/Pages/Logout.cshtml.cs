namespace Aerion.Pages;

// Page model for signing out.
public class LogoutModel : AppPage
{
    // Passes the database helper to the base page model.
    public LogoutModel(Db db) : base(db) { }

    // Sending a GET just returns to the home page instead of logging out.
    public IActionResult OnGet() => RedirectToPage("/Index");

    // Clears the session and returns to the home page.
    public IActionResult OnPost()
    {
        // Remove all session values to sign the user out.
        HttpContext.Session.Clear();
        return RedirectToPage("/Index");
    }
}
