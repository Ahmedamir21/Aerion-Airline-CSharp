using System.Text.RegularExpressions;

namespace Aerion.Pages;

// Staff and admins add their passport once, then fly like any passenger with the same login.
public class PassengerProfileModel : AppPage
{
    // Create the page model with the database helper.
    public PassengerProfileModel(Db db) : base(db) { }

    protected override string[] AllowedRoles => new[] { "staff", "admin" };

    [BindProperty] public string Passport { get; set; } = "";
    [BindProperty] public string? Contact { get; set; }

    public int Discount => BookingService.StaffDiscountPercent;
    public string DisplayName => HttpContext.Session.GetString("name") ?? "";

    // Redirect existing passengers to bookings or show the profile form.
    public IActionResult OnGet()
    {
        // Send staff who already have a passenger profile to their bookings.
        return PassengerId != null ? RedirectToPage("/MyBookings") : Page();
    }

    // Validate the passport details and create the staff member's passenger profile.
    public IActionResult OnPost()
    {
        // Skip the form when a passenger profile already exists.
        if (PassengerId != null) return RedirectToPage("/MyBookings");

        // Normalize the passport number and check its format.
        string passport = (Passport ?? "").Trim().ToUpper();
        // Reject passport numbers that do not match the allowed format.
        if (!Regex.IsMatch(passport, "^[A-Z0-9]{5,20}$"))
        {
            Err("Enter a valid passport number.");
            return Page();
        }
        // Reject passport numbers that are already registered.
        if (Db.Int("SELECT COUNT(*) FROM Person WHERE Passport = @p", new Dictionary<string, object?> { { "@p", passport } }) > 0)
        {
            Err("That passport number is already registered.");
            return Page();
        }

        // The staff member is already a Person (same PersonID as in Employee), so only the passenger rows are added.
        int personId = EmployeeId!.Value;
        Seeder.AddPassengerProfile(Db, personId, passport, string.IsNullOrWhiteSpace(Contact) ? null : Contact.Trim());

        // Mark the session as a passenger and confirm the staff discount.
        HttpContext.Session.SetInt32("pid", personId);
        Ok($"Passenger profile created. You get {Discount}% off every booking.");
        // Send the new passenger to flight search.
        return RedirectToPage("/Search");
    }
}
