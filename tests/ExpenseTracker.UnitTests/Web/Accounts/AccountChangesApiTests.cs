using System.Net;

using ExpenseTracker.UnitTests.Web.Auth;
using ExpenseTracker.Web.Accounts;

namespace ExpenseTracker.UnitTests.Web.Accounts;

/// <summary>
/// Reading one account and changing accounts and cards: the right request goes out, and every answer the server
/// can give becomes a message for the page (error guessing: 404, 409, no answer, an answer that is not JSON).
/// </summary>
public sealed class AccountChangesApiTests
{
    private static readonly Guid Id = Guid.Parse("0b9a3c1e-5a43-4b7e-9c0e-2f6d1d2c7a10");

    // Copied from the acceptance criteria (US-ACC-04/AC6), the way the API sends it in "detail".
    private const string HasExpenses = "This account has expenses. Archive it instead.";

    private static AccountsApi Api(HttpMessageHandler handler) => new(FakeHandler.Client(handler));

    // ---- One account -----------------------------------------------------------------------------------------

    [Fact]
    public async Task Get_returns_the_account_with_its_full_number_and_cards()
    {
        var handler = FakeHandler.Always(() => FakeHandler.Json(HttpStatusCode.OK, $$"""
            {"id":"{{Id}}","type":"Bank","name":"Tekući račun","currency":"BAM","number":"BA393380001234567863",
             "country":"BA","bankCode":"338","bankName":"UniCredit Bank","provider":null,"isArchived":false,
             "cards":[{"id":"6c1f8d52-0a6b-4c53-8a43-3a9d7a1b5e22","accountId":"{{Id}}","name":"Visa","type":"Credit",
                       "last4":"4821","isVirtual":true,"isArchived":false}]}
            """));

        var result = await Api(handler).GetAsync(Id);

        Assert.True(result.Succeeded);
        Assert.Equal("BA393380001234567863", result.Account!.Number);
        var card = Assert.Single(result.Account.Cards);
        Assert.Equal("4821", card.Last4);
        Assert.True(card.IsVirtual);
        Assert.Equal($"/api/accounts/{Id}", handler.Requests.Single().RequestUri!.AbsolutePath);
    }

    [Fact]
    public async Task Get_of_an_account_that_does_not_exist_says_so()
    {
        var result = await Api(FakeHandler.Always(() => FakeHandler.Empty(HttpStatusCode.NotFound))).GetAsync(Id);

        Assert.True(result.NotFound);
        Assert.Null(result.Error);
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError, "{}")]
    [InlineData(HttpStatusCode.OK, "null")]
    [InlineData(HttpStatusCode.OK, "<html/>")]
    public async Task Get_with_a_bad_answer_returns_a_message(HttpStatusCode status, string body)
    {
        var result = await Api(FakeHandler.Always(() => FakeHandler.Json(status, body))).GetAsync(Id);

        Assert.Equal("Could not load the account. Try again.", result.Error);
        Assert.False(result.NotFound);
    }

    [Fact]
    public async Task Get_when_the_server_is_unreachable_returns_a_message()
    {
        var result = await Api(FakeHandler.Throwing(FakeHandler.Unreachable())).GetAsync(Id);

        Assert.Equal("Could not load the account. Try again.", result.Error);
    }

    // ---- The request that goes out ---------------------------------------------------------------------------

    public static TheoryData<string, string, string, Func<AccountsApi, Task<SaveResult>>> Operations => new()
    {
        { "PUT", $"/api/accounts/{Id}", "change account", api => api.ChangeAsync(Id, new("Bank", "A", "BAM", null, null, null, null)) },
        { "POST", $"/api/accounts/{Id}/archive", "archive account", api => api.ArchiveAsync(Id) },
        { "POST", $"/api/accounts/{Id}/restore", "restore account", api => api.RestoreAsync(Id) },
        { "DELETE", $"/api/accounts/{Id}", "delete account", api => api.DeleteAsync(Id) },
        { "POST", $"/api/accounts/{Id}/cards", "add card", api => api.AddCardAsync(Id, new("Visa", "4821", "Debit", false)) },
        { "PUT", $"/api/cards/{Id}", "change card", api => api.ChangeCardAsync(Id, new("Visa", "4821", "Debit", false)) },
        { "POST", $"/api/cards/{Id}/archive", "archive card", api => api.ArchiveCardAsync(Id) },
        { "POST", $"/api/cards/{Id}/restore", "restore card", api => api.RestoreCardAsync(Id) },
        { "DELETE", $"/api/cards/{Id}", "delete card", api => api.DeleteCardAsync(Id) },
    };

    [Theory]
    [MemberData(nameof(Operations))]
    public async Task Each_operation_sends_the_request_the_API_expects(
        string method, string path, string operation, Func<AccountsApi, Task<SaveResult>> run)
    {
        var handler = FakeHandler.Always(() => FakeHandler.Empty(HttpStatusCode.NoContent));

        var result = await run(Api(handler));

        Assert.True(result.Succeeded, operation);
        var sent = Assert.Single(handler.Requests);
        Assert.Equal(method, sent.Method.Method);
        Assert.Equal(path, sent.RequestUri!.AbsolutePath);
    }

    // ---- The answers -------------------------------------------------------------------------------------------

    [Theory]
    [MemberData(nameof(Operations))]
    public async Task Each_operation_reports_an_item_that_is_gone(
        string method, string path, string operation, Func<AccountsApi, Task<SaveResult>> run)
    {
        _ = (method, path);
        var result = await run(Api(FakeHandler.Always(() => FakeHandler.Empty(HttpStatusCode.NotFound))));

        Assert.False(result.Succeeded, operation);
        Assert.Equal("This item no longer exists. It may have been deleted.", result.Message);
    }

    [Fact]
    public async Task Delete_of_an_account_with_expenses_returns_the_message_of_the_API()
    {
        var api = Api(FakeHandler.Always(() => FakeHandler.Json(HttpStatusCode.Conflict,
            $$"""{"title":"Conflict","status":409,"detail":"{{HasExpenses}}"}""", "application/problem+json")));

        var result = await api.DeleteAsync(Id);

        Assert.False(result.Succeeded);
        Assert.Equal(HasExpenses, result.Message);
    }

    [Fact]
    public async Task Card_with_invalid_fields_returns_a_message_for_each_field()
    {
        var api = Api(FakeHandler.Always(() => FakeHandler.Json(HttpStatusCode.BadRequest,
            """{"errors":{"name":["Card name is required."],"last4":["Enter the last 4 digits of the card."]}}""",
            "application/problem+json")));

        var result = await api.AddCardAsync(Id, new("", "482", "Debit", false));

        Assert.Equal("Card name is required.", result.FieldErrors["name"]);
        Assert.Equal("Enter the last 4 digits of the card.", result.FieldErrors["last4"]);
    }

    [Theory]
    [InlineData("<html>Bad gateway</html>")]
    [InlineData("[1]")]
    public async Task Change_with_an_answer_that_is_not_a_problem_returns_a_general_message(string body)
    {
        var api = Api(FakeHandler.Always(() => FakeHandler.Json(HttpStatusCode.BadGateway, body, "text/html")));

        var result = await api.ArchiveAsync(Id);

        Assert.Equal("Something went wrong. Try again.", result.Message);
    }

    [Fact]
    public async Task Change_when_the_server_does_not_answer_in_time_returns_a_message()
    {
        var result = await Api(FakeHandler.Throwing(FakeHandler.Timeout())).DeleteCardAsync(Id);

        Assert.Equal("Could not reach the server. Try again.", result.Message);
    }
}
