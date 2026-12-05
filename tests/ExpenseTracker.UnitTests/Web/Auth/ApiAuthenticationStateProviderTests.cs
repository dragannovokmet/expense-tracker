using System.Net;

using ExpenseTracker.Web.Auth;

using Microsoft.AspNetCore.Components.Authorization;

namespace ExpenseTracker.UnitTests.Web.Auth;

public sealed class ApiAuthenticationStateProviderTests
{
    private static ApiAuthenticationStateProvider Create(HttpMessageHandler server, SessionEvents? events = null) =>
        new(new AuthApi(FakeHandler.Client(server)), events ?? new SessionEvents());

    private static HttpMessageHandler SignedInServer() =>
        FakeHandler.Always(() => FakeHandler.Json(HttpStatusCode.OK, """{"email":"ana@example.com"}"""));

    private static HttpMessageHandler NoSessionServer() =>
        FakeHandler.Always(() => FakeHandler.Empty(HttpStatusCode.Unauthorized));

    private static async Task<bool> IsSignedInAsync(AuthenticationStateProvider provider) =>
        (await provider.GetAuthenticationStateAsync()).User.Identity?.IsAuthenticated == true;

    [Fact]
    public async Task Valid_session_gives_a_signed_in_user_with_the_email_as_name()
    {
        var provider = Create(SignedInServer());

        var user = (await provider.GetAuthenticationStateAsync()).User;

        Assert.True(user.Identity?.IsAuthenticated);
        Assert.Equal("ana@example.com", user.Identity?.Name);
    }

    [Fact]
    public async Task Unknown_session_gives_an_anonymous_user()
    {
        Assert.False(await IsSignedInAsync(Create(NoSessionServer())));
    }

    // The first answer is kept: asking again would send a request for every page element that checks who is signed in.
    [Fact]
    public async Task The_server_is_asked_once()
    {
        var server = FakeHandler.Always(() => FakeHandler.Json(HttpStatusCode.OK, """{"email":"ana@example.com"}"""));
        var provider = Create(server);

        await provider.GetAuthenticationStateAsync();
        await provider.GetAuthenticationStateAsync();

        Assert.Single(server.Requests);
    }

    // A failed question must not leave the provider with a failed answer for good.
    [Theory]
    [InlineData("unreachable")]
    [InlineData("timeout")]
    [InlineData("garbage")]
    public async Task Failing_check_gives_an_anonymous_user_and_does_not_throw(string failure)
    {
        HttpMessageHandler server = failure switch
        {
            "unreachable" => FakeHandler.Throwing(FakeHandler.Unreachable()),
            "timeout" => FakeHandler.Throwing(FakeHandler.Timeout()),
            _ => FakeHandler.Always(() => FakeHandler.Json(HttpStatusCode.OK, "not json")),
        };
        var provider = Create(server);

        Assert.False(await IsSignedInAsync(provider));

        // And the provider still works afterwards: signing in changes the state.
        provider.MarkSignedIn("ana@example.com");
        Assert.True(await IsSignedInAsync(provider));
    }

    // US-AUTH-04, state transition: the API says 401 to a request made while we believed the user was signed in.
    [Fact]
    public async Task Rejected_session_signs_out_a_signed_in_user()
    {
        var events = new SessionEvents();
        var provider = Create(SignedInServer(), events);
        Assert.True(await IsSignedInAsync(provider)); // control: signed in before the rejection
        var changes = 0;
        provider.AuthenticationStateChanged += _ => changes++;

        events.RaiseSessionRejected();

        Assert.False(await IsSignedInAsync(provider));
        Assert.Equal(1, changes);
    }

    // No loop: the check "who am I" gets 401 itself when nobody is signed in. That must not set off another check.
    [Fact]
    public async Task Rejected_session_changes_nothing_when_nobody_is_signed_in()
    {
        var events = new SessionEvents();
        var provider = Create(NoSessionServer(), events);
        Assert.False(await IsSignedInAsync(provider));
        var changes = 0;
        provider.AuthenticationStateChanged += _ => changes++;

        events.RaiseSessionRejected();

        Assert.Equal(0, changes);
    }

    [Fact]
    public void Rejected_session_before_the_first_check_changes_nothing()
    {
        var events = new SessionEvents();
        var provider = Create(SignedInServer(), events);
        var changes = 0;
        provider.AuthenticationStateChanged += _ => changes++;

        events.RaiseSessionRejected();

        Assert.Equal(0, changes);
    }

    [Fact]
    public async Task Signing_in_and_out_changes_the_state_and_tells_the_listeners()
    {
        var provider = Create(NoSessionServer());
        var changes = 0;
        provider.AuthenticationStateChanged += _ => changes++;

        provider.MarkSignedIn("ana@example.com");
        Assert.True(await IsSignedInAsync(provider));

        provider.MarkSignedOut();
        Assert.False(await IsSignedInAsync(provider));

        Assert.Equal(2, changes);
    }

    [Fact]
    public async Task Disposed_provider_no_longer_listens()
    {
        var events = new SessionEvents();
        var provider = Create(SignedInServer(), events);
        Assert.True(await IsSignedInAsync(provider));
        var changes = 0;
        provider.AuthenticationStateChanged += _ => changes++;

        provider.Dispose();
        events.RaiseSessionRejected();

        Assert.Equal(0, changes);
    }
}
