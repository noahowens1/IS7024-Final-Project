using CincyEvents.Data;
using CincyEvents.Hubs;
using CincyEvents.Models;
using CincyEvents.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var seedDemoUsers = builder.Configuration.GetValue<bool>("DemoUsers:Seed");
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
string? demoPassword = null;

if (seedDemoUsers)
{
    if (!builder.Environment.IsDevelopment())
        throw new InvalidOperationException("Demo user seeding requires the Development environment.");

    connectionString = builder.Configuration["DemoUsers:ConnectionString"];
    demoPassword = builder.Configuration["DemoUsers:Password"];
    if (string.IsNullOrWhiteSpace(connectionString) || string.IsNullOrWhiteSpace(demoPassword))
        throw new InvalidOperationException("Set DemoUsers__ConnectionString and DemoUsers__Password before seeding.");
}

// Add services to the container.
builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(
    string.IsNullOrWhiteSpace(connectionString)
        ? throw new InvalidOperationException("The DefaultConnection connection string is not configured.")
        : connectionString));
// Database
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// Identity
builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;
})
.AddEntityFrameworkStores<ApplicationDbContext>();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/hubs"))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }

        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };

    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.Request.Path.StartsWithSegments("/hubs"))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }

        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});

builder.Services.AddSignalR();
builder.Services.AddRazorPages();
builder.Services.AddHttpClient<EventDiscoveryService>();
builder.Services.AddHttpClient<CincinnatiWeatherService>(client =>
{
    client.BaseAddress = new Uri("https://api.open-meteo.com/");
    client.Timeout = TimeSpan.FromSeconds(10);
});
builder.Services.AddMemoryCache();

var app = builder.Build();

// Create database if needed
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await DatabaseInitializer.InitializeAsync(db);

    if (seedDemoUsers)
    {
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        await DemoUserSeeder.SeedAsync(userManager, demoPassword!);
        app.Logger.LogInformation("Demo users are ready in the configured development database.");
        return;
    }

    if (db.ChangeTracker.HasChanges())
        db.SaveChanges();

    try
    {
        db.Database.EnsureCreated();
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Database startup error: {ex.Message}");
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapHub<ChatHub>("/hubs/chat");
app.MapRazorPages();

app.Run();
