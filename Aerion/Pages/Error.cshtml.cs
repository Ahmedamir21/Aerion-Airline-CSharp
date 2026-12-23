namespace Aerion.Pages;

// Page model for the generic error page.
public class ErrorModel : AppPage
{
    // Passes the database helper to the base page model.
    public ErrorModel(Db db) : base(db) { }
    // Shows the error page.
    public void OnGet() { }
}
