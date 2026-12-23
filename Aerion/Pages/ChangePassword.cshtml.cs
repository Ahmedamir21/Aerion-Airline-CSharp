namespace Aerion.Pages;

public class ChangePasswordModel : AppPage
{
    // Create the page model with the database helper.
    public ChangePasswordModel(Db db) : base(db) { }

    protected override string[] AllowedRoles => new[] { "passenger", "staff", "admin" };

    [BindProperty] public string Current { get; set; } = "";
    [BindProperty] public string NewPassword { get; set; } = "";
    [BindProperty] public string Confirm { get; set; } = "";

    // Render the change password page.
    public void OnGet() { }

    // Validate the current password and save the new one.
    public IActionResult OnPost()
    {
        // Look up the stored password hash for the signed-in user.
        Dictionary<string, object?> ps = new Dictionary<string, object?>();
        ps.Add("@u", UserId);
        string? hash = Db.Scalar("SELECT PasswordHash FROM UserAccount WHERE UserID = @u", ps) as string;
        // Reject a missing account or a wrong current password.
        if (hash == null || !Security.Verify(Current, hash)) Err("Current password is wrong.");
        // Require the new password to be at least 8 characters.
        else if (NewPassword.Length < 8) Err("New password must be at least 8 characters.");
        // Require the confirmation to match the new password.
        else if (NewPassword != Confirm) Err("New passwords do not match.");
        // All checks passed, so hash and store the new password.
        else
        {
            Dictionary<string, object?> psUpdate = new Dictionary<string, object?>();
            psUpdate.Add("@h", Security.Hash(NewPassword));
            psUpdate.Add("@u", UserId);
            Db.Execute("UPDATE UserAccount SET PasswordHash = @h WHERE UserID = @u", psUpdate);
            // Report success and redirect back to the page.
            Ok("Password changed.");
            return RedirectToPage();
        }
        // Redisplay the form when a check failed.
        return Page();
    }
}
