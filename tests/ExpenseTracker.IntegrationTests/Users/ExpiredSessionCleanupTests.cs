using Dapper;

using ExpenseTracker.Infrastructure.Identity;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace ExpenseTracker.IntegrationTests.Users;

public sealed class ExpiredSessionCleanupTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    // Far in the past on purpose. The cleanup deletes every session that expired before "now", and the tests
    // share one database: with a clock in 2020 it can only delete the sessions this test created.
    private static readonly DateTimeOffset Now = new(2020, 1, 1, 10, 0, 0, TimeSpan.Zero);

    // Boundary value analysis on the expiry time, plus a session without one.
    [Fact]
    public async Task Cleanup_deletes_expired_sessions_and_keeps_the_others()
    {
        var user = await factory.CreateUserAsync();
        await using var db = await TestDatabase.OpenConnectionAsync();

        async Task<string> InsertAsync(DateTimeOffset? expiresAt)
        {
            var id = Guid.NewGuid().ToString("N");
            await db.ExecuteAsync(
                "INSERT INTO UserSessions (Id, UserId, Ticket, CreatedAt, ExpiresAt) VALUES (@id, @userId, 0x00, @createdAt, @expiresAt)",
                new { id, userId = user.Id, createdAt = Now.AddDays(-7), expiresAt });
            return id;
        }

        await InsertAsync(Now.AddSeconds(-1));
        await InsertAsync(Now);
        var stillValid = await InsertAsync(Now.AddSeconds(1));
        var withoutExpiry = await InsertAsync(null);

        var cleanup = new ExpiredSessionCleanup(
            factory.Services.GetRequiredService<IServiceScopeFactory>(), new FakeTimeProvider(Now));
        await cleanup.DeleteExpiredAsync(TestContext.Current.CancellationToken);

        var left = await db.QueryAsync<string>("SELECT Id FROM UserSessions WHERE UserId = @Id", new { user.Id });
        Assert.Equal(new[] { stillValid, withoutExpiry }.Order(), left.Order());
    }
}
