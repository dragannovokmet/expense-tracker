using System.Net;
using System.Net.Http.Json;

namespace ExpenseTracker.IntegrationTests.Auth;

/// <summary>
/// Lockout after failed sign-ins (US-AUTH-02/AC5–AC8). These tests run in-process because they move
/// the app's clock: a running API cannot have its clock changed from outside.
/// </summary>
/// <remarks>
/// The tests of one class run one after another and share the factory's clock. Each test uses its own
/// user, and only moves the clock forward, so the tests do not affect each other.
/// </remarks>
public sealed class LockoutTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    // Copied from the acceptance criteria (US-AUTH-02/AC3, AC5), not taken from the production code.
    private const string InvalidCredentialsMessage = "Invalid email or password.";
    private const string LockedOutMessage = "Too many failed attempts. Try again in 5 minutes.";

    private const string Password = "Lozinka123";
    private const string WrongPassword = "Lozinka124";

    // Copied from the acceptance criteria (US-AUTH-02/AC5): the 5th failure locks the account.
    private const int MaxFailuresBeforeLockout = 4;

    // TC-AUTH-018, boundary value analysis: 4 failures do not lock, the 5th does.
    [Fact]
    public async Task Four_failed_attempts_do_not_lock_the_account()
    {
        var user = await factory.CreateUserAsync(Password);
        using var client = factory.CreateClient();

        await FailAsync(client, user.Email!, times: MaxFailuresBeforeLockout);

        using var response = await ApiFactory.SignInAsync(client, user.Email!, Password);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // TC-AUTH-018, boundary value analysis: the 5th failure locks the account.
    [Fact]
    public async Task Fifth_failed_attempt_locks_the_account()
    {
        var user = await factory.CreateUserAsync(Password);
        using var client = factory.CreateClient();

        await FailAsync(client, user.Email!, times: MaxFailuresBeforeLockout);
        using var fifth = await ApiFactory.SignInAsync(client, user.Email!, WrongPassword);

        Assert.Equal(HttpStatusCode.TooManyRequests, fifth.StatusCode);
        Assert.Equal(LockedOutMessage, await DetailAsync(fifth));
        Assert.Equal(TimeSpan.FromMinutes(5), fifth.Headers.RetryAfter?.Delta);
    }

    // TC-AUTH-019, boundary value analysis and state transition: locked at 4:59, unlocked at 5:00.
    [Fact]
    public async Task Account_stays_locked_until_five_minutes_have_passed()
    {
        var user = await factory.CreateUserAsync(Password);
        using var client = factory.CreateClient();
        await LockAsync(client, user.Email!);
        var lockedAt = factory.Clock.GetUtcNow();

        factory.Clock.SetUtcNow(lockedAt.AddMinutes(5).AddSeconds(-1));
        using var at459 = await ApiFactory.SignInAsync(client, user.Email!, Password);
        Assert.Equal(HttpStatusCode.TooManyRequests, at459.StatusCode);
        Assert.Equal(LockedOutMessage, await DetailAsync(at459));

        factory.Clock.SetUtcNow(lockedAt.AddMinutes(5));
        using var at500 = await ApiFactory.SignInAsync(client, user.Email!, Password);
        Assert.Equal(HttpStatusCode.OK, at500.StatusCode);
    }

    // TC-AUTH-020, state transition: after the lockout ends, the counter starts from 0 again.
    [Fact]
    public async Task Counter_starts_again_after_the_lockout_ends()
    {
        var user = await factory.CreateUserAsync(Password);
        using var client = factory.CreateClient();
        await LockAsync(client, user.Email!);
        factory.Clock.Advance(TimeSpan.FromMinutes(5));

        // No successful sign-in in between: it would reset the counter by itself and hide
        // whether the lockout did. The counter is reset when the lockout is activated (US-AUTH-02/AC5, AC7), not when
        // it ends, so here it must already be 0. If it were not, the first failure below would
        // lock the account again (429) and FailAsync would catch it.
        await FailAsync(client, user.Email!, times: MaxFailuresBeforeLockout);

        using var response = await ApiFactory.SignInAsync(client, user.Email!, Password);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // TC-AUTH-021, state transition: a successful sign-in resets the counter; a full new series is needed to lock.
    [Fact]
    public async Task Successful_sign_in_resets_the_counter()
    {
        var user = await factory.CreateUserAsync(Password);
        using var client = factory.CreateClient();
        await FailAsync(client, user.Email!, times: 3);
        await SignInSuccessfullyAsync(client, user.Email!);

        // Without the reset, the 2nd of these failures would already be the 5th in total.
        await FailAsync(client, user.Email!, times: MaxFailuresBeforeLockout);
        using var fifth = await ApiFactory.SignInAsync(client, user.Email!, WrongPassword);

        Assert.Equal(HttpStatusCode.TooManyRequests, fifth.StatusCode);
    }

    /// <summary>Signs in with the correct password; the sign-in must succeed (a precondition of the test).</summary>
    private static async Task SignInSuccessfullyAsync(HttpClient client, string email)
    {
        using var response = await ApiFactory.SignInAsync(client, email, Password);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    /// <summary>Locks the account: 4 normal failures, and the 5th one locks it.</summary>
    private static async Task LockAsync(HttpClient client, string email)
    {
        await FailAsync(client, email, times: MaxFailuresBeforeLockout);
        using var fifth = await ApiFactory.SignInAsync(client, email, WrongPassword);
        Assert.Equal(HttpStatusCode.TooManyRequests, fifth.StatusCode);
    }

    /// <summary>
    /// Fails to sign in the given number of times; each failure must be a normal 401. At most
    /// <see cref="MaxFailuresBeforeLockout"/> times: the 5th failure locks the account and answers 429.
    /// </summary>
    private static async Task FailAsync(HttpClient client, string email, int times)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(times, MaxFailuresBeforeLockout);

        for (var i = 1; i <= times; i++)
        {
            using var response = await ApiFactory.SignInAsync(client, email, WrongPassword);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.Equal(InvalidCredentialsMessage, await DetailAsync(response));
        }
    }

    private static async Task<string?> DetailAsync(HttpResponseMessage response)
    {
        var problem = await response.Content.ReadFromJsonAsync<ProblemBody>(TestContext.Current.CancellationToken);
        return problem?.Detail;
    }

    private sealed record ProblemBody(string? Detail);
}
