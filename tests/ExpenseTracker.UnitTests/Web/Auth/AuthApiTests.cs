using System.Net;

using ExpenseTracker.Web.Auth;

namespace ExpenseTracker.UnitTests.Web.Auth;

/// <summary>
/// The pages must show a message, never crash, whatever the server or the network does. Error guessing:
/// every failure the browser can produce (no answer, no answer in time, an answer that is not what we expect).
/// </summary>
public sealed class AuthApiTests
{
    // Copied from the acceptance criterion (US-AUTH-02/AC3), not taken from the production code.
    private const string InvalidCredentials = "Invalid email or password.";

    // These two are shown by the app itself, when the API did not give a usable answer.
    private const string Unreachable = "Could not reach the server. Try again.";
    private const string Unexpected = "Something went wrong. Try again.";

    private static AuthApi Api(HttpMessageHandler handler) => new(FakeHandler.Client(handler));

    // ---- Sign in and registration -------------------------------------------------------------------------

    [Fact]
    public async Task Sign_in_with_wrong_credentials_returns_the_message_of_the_API()
    {
        var api = Api(FakeHandler.Always(() => FakeHandler.Json(HttpStatusCode.Unauthorized,
            $$"""{"title":"Unauthorized","status":401,"detail":"{{InvalidCredentials}}"}""", "application/problem+json")));

        var result = await api.SignInAsync("ana@example.com", "Lozinka124");

        Assert.False(result.Succeeded);
        Assert.Equal(InvalidCredentials, result.Message);
    }

    [Fact]
    public async Task Registration_with_invalid_fields_returns_a_message_for_each_field()
    {
        var api = Api(FakeHandler.Always(() => FakeHandler.Json(HttpStatusCode.BadRequest,
            """{"errors":{"email":["Enter a valid email address."],"password":["Too weak."]}}""", "application/problem+json")));

        var result = await api.RegisterAsync("ana@", "abc");

        Assert.False(result.Succeeded);
        Assert.Equal("Enter a valid email address.", result.FieldErrors["email"]);
        Assert.Equal("Too weak.", result.FieldErrors["password"]);
        Assert.Null(result.Message);
    }

    // The API sends other keys when it cannot read the body at all ("request", "$", "$.email"). No field of the
    // form can show them, and without a general message the user would see nothing happen (error guessing).
    [Theory]
    [InlineData("""{"errors":{"request":["The request field is required."]}}""")]
    [InlineData("""{"errors":{"$.email":["The JSON value could not be converted."],"$":["Invalid start of a value."]}}""")]
    public async Task Errors_for_no_field_of_the_form_become_a_general_message(string body)
    {
        var api = Api(FakeHandler.Always(() => FakeHandler.Json(HttpStatusCode.BadRequest, body, "application/problem+json")));

        var result = await api.RegisterAsync("ana@example.com", "Lozinka123");

        Assert.False(result.Succeeded);
        Assert.Empty(result.FieldErrors);
        Assert.Equal(Unexpected, result.Message);
    }

    [Fact]
    public async Task Field_names_are_matched_without_regard_to_case()
    {
        var api = Api(FakeHandler.Always(() => FakeHandler.Json(HttpStatusCode.BadRequest,
            """{"errors":{"Email":["Enter a valid email address."],"PASSWORD":["Too weak."]}}""", "application/problem+json")));

        var result = await api.RegisterAsync("ana@", "abc");

        Assert.Equal("Enter a valid email address.", result.FieldErrors["email"]);
        Assert.Equal("Too weak.", result.FieldErrors["password"]);
    }

    [Fact]
    public async Task Errors_of_the_form_are_kept_when_other_keys_come_with_them()
    {
        var api = Api(FakeHandler.Always(() => FakeHandler.Json(HttpStatusCode.BadRequest,
            """{"errors":{"email":["Enter a valid email address."],"request":["The request field is required."]}}""",
            "application/problem+json")));

        var result = await api.RegisterAsync("ana@", "Lozinka123");

        Assert.Equal("Enter a valid email address.", result.FieldErrors["email"]);
        Assert.Single(result.FieldErrors);
        Assert.Null(result.Message);
    }

