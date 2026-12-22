using ExpenseTracker.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace ExpenseTracker.Api.TestSupport;

/// <summary>
/// Stops the app in the Test environment when its database is not one made for tests: the name must contain
/// <c>E2E</c>. Test-only endpoints write data, and they must never write into a developer's own database.
/// </summary>
public static class TestDatabaseGuard
{
    public static void EnsureTestDatabase(IServiceProvider services)
    {
        using var scope = services.CreateScope();

        // The database the app really connects to, not a value of the configuration.
        var database = scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.GetDbConnection().Database;

        if (!database.Contains("E2E", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"The Test environment runs only against a database whose name contains 'E2E'. The connection " +
                $"string points to '{database}'.");
        }
    }
}
