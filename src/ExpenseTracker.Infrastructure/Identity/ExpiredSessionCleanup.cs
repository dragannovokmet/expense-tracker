using ExpenseTracker.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ExpenseTracker.Infrastructure.Identity;

/// <summary>Removes sessions that can no longer be used.</summary>
public interface IExpiredSessionCleanup
{
    /// <summary>Deletes the expired sessions and returns how many were deleted.</summary>
    Task<int> DeleteExpiredAsync(CancellationToken cancellationToken);
}

/// <summary>
/// An expired session is only refused when it is read (<see cref="DbTicketStore.RetrieveAsync"/>), and only
/// sign-out deletes a row. Without this cleanup the sessions of everyone who never signs out would pile up.
/// </summary>
public sealed class ExpiredSessionCleanup(IServiceScopeFactory scopeFactory, TimeProvider timeProvider) : IExpiredSessionCleanup
{
    public async Task<int> DeleteExpiredAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var now = timeProvider.GetUtcNow();

        // The same boundary as in DbTicketStore: a session that expires exactly now is already expired.
        // A session without an expiry time is kept.
        return await db.UserSessions.Where(s => s.ExpiresAt <= now).ExecuteDeleteAsync(cancellationToken);
    }
}