    [Fact]
    public async Task Successful_registration_succeeds()
    {
        var api = Api(FakeHandler.Always(() => FakeHandler.Json(HttpStatusCode.Created, """{"email":"ana@example.com"}""")));

        var result = await api.RegisterAsync("ana@example.com", "Lozinka123");

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task Successful_sign_in_succeeds()
    {
        var api = Api(FakeHandler.Always(() => FakeHandler.Json(HttpStatusCode.OK, """{"email":"ana@example.com"}""")));

        var result = await api.SignInAsync("ana@example.com", "Lozinka123");

        Assert.True(result.Succeeded);
        Assert.Empty(result.FieldErrors);
        Assert.Null(result.Message);
    }

    // Guards the test helper: AuthApi disposes every response, so a handler that handed out
    // one shared response would fail on the second request.
    [Fact]
    public async Task The_same_server_can_answer_two_requests_in_a_row()
    {
        var server = FakeHandler.Always(() => FakeHandler.Json(HttpStatusCode.OK, """{"email":"ana@example.com"}"""));
        var api = Api(server);

        var first = await api.SignInAsync("ana@example.com", "Lozinka123");
        var second = await api.SignInAsync("ana@example.com", "Lozinka123");

        Assert.True(first.Succeeded);
        Assert.True(second.Succeeded);
        Assert.Equal(2, server.Requests.Count);
    }

    // Error guessing: bodies that are not the ProblemDetails the API sends.
    [Theory]
    [InlineData("<html>502 Bad Gateway</html>", "text/html")]    // a proxy in front of the API
    [InlineData("", "application/json")]                           // empty body
    [InlineData("not json at all", "application/json")]
    [InlineData("[1,2,3]", "application/json")]                    // JSON, but an array instead of an object
    [InlineData("\"just a string\"", "application/json")]
    [InlineData("""{"errors":{"email":[42]}}""", "application/json")]  // message that is not text
    [InlineData("""{"errors":"nope"}""", "application/json")]
    [InlineData("""{"detail":42}""", "application/json")]
    public async Task Unusable_error_body_gives_a_general_message(string body, string mediaType)
    {
        var api = Api(FakeHandler.Always(() => FakeHandler.Json(HttpStatusCode.InternalServerError, body, mediaType)));

        var result = await api.SignInAsync("ana@example.com", "Lozinka123");

        Assert.False(result.Succeeded);
        Assert.Equal(Unexpected, result.Message);
    }

    [Fact]
    public async Task Sign_in_when_the_server_cannot_be_reached_gives_a_message()
    {
        var result = await Api(FakeHandler.Throwing(FakeHandler.Unreachable())).SignInAsync("ana@example.com", "Lozinka123");

        Assert.False(result.Succeeded);
        Assert.Equal(Unreachable, result.Message);
    }

    [Fact]
    public async Task Sign_in_that_times_out_gives_the_same_message()
    {
        var result = await Api(FakeHandler.Throwing(FakeHandler.Timeout())).SignInAsync("ana@example.com", "Lozinka123");

        Assert.False(result.Succeeded);
        Assert.Equal(Unreachable, result.Message);
    }

    [Fact]
    public async Task Registration_that_times_out_gives_the_same_message()
    {
        var result = await Api(FakeHandler.Throwing(FakeHandler.Timeout())).RegisterAsync("ana@example.com", "Lozinka123");

        Assert.False(result.Succeeded);
        Assert.Equal(Unreachable, result.Message);
    }

    // TC-AUTH-036: wrong credentials are not an expired session, so they must not send the user to the sign-in page
    // (they are already on it). Checked with the real handler in front of the fake server.
    [Fact]
    public async Task Wrong_credentials_are_not_reported_as_an_expired_session()
    {
        var events = new SessionEvents();
        var raised = 0;
        events.SessionRejected += () => raised++;
        var pipeline = new UnauthorizedHandler(events)
        {
            InnerHandler = FakeHandler.Always(() => FakeHandler.Json(HttpStatusCode.Unauthorized, """{"detail":"Invalid email or password."}""")),
        };

        await new AuthApi(FakeHandler.Client(pipeline)).SignInAsync("ana@example.com", "Lozinka124");

        Assert.Equal(0, raised);
    }

    // ---- Who is signed in -----------------------------------------------------------------------------------

    [Fact]
    public async Task Current_user_is_read_from_the_answer()
    {
        var api = Api(FakeHandler.Always(() => FakeHandler.Json(HttpStatusCode.OK, """{"email":"ana@example.com"}""")));

        Assert.Equal("ana@example.com", await api.GetCurrentUserEmailAsync());
    }

    [Fact]
    public async Task No_session_means_no_current_user()
    {
        var api = Api(FakeHandler.Always(() => FakeHandler.Empty(HttpStatusCode.Unauthorized)));

        Assert.Null(await api.GetCurrentUserEmailAsync());
    }

    public static TheoryData<string, HttpMessageHandler> BrokenCurrentUserAnswers => new()
    {
        { "server cannot be reached", FakeHandler.Throwing(FakeHandler.Unreachable()) },
        { "timeout", FakeHandler.Throwing(FakeHandler.Timeout()) },
        { "answer is not JSON", FakeHandler.Always(() => FakeHandler.Json(HttpStatusCode.OK, "not json")) },
        { "answer is HTML (proxy)", FakeHandler.Always(() => FakeHandler.Json(HttpStatusCode.OK, "<html></html>", "text/html")) },
        { "answer has an unknown encoding", FakeHandler.Always(() => FakeHandler.UnknownCharset(HttpStatusCode.OK, """{"email":"ana@example.com"}""")) },
        { "answer is empty", FakeHandler.Always(() => FakeHandler.Json(HttpStatusCode.OK, "")) },
        { "server error", FakeHandler.Always(() => FakeHandler.Empty(HttpStatusCode.InternalServerError)) },
    };

    // The state provider keeps the first answer. An exception here would be kept too, and the app could not
    // recover without a reload, so every failure must end as "nobody is signed in".
    [Theory]
    [MemberData(nameof(BrokenCurrentUserAnswers))]
    public async Task Broken_answer_for_the_current_user_means_nobody_is_signed_in(string situation, HttpMessageHandler handler)
    {
        Assert.NotNull(situation);

        Assert.Null(await Api(handler).GetCurrentUserEmailAsync());
    }

    // ---- Sign out -------------------------------------------------------------------------------------------

    // US-AUTH-03/AC1 and TC-AUTH-035: 204 is sign-out; 401 means the session was already gone, which is what the user wanted.
    [Theory]
    [InlineData(HttpStatusCode.NoContent)]
    [InlineData(HttpStatusCode.Unauthorized)]
    public async Task Sign_out_succeeds_when_the_session_is_ended_or_was_already_gone(HttpStatusCode status)
    {
        var api = Api(FakeHandler.Always(() => FakeHandler.Empty(status)));

        Assert.True(await api.SignOutAsync());
    }

    // TC-AUTH-037: if the server did not end the session, the user must not be told they are signed out.
    // The cookie is HttpOnly and stays in the browser, so after a reload they would be signed in again.
    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.BadGateway)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    public async Task Sign_out_fails_when_the_server_answers_with_an_error(HttpStatusCode status)
    {
        var api = Api(FakeHandler.Always(() => FakeHandler.Empty(status)));

        Assert.False(await api.SignOutAsync());
    }

    [Fact]
    public async Task Sign_out_fails_when_the_server_cannot_be_reached()
    {
        Assert.False(await Api(FakeHandler.Throwing(FakeHandler.Unreachable())).SignOutAsync());
    }

    [Fact]
    public async Task Sign_out_fails_on_timeout()
    {
        Assert.False(await Api(FakeHandler.Throwing(FakeHandler.Timeout())).SignOutAsync());
    }
}
