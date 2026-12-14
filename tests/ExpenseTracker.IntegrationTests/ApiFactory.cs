using System.Net.Http.Json;

using ExpenseTracker.Infrastructure.Identity;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace ExpenseTracker.IntegrationTests;

/// <summary>
/// Hosts the API in-process against the integration test database (<see cref="TestDatabase"/>).
/// The database is prepared once per run by <see cref="TestDatabase"/>, so the API does not migrate it again.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    /// <summary>
    /// The app's clock. It starts at the real current time and moves only when a test moves it,
    /// for example to check lockout at 4:59 and 5:00 (TC-AUTH-019).
    /// </summary>
    public FakeTimeProvider Clock { get; } = new(DateTimeOffset.UtcNow);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Default", TestDatabase.ConnectionString);
        builder.UseSetting("Database:ApplyMigrationsOnStartup", "false");

        // appsettings.Test.json (loaded when a test runs the app in the Test environment) points to the
        // e2e database. In-memory settings are added last and win, so integration tests never touch it.
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = TestDatabase.ConnectionString,
                ["Database:ApplyMigrationsOnStartup"] = "false",
            }));

        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<TimeProvider>(Clock);

            // No background cleanup in the tests: it deletes by the clock, in a database that all tests share,
            // so it could remove a session that another test is using. It has its own tests.
            services.Remove(services.Single(s => s.ImplementationType == typeof(ExpiredSessionCleanupService)));
        });
    }

    /// <summary>The same app on a test's own database.</summary>
    public WebApplicationFactory<Program> WithDatabase(MigrationDatabase database) =>
        // Set after the settings above, so this connection string wins. It must be a setting:
        // the app reads it while it registers its services.
        WithWebHostBuilder(builder => builder.UseSetting("ConnectionStrings:Default", database.ConnectionString));

    /// <summary>A unique email for one test, so tests never share data and can run in parallel.</summary>
    public static string UniqueEmail() => $"ana+{Guid.NewGuid():N}@example.com";

    /// <summary>
    /// Creates a user with a unique email directly through Identity and returns it.
    /// </summary>
    public async Task<AppUser> CreateUserAsync(string password = "Lozinka123")
    {
        await using var scope = Services.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

        var email = UniqueEmail();
        var user = new AppUser { UserName = email, Email = email };

        var result = await userManager.CreateAsync(user, password);
        Assert.True(result.Succeeded, string.Join(" ", result.Errors.Select(e => e.Description)));

        return user;
    }

    /// <summary>Sends a sign-in request. Each client keeps its own cookie, like one browser.</summary>
    public static Task<HttpResponseMessage> SignInAsync(HttpClient client, string email, string password) =>
        client.PostAsJsonAsync("/api/auth/login", new { email, password }, TestContext.Current.CancellationToken);
}
