using System.Net;

using ExpenseTracker.UnitTests.Web.Auth;
using ExpenseTracker.Web.Accounts;

namespace ExpenseTracker.UnitTests.Web.Accounts;

/// <summary>
/// The account list must show a message, never crash, whatever the server or the network does (error guessing),
/// and must ask the API for exactly the accounts the filter says.
/// </summary>
public sealed class AccountsApiTests
{
    // Shown by the app itself when the API did not give a usable answer.
    private const string LoadFailed = "Could not load the accounts. Try again.";

    private static AccountsApi Api(HttpMessageHandler handler) => new(FakeHandler.Client(handler));

    [Fact]
    public async Task List_returns_the_accounts_of_the_answer()
    {
        var api = Api(FakeHandler.Always(() => FakeHandler.Json(HttpStatusCode.OK, """
            [
              {"id":"0b9a3c1e-5a43-4b7e-9c0e-2f6d1d2c7a10","type":"Bank","name":"Tekući račun","currency":"BAM",
               "country":"BA","bankName":"UniCredit Bank","provider":null,"numberLast4":"7863","isArchived":false},
              {"id":"6c1f8d52-0a6b-4c53-8a43-3a9d7a1b5e22","type":"Online","name":"PayPal - EUR","currency":"EUR",
               "country":null,"bankName":null,"provider":"PayPal","numberLast4":null,"isArchived":true}
            ]
            """)));

        var result = await api.ListAsync(AccountStatusFilter.All);

        Assert.True(result.Succeeded);
        Assert.Equal(2, result.Accounts.Count);
        Assert.Equal("Tekući račun", result.Accounts[0].Name);
        Assert.Equal("7863", result.Accounts[0].NumberLast4);
        Assert.Equal("PayPal", result.Accounts[1].Provider);
        Assert.True(result.Accounts[1].IsArchived);
    }

    [Fact]
    public async Task List_of_no_accounts_is_a_success_with_an_empty_list()
    {
        var api = Api(FakeHandler.Always(() => FakeHandler.Json(HttpStatusCode.OK, "[]")));

        var result = await api.ListAsync(AccountStatusFilter.Active);

        Assert.True(result.Succeeded);
        Assert.Empty(result.Accounts);
    }

    // Equivalence partitions of the filter: each value is sent as the word the API accepts.
    [Theory]
    [InlineData(AccountStatusFilter.Active, "status=active")]
    [InlineData(AccountStatusFilter.Archived, "status=archived")]
    [InlineData(AccountStatusFilter.All, "status=all")]
    public async Task List_asks_the_API_for_the_chosen_status(AccountStatusFilter filter, string expectedQuery)
    {
        var handler = FakeHandler.Always(() => FakeHandler.Json(HttpStatusCode.OK, "[]"));

        await Api(handler).ListAsync(filter);

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("/api/accounts", request.RequestUri!.AbsolutePath);
        Assert.Equal("?" + expectedQuery, request.RequestUri.Query);
    }

