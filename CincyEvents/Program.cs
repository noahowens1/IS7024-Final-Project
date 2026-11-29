using CincyEvents.Data;
using CincyEvents.Hubs;
using CincyEvents.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using CincyEvents.Models;
using Microsoft.Extensions.Caching.Memory;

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
builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
    options.SignIn.RequireConfirmedAccount = false)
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

using (var scope = app.Services.CreateScope())
{

    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    if (!db.Database.CanConnect())
    {
        throw new InvalidOperationException(
            "The CincyEvents database could not be reached. The application will not create a new empty database automatically.");
    }

    if (db.Database.IsSqlServer())
    {
        db.Database.ExecuteSqlRaw("""
            IF COL_LENGTH('dbo.AspNetUsers', 'FirstName') IS NULL
                ALTER TABLE [dbo].[AspNetUsers] ADD [FirstName] nvarchar(100) NULL;
            IF COL_LENGTH('dbo.AspNetUsers', 'LastName') IS NULL
                ALTER TABLE [dbo].[AspNetUsers] ADD [LastName] nvarchar(100) NULL;
            """);

        db.Database.ExecuteSqlRaw("""
            IF COL_LENGTH('dbo.Events', 'ExternalId') IS NULL
                ALTER TABLE [dbo].[Events] ADD [ExternalId] nvarchar(450) NULL;
            """);

        db.Database.ExecuteSqlRaw("""
            IF COL_LENGTH('dbo.Events', 'Source') IS NULL
                ALTER TABLE [dbo].[Events] ADD [Source] nvarchar(450) NULL;
            """);

        db.Database.ExecuteSqlRaw("""
            IF NOT EXISTS (
                SELECT 1
                FROM sys.indexes
                WHERE name = N'IX_Events_Source_ExternalId'
                    AND object_id = OBJECT_ID(N'[dbo].[Events]'))
                CREATE UNIQUE INDEX [IX_Events_Source_ExternalId]
                    ON [dbo].[Events] ([Source], [ExternalId])
                    WHERE [Source] IS NOT NULL AND [ExternalId] IS NOT NULL;
            """);
    }

    if (seedDemoUsers)
    {
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        await DemoUserSeeder.SeedAsync(userManager, demoPassword!);
        app.Logger.LogInformation("Demo users are ready in the configured development database.");
        return;
    }

    if (db.ChangeTracker.HasChanges())
        db.SaveChanges();
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapHub<ChatHub>("/hubs/chat");
app.MapRazorPages();

app.Run(); // Binding to http://localhost:5144
