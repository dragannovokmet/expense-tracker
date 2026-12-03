using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ExpenseTracker.Infrastructure.Identity;

/// <summary>
/// Identity's user manager with one change: lockout reads the current time from <see cref="TimeProvider"/>.
/// Identity itself uses <c>DateTimeOffset.UtcNow</c>, so lockout could not be tested with a fixed clock
/// (TC-AUTH-019: still locked at 4:59, unlocked at 5:00). Counting failed attempts, resetting the counter
/// and hashing passwords stay Identity's own code.
/// </summary>
public sealed class AppUserManager(
    IUserStore<AppUser> store,
    IOptions<IdentityOptions> optionsAccessor,
    IPasswordHasher<AppUser> passwordHasher,
    IEnumerable<IUserValidator<AppUser>> userValidators,
    IEnumerable<IPasswordValidator<AppUser>> passwordValidators,
    ILookupNormalizer keyNormalizer,
    IdentityErrorDescriber errors,
    IServiceProvider services,
    ILogger<UserManager<AppUser>> logger,
    TimeProvider timeProvider)
    : UserManager<AppUser>(store, optionsAccessor, passwordHasher, userValidators, passwordValidators, keyNormalizer, errors, services, logger)
{
    /// <summary>A user is locked out while the lockout end lies in the future.</summary>
    public override async Task<bool> IsLockedOutAsync(AppUser user)
    {
        ArgumentNullException.ThrowIfNull(user);

        if (!await GetLockoutEnabledAsync(user))
        {
            return false;
        }

        var lockoutEnd = await GetLockoutEndDateAsync(user);
        return lockoutEnd > timeProvider.GetUtcNow();
    }

    /// <summary>
    /// Counts a failed sign-in. At the 5th failure (US-AUTH-02/AC5) the user is locked for 5 minutes
    /// and the counter starts again from 0 (AC7), as in Identity's own implementation.
    /// </summary>
    public override async Task<IdentityResult> AccessFailedAsync(AppUser user)
    {
        ArgumentNullException.ThrowIfNull(user);

        var lockoutStore = (IUserLockoutStore<AppUser>)Store;
        var failedCount = await lockoutStore.IncrementAccessFailedCountAsync(user, CancellationToken);

        if (failedCount >= Options.Lockout.MaxFailedAccessAttempts)
        {
            var lockoutEnd = timeProvider.GetUtcNow().Add(Options.Lockout.DefaultLockoutTimeSpan);
            await lockoutStore.SetLockoutEndDateAsync(user, lockoutEnd, CancellationToken);
            await lockoutStore.ResetAccessFailedCountAsync(user, CancellationToken);
        }

        return await UpdateUserAsync(user);
    }
}
