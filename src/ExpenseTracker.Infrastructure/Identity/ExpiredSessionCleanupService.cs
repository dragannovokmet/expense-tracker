using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ExpenseTracker.Infrastructure.Identity;

/// <summary>Runs <see cref="IExpiredSessionCleanup"/> when the app starts and then once a day.</summary>
public sealed partial class ExpiredSessionCleanupService(
    IExpiredSessionCleanup cleanup,
    TimeProvider timeProvider,
    ILogger<ExpiredSessionCleanupService> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromDays(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Created before the first run, so the day is counted from the start of the app.
        using var timer = new PeriodicTimer(Interval, timeProvider);

        do
        {
            try
            {
                var deleted = await cleanup.DeleteExpiredAsync(stoppingToken);
                LogDeleted(deleted);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                // An exception that leaves a background service stops the whole app. A failed cleanup
                // (for example the database is briefly unavailable) only has to wait for the next day.
                LogFailed(ex);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Deleted {Count} expired sessions.")]
    private partial void LogDeleted(int count);

    [LoggerMessage(Level = LogLevel.Error, Message = "Deleting expired sessions failed. It is tried again in a day.")]
    private partial void LogFailed(Exception exception);
}