    // Error guessing: every failure the browser can produce.
    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.BadGateway)]
    [InlineData(HttpStatusCode.Unauthorized)]
    public async Task List_with_an_error_status_returns_a_message(HttpStatusCode status)
    {
        var api = Api(FakeHandler.Always(() => FakeHandler.Empty(status)));

        var result = await api.ListAsync(AccountStatusFilter.Active);

        Assert.False(result.Succeeded);
        Assert.Equal(LoadFailed, result.Error);
        Assert.Empty(result.Accounts);
    }

    [Fact]
    public async Task List_when_the_server_is_unreachable_returns_a_message()
    {
        var result = await Api(FakeHandler.Throwing(FakeHandler.Unreachable())).ListAsync(AccountStatusFilter.Active);

        Assert.Equal(LoadFailed, result.Error);
    }

    [Fact]
    public async Task List_when_the_server_does_not_answer_in_time_returns_a_message()
    {
        var result = await Api(FakeHandler.Throwing(FakeHandler.Timeout())).ListAsync(AccountStatusFilter.Active);

        Assert.Equal(LoadFailed, result.Error);
    }

    [Theory]
    [InlineData("<html><body>Bad gateway</body></html>", "text/html")]
    [InlineData("{\"accounts\":[]}", "application/json")]
    [InlineData("null", "application/json")]
    [InlineData("[1,2]", "application/json")]
    public async Task List_with_an_answer_that_is_not_a_list_of_accounts_returns_a_message(string body, string mediaType)
    {
        var api = Api(FakeHandler.Always(() => FakeHandler.Json(HttpStatusCode.OK, body, mediaType)));

        var result = await api.ListAsync(AccountStatusFilter.Active);

        Assert.Equal(LoadFailed, result.Error);
    }

    // ---- Adding an account ---------------------------------------------------------------------------------

    private static readonly AccountRequest Request =
        new("Bank", "Tekući račun", "BAM", "3380001234567863", "BA", null, null);

    [Fact]
    public async Task Add_sends_the_account_to_the_API_and_reports_success()
    {
        var handler = FakeHandler.Always(() => FakeHandler.Json(HttpStatusCode.Created, "{}"));

        var result = await Api(handler).AddAsync(Request);

        Assert.True(result.Succeeded);
        var sent = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, sent.Method);
        Assert.Equal("/api/accounts", sent.RequestUri!.AbsolutePath);
        var body = await sent.Content!.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Contains("\"currency\":\"BAM\"", body);
        Assert.Contains("\"number\":\"3380001234567863\"", body);
    }

    [Fact]
    public async Task Add_returns_a_message_for_each_field_the_API_names()
    {
        var api = Api(FakeHandler.Always(() => FakeHandler.Json(HttpStatusCode.Conflict,
            """{"errors":{"number":["You already have an account with this number."],"name":["You already have an account with this name."]}}""",
            "application/problem+json")));

        var result = await api.AddAsync(Request);

        Assert.False(result.Succeeded);
        Assert.Equal("You already have an account with this number.", result.FieldErrors["number"]);
        Assert.Equal("You already have an account with this name.", result.FieldErrors["name"]);
        Assert.Null(result.Message);
    }

    // Keys that are no field of the form (the API could not read the body) must still reach the user.
    [Fact]
    public async Task Add_with_errors_for_no_field_of_the_form_returns_a_general_message()
    {
        var api = Api(FakeHandler.Always(() => FakeHandler.Json(HttpStatusCode.BadRequest,
            """{"errors":{"$.number":["The JSON value could not be converted."]}}""", "application/problem+json")));

        var result = await api.AddAsync(Request);

        Assert.Empty(result.FieldErrors);
        Assert.Equal("Something went wrong. Try again.", result.Message);
    }

    [Theory]
    [InlineData("<html>Bad gateway</html>")]
    [InlineData("[1,2]")]
    [InlineData("")]
    public async Task Add_with_an_answer_that_is_not_a_problem_returns_a_general_message(string body)
    {
        var api = Api(FakeHandler.Always(() => FakeHandler.Json(HttpStatusCode.BadGateway, body, "text/html")));

        var result = await api.AddAsync(Request);

        Assert.False(result.Succeeded);
        Assert.Equal("Something went wrong. Try again.", result.Message);
    }

    [Fact]
    public async Task Add_when_the_server_is_unreachable_returns_a_message()
    {
        var result = await Api(FakeHandler.Throwing(FakeHandler.Unreachable())).AddAsync(Request);

        Assert.Equal("Could not reach the server. Try again.", result.Message);
    }

    // ---- Suggestions (own banks and providers) ---------------------------------------------------------------

    [Fact]
    public async Task Own_banks_are_the_names_of_the_answer()
    {
        var api = Api(FakeHandler.Always(() => FakeHandler.Json(HttpStatusCode.OK, """["Moja banka","Druga banka"]""")));

        Assert.Equal(["Moja banka", "Druga banka"], await api.OwnBanksAsync());
    }

    // Suggestions are a convenience: whatever goes wrong, the form must still work, with an empty list.
    [Fact]
    public async Task Own_providers_are_empty_when_the_server_fails()
    {
        Assert.Empty(await Api(FakeHandler.Always(() => FakeHandler.Empty(HttpStatusCode.InternalServerError))).OwnProvidersAsync());
        Assert.Empty(await Api(FakeHandler.Throwing(FakeHandler.Unreachable())).OwnProvidersAsync());
        Assert.Empty(await Api(FakeHandler.Always(() => FakeHandler.Json(HttpStatusCode.OK, "<html/>", "text/html"))).OwnProvidersAsync());
    }
}
