// Entry point: builds the app, registers services, adds security headers and maps Razor Pages.
var builder = WebApplication.CreateBuilder(args);

// Register Razor Pages, database helpers and the shared booking service.
builder.Services.AddRazorPages();
builder.Services.AddSingleton<Db>();
builder.Services.AddScoped<BookingService>();
// Register the in-memory cache and session store used for login state.
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(o =>
{
    // Set session lifetime and protect the session cookie.
    o.IdleTimeout = TimeSpan.FromMinutes(30);
    o.Cookie.HttpOnly = true;
    o.Cookie.IsEssential = true;
    o.Cookie.SameSite = SameSiteMode.Lax;
    o.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
});

var app = builder.Build();

// In production, show the error page, enforce HTTPS and enable HSTS.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
    app.UseHttpsRedirection();
}

// Add browser security headers to every response before the page handler runs.
app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "DENY";
    context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    await next();
});

// Create the first admin and fare classes on startup when the database is empty.
using (var scope = app.Services.CreateScope())
{
    Seeder.Run(scope.ServiceProvider.GetRequiredService<Db>(), app.Configuration, app.Environment.IsDevelopment());
}

// Serve static files, route requests, enable session and map the Razor Pages.
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.MapRazorPages();

// Start the web server.
app.Run();
