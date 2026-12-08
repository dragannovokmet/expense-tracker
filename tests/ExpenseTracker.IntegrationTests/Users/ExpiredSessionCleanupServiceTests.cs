using ExpenseTracker.Infrastructure;
using ExpenseTracker.Infrastructure.Identity;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace ExpenseTracker.IntegrationTests.Users;

/// <summary>When the cleanup runs. No database: the cleanup itself is replaced by one that counts its runs.</summary>
public sealed class ExpiredSessionCleanupServiceTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    private readonly FakeTimeProvider _clock = new();

    [Fact]
    public async Task Cleanup_runs_at_start_and_again_after_a_day()
    {
        var cleanup = new CountingCleanup();
        using var service = CreateService(cleanup);

        await service.StartAsync(TestContext.Current.CancellationToken);
        Assert.True(await cleanup.RanAsync(Timeout), "No run at start.");

        _clock.Advance(TimeSpan.FromDays(1) - TimeSpan.FromSeconds(1));
        Assert.False(await cleanup.RanAsync(TimeSpan.FromMilliseconds(200)), "Ran before a day had passed.");

        _clock.Advance(TimeSpan.FromSeconds(1));
        Assert.True(await cleanup.RanAsync(Timeout), "No run after a day.");

        await service.StopAsync(TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Failed_cleanup_does_not_stop_the_service()
    {
        var cleanup = new CountingCleanup { FailNextRun = true };
        using var service = CreateService(cleanup);

        await service.StartAsync(TestContext.Current.CancellationToken);
        Assert.True(await cleanup.RanAsync(Timeout), "No run at start.");

        _clock.Advance(TimeSpan.FromDays(1));
        Assert.True(await cleanup.RanAsync(Timeout), "No run after the failed one.");

        await service.StopAsync(TestContext.Current.CancellationToken);
    }

    // Only the registration is checked, not a run inside the started app. A missing registration would also break
    // ApiFactory (it removes this service), but here the failure says what is wrong.
    [Fact]
    public void Cleanup_is_registered_as_a_hosted_service()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:Default"] = TestDatabase.ConnectionString })
            .Build();

        var services = new ServiceCollection().AddInfrastructure(configuration);

        Assert.Contains(services, s => s.ServiceType == typeof(IHostedService)
            && s.ImplementationType == typeof(ExpiredSessionCleanupService));
    }

    private ExpiredSessionCleanupService CreateService(IExpiredSessionCleanup cleanup) =>
        new(cleanup, _clock, NullLogger<ExpiredSessionCleanupService>.Instance);

    private sealed class CountingCleanup : IExpiredSessionCleanup
    {
        private readonly SemaphoreSlim _runs = new(0);

        public bool FailNextRun { get; set; }

        public Task<bool> RanAsync(TimeSpan timeout) => _runs.WaitAsync(timeout, TestContext.Current.CancellationToken);

        public Task<int> DeleteExpiredAsync(CancellationToken cancellationToken)
        {
            var fail = FailNextRun;
            FailNextRun = false;
            _runs.Release();

            return fail
                ? Task.FromException<int>(new InvalidOperationException("The database is not available."))
                : Task.FromResult(0);
        }
    }
}
