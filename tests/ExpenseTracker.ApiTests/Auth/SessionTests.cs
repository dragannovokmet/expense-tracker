namespace ExpenseTracker.ApiTests.Auth;

[TestFixture]
[Parallelizable(ParallelScope.Children)]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class SessionTests : ApiTestBase
{
    // TC-AUTH-026, state transition: a copy of the session cookie saved before sign-out
    // works before it (control) and is rejected after it.
    [Test]
    public async Task Old_session_is_rejected_after_sign_out()
    {
        await RegisterUserAsync(Api, UniqueEmail());
        var savedSession = await Api.StorageStateAsync();

        var before = await Api.GetAsync("/api/auth/me");
        Assert.That(before.Status, Is.EqualTo(200), "Control: the session works before sign-out.");

        var signOut = await Api.PostAsync("/api/auth/logout");
        Assert.That(signOut.Status, Is.EqualTo(204));

        var copyOfOldCookie = await NewContextAsync(storageState: savedSession);
        var after = await copyOfOldCookie.GetAsync("/api/auth/me");
        Assert.That(after.Status, Is.EqualTo(401));
    }

    // TC-AUTH-029, equivalence partitioning: the public endpoints work without a session.
    [Test]
    public async Task Public_endpoints_work_without_a_session()
    {
        var health = await Api.GetAsync("/health");
        var register = await RegisterAsync(await NewContextAsync(), UniqueEmail());
        var signIn = await SignInAsync(await NewContextAsync(), UniqueEmail());

        Assert.Multiple(() =>
        {
            Assert.That(health.Status, Is.EqualTo(200));
            Assert.That(register.Status, Is.Not.EqualTo(401));
            Assert.That(signIn.Status, Is.EqualTo(401), "An unknown user is rejected by the sign-in rule, which is reached without a session.");
        });
        Assert.That(await DetailAsync(signIn), Is.EqualTo("Invalid email or password."));
    }
}
