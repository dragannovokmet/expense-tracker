using System.Net;

using ExpenseTracker.Web.Auth;

namespace ExpenseTracker.UnitTests.Web.Auth;

public sealed class UnauthorizedHandlerTests
{
    private static (HttpClient Client, SessionEvents Events, Func<int> Raised) Create(HttpStatusCode status)
    {
        var events = new SessionEvents();
        var raised = 0;
        events.SessionRejected += () => raised++;

        var handler = new UnauthorizedHandler(events) { InnerHandler = FakeHandler.Always(() => FakeHandler.Empty(status)) };
        return (FakeHandler.Client(handler), events, () => raised);
    }

    // TC-AUTH-035 / US-AUTH-04, state transition: a 401 on a normal request means the session is gone.
    [Fact]
    public async Task Unauthorized_answer_to_a_normal_request_tells_the_app_the_session_is_gone()
    {
        var (client, _, raised) = Create(HttpStatusCode.Unauthorized);

        using var response = await client.GetAsync("api/anything", TestContext.Current.CancellationToken);

        Assert.Equal(1, raised());
    }

    // Positive control for the next test: the same 401 does raise the event when the caller does not opt out.
    // TC-AUTH-036: a 401 to a sign-in attempt is "wrong password", not an expired session.
    [Fact]
    public async Task Unauthorized_answer_to_a_request_handled_by_its_caller_raises_nothing()
    {
        var (client, _, raised) = Create(HttpStatusCode.Unauthorized);
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/auth/login");
        request.Options.Set(UnauthorizedHandler.HandledByCaller, true);

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(0, raised());
    }

    // Equivalence partitioning of the status: only 401 means "no session". 403, 404 and 500 mean something else.
    [Theory]
    [InlineData(HttpStatusCode.OK)]
    [InlineData(HttpStatusCode.NoContent)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task Other_answers_raise_nothing(HttpStatusCode status)
    {
        var (client, _, raised) = Create(status);

        using var response = await client.GetAsync("api/anything", TestContext.Current.CancellationToken);

        Assert.Equal(0, raised());
    }
}
