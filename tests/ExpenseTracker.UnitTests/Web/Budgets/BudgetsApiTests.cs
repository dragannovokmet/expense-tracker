using System.Net;

using ExpenseTracker.UnitTests.Web.Auth;
using ExpenseTracker.Web.Budgets;

namespace ExpenseTracker.UnitTests.Web.Budgets;

/// <summary>
/// The budget page must show a message and never crash, and never mistake a failure for a month without a budget
/// (TC-BUD-021, error guessing). It must ask the API for exactly the month and category it chose.
/// </summary>
public sealed class BudgetsApiTests
{
    // Copied from US-BUD-02/AC10.
    private const string LoadFailed = "Could not load the budget. Try again.";

    private static readonly DateOnly October = new(2026, 10, 1);
    private static readonly Guid Food = new("0b9a3c1e-5a43-4b7e-9c0e-2f6d1d2c7a10");

    private static BudgetsApi Api(HttpMessageHandler handler) => new(FakeHandler.Client(handler));

    [Fact]
    public async Task A_budget_is_read_from_the_answer()
    {
        var api = Api(FakeHandler.Always(() => FakeHandler.Json(HttpStatusCode.OK, """
            {"month":"2026-10",
             "overall":{"amount":1700.00,"spent":200.00,"remaining":1500.00,"usedPercent":11.7,"state":"withinLimit"},
             "categories":[{"id":"0b9a3c1e-5a43-4b7e-9c0e-2f6d1d2c7a10","name":"Food","color":"#2E7D32","isArchived":false,
                            "amount":null,"spent":50.00,"remaining":null,"usedPercent":null,"state":null}],
             "notIncluded":[{"currency":"EUR","amount":15.00}],
             "changes":[{"categoryId":null,"month":"2026-09","amount":1700.00}]}
            """)));

        var result = await api.GetAsync(October);

        Assert.Null(result.Error);
        Assert.Equal(1700.00m, result.Budget!.Overall.Amount);
        Assert.Null(Assert.Single(result.Budget.Categories).Amount);
        Assert.Equal("EUR", Assert.Single(result.Budget.NotIncluded).Currency);
        Assert.Equal("2026-09", Assert.Single(result.Budget.Changes).Month);
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.BadRequest)]
    public async Task An_error_status_gives_a_message_and_no_budget(HttpStatusCode status)
    {
        var result = await Api(FakeHandler.Always(() => FakeHandler.Empty(status))).GetAsync(October);

        Assert.Null(result.Budget);
        Assert.Equal(LoadFailed, result.Error);
    }

    [Fact]
    public async Task An_unreachable_server_gives_a_message()
    {
        var result = await Api(FakeHandler.Throwing(FakeHandler.Unreachable())).GetAsync(October);

        Assert.Equal(LoadFailed, result.Error);
    }

    [Fact]
    public async Task The_requests_name_the_month_and_the_category()
    {
        var handler = FakeHandler.Always(() => FakeHandler.Empty(HttpStatusCode.NoContent));
        var api = Api(handler);

        await api.RemoveAsync(October, null);
        await api.RemoveAsync(October, Food);

        Assert.Equal(
            ["?month=2026-10", $"?month=2026-10&categoryId={Food}"],
            handler.Requests.Select(r => r.RequestUri!.Query));
        Assert.All(handler.Requests, r => Assert.Equal(HttpMethod.Delete, r.Method));
    }
}
