using CincyEvents.Data;
using CincyEvents.Hubs;
using CincyEvents.Models;
using CincyEvents.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpClient<MushroomService>();
var seedDemoUsers = builder.Configuration.GetValue<bool>("DemoUsers:Seed");
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
string? demoPassword = null;

if (seedDemoUsers)
{
    if (!builder.Environment.IsDevelopment())
    {
        throw new InvalidOperationException("Demo user seeding requires the Development environment.");
    }

    connectionString = builder.Configuration["DemoUsers:ConnectionString"];
    demoPassword = builder.Configuration["DemoUsers:Password"];
    if (string.IsNullOrWhiteSpace(connectionString) || string.IsNullOrWhiteSpace(demoPassword))
    {
        throw new InvalidOperationException(
            "Set DemoUsers__ConnectionString and DemoUsers__Password before seeding.");
    }
}

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("The DefaultConnection connection string is not configured.");
}

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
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
builder.Services.AddTransient<IEventDiscoveryService>(
    services => services.GetRequiredService<EventDiscoveryService>());
builder.Services.AddTransient<IWeatherForecastService>(
    services => services.GetRequiredService<CincinnatiWeatherService>());
builder.Services.AddMemoryCache();
builder.Services.AddScoped<SavedEventsService>();
builder.Services.AddSingleton(TimeProvider.System);
var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await DatabaseInitializer.InitializeAsync(dbContext);
    await DevelopmentEventSeeder.SeedAsync(dbContext, app.Environment);

    if (seedDemoUsers)
    {
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        await DemoUserSeeder.SeedAsync(userManager, demoPassword!);
        app.Logger.LogInformation(
            "Demo users are ready in the configured development database.");
        return;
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

// Public JSON event feed
app.MapGet("/api/events", async (EventDiscoveryService service) =>
{
var events = await service.GetEventsAsync();
return Results.Ok(events);
}).AllowAnonymous();

app.Run();

public partial class Program { }
