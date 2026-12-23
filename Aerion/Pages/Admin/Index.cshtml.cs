namespace Aerion.Pages.Admin;

// Admin dashboard page model.
public class IndexModel : AppPage
{
    // Inject the database helper through the base page model.
    public IndexModel(Db db) : base(db) { }
    // Restrict the admin dashboard to administrators.
    protected override string[] AllowedRoles => new[] { "admin" };
    // Render the admin dashboard.
    public void OnGet() { }
}
