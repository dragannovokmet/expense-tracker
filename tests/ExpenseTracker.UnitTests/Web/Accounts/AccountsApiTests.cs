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
}
