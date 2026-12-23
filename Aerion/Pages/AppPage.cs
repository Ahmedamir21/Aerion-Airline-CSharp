namespace Aerion.Pages;

// Base class for every page: session helpers, role check and one-line messages.
public abstract class AppPage : PageModel
{
    protected readonly Db Db;

    // Stores the database helper for the page.
    protected AppPage(Db db)
    {
        Db = db;
    }

    public int? PassengerId => HttpContext.Session.GetInt32("pid");
    public int? EmployeeId => HttpContext.Session.GetInt32("eid");
    public int? UserId => HttpContext.Session.GetInt32("uid");
    public string? Role => HttpContext.Session.GetString("role");

    // Empty = public page. Otherwise only these roles may open it.
    protected virtual string[] AllowedRoles => Array.Empty<string>();

    // Everyone who can sign in. Staff and admins may also use the passenger pages.
    protected static readonly string[] SignedInRoles = { "passenger", "staff", "admin" };

    // Passenger pages need a passenger profile. Passengers always have one, employees add it once.
    protected virtual bool RequiresPassengerProfile => false;

    // Checks whether the signed-in role is listed for this page.
    private bool HasAllowedRole(string role)
    {
        // Compare the current role against every allowed role.
        for (int i = 0; i < AllowedRoles.Length; i++)
        {
            if (AllowedRoles[i] == role) return true;
        }
        return false;
    }

    // Runs before every handler: guards the page by role and passenger profile.
    public override void OnPageHandlerExecuting(PageHandlerExecutingContext context)
    {
        // Redirect visitors who are not allowed to open this page.
        if (AllowedRoles.Length > 0 && (Role == null || !HasAllowedRole(Role)))
        {
            // Send guests to the login page with a safe return path.
            if (Role == null)
            {
                string next = Request.Path + Request.QueryString;
                RouteValueDictionary route = new RouteValueDictionary();
                route.Add("next", next);
                context.Result = RedirectToPage("/Login", route);
            }
            // Send signed-in users with the wrong role back to their home page.
            else
            {
                TempData["err"] = "You do not have access to that page.";
                context.Result = RedirectToPage("/Index");
            }
            return;
        }
        // Send signed-in users without a passenger profile to the profile page.
        if (RequiresPassengerProfile && PassengerId == null)
        {
            context.Result = RedirectToPage("/PassengerProfile");
            return;
        }
        base.OnPageHandlerExecuting(context);
    }

    // Shows a success message on the next page.
    protected void Ok(string message) => TempData["ok"] = message;
    // Shows an error message on the next page.
    protected void Err(string message) => TempData["err"] = message;

    // Formats money with two decimals for display.
    public static string Money(decimal v) => v.ToString("N2");

    // CSS class for a flight status badge, e.g. "on time" -> "status-on_time".
    public static string StatusClass(string status) => "status-" + status.Replace(' ', '_');
}
