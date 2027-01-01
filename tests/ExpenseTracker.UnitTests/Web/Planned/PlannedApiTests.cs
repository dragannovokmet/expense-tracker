using System.Net;

using ExpenseTracker.UnitTests.Web.Auth;
using ExpenseTracker.Web.Expenses;
using ExpenseTracker.Web.Planned;

namespace ExpenseTracker.UnitTests.Web.Planned;

/// <summary>
/// The page of the plan must show a message and never crash, and never mistake a failure for a month without items
/// (TC-PLN-032, error guessing). It must ask the API for exactly the month it shows.
/// </summary>
public sealed class PlannedApiTests
{
    // Copied from US-PLN-03/AC8.
    private const string LoadFailed = "Could not load the plan. Try again.";

    private static readonly DateOnly December = new(2026, 12, 1);

    private static PlannedApi Api(HttpMessageHandler handler) => new(FakeHandler.Client(handler));

    [Fact]
    public async Task A_plan_is_read_from_the_answer()
    {
        var handler = FakeHandler.Always(() => FakeHandler.Json(HttpStatusCode.OK, """
            {"month":"2026-12","kind":"current","nextMonthKind":"future",
             "items":[{"id":"0b9a3c1e-5a43-4b7e-9c0e-2f6d1d2c7a10","month":"2026-12","expectedDate":"2026-12-25",
                       "amount":122.54,"currency":"BAM","categoryId":"0b9a3c1e-5a43-4b7e-9c0e-2f6d1d2c7a11",
                       "paymentMethod":null,"accountId":null,"cardId":null,"cardName":null,"cardLast4":null,
                       "description":"Kasko insurance","note":"","state":"Paid","version":"AAAAAAAAB9E=",
                       "expenseId":"0b9a3c1e-5a43-4b7e-9c0e-2f6d1d2c7a12","paidAmount":124.10,"paidCurrency":"BAM",
                       "difference":1.56,"categoryArchived":false,"accountArchived":false,"cardArchived":false}],
             "totals":[{"currency":"BAM","planned":122.54,"paid":124.10,"stillToPay":0}],
             "warnings":[{"categoryId":null,"planned":122.54,"budget":100.00,
                          "message":"Planned KM 122.54, budget KM 100.00."}],
             "notCompared":[{"currency":"EUR","amount":15.00}]}
            """));

        var result = await Api(handler).GetAsync(December);

        Assert.Null(result.Error);
        var item = Assert.Single(result.Plan!.Items);
        Assert.Equal((new DateOnly(2026, 12, 25), 122.54m, "Paid"), (item.ExpectedDate, item.Amount, item.State));
        Assert.Equal((124.10m, 1.56m), (item.PaidAmount, item.Difference));
        Assert.Equal(124.10m, Assert.Single(result.Plan.Totals).Paid);
        Assert.Equal("Planned KM 122.54, budget KM 100.00.", Assert.Single(result.Plan.Warnings).Message);
        Assert.Equal("EUR", Assert.Single(result.Plan.NotCompared).Currency);
        Assert.Equal("?month=2026-12", Assert.Single(handler.Requests).RequestUri!.Query);
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.BadRequest)]
    public async Task An_error_status_gives_a_message_and_no_plan(HttpStatusCode status)
    {
        var result = await Api(FakeHandler.Always(() => FakeHandler.Empty(status))).GetAsync(December);

        Assert.Null(result.Plan);
        Assert.Equal(LoadFailed, result.Error);
    }

    [Fact]
    public async Task An_unreachable_server_gives_a_message()
    {
        var result = await Api(FakeHandler.Throwing(FakeHandler.Unreachable())).GetAsync(December);

        Assert.Equal(LoadFailed, result.Error);
    }

    // TC-PLN-056: an item that was deleted is told apart from a server that failed.
    [Fact]
    public async Task A_deleted_item_is_not_an_error_of_the_server()
    {
        var result = await Api(FakeHandler.Always(() => FakeHandler.Empty(HttpStatusCode.NotFound)))
            .GetOneAsync(Guid.NewGuid());

        Assert.True(result.NotFound);
        Assert.Null(result.Error);
    }

    [Fact]
    public async Task A_failed_read_of_one_item_gives_a_message()
    {
        var result = await Api(FakeHandler.Always(() => FakeHandler.Empty(HttpStatusCode.InternalServerError)))
            .GetOneAsync(Guid.NewGuid());

        Assert.False(result.NotFound);
        Assert.Equal("Could not load the planned item. Try again.", result.Error);
    }

    // The API names the date of an item "expectedDate": the form must show it at its field (TC-PLN-003).
    [Fact]
    public async Task An_error_of_the_expected_date_belongs_to_its_field()
    {
        var handler = FakeHandler.Always(() => FakeHandler.Json(HttpStatusCode.BadRequest, """
            {"errors":{"expectedDate":["The date must be in the planned month."]}}
            """));

        var result = await Api(handler).AddAsync(new PlannedRequest(
            "2026-12", "2027-01-01", 10m, "BAM", Guid.NewGuid(), null, null, null, "Kasko insurance", ""));

        Assert.Equal("The date must be in the planned month.", result.FieldErrors["expectedDate"]);
    }

    [Fact]
    public async Task Delete_all_asks_for_the_month_on_the_screen()
    {
        var handler = FakeHandler.Always(() => FakeHandler.Empty(HttpStatusCode.NoContent));

        var result = await Api(handler).DeleteMonthAsync(December, [Guid.NewGuid()]);

        Assert.True(result.Succeeded);
        var request = Assert.Single(handler.Requests);
        Assert.Equal((HttpMethod.Delete, "?month=2026-12"), (request.Method, request.RequestUri!.Query));
    }

    // TC-PLN-062: the message of a refusal is the one of the API.
    [Fact]
    public async Task A_refused_action_gives_the_message_of_the_answer()
    {
        var handler = FakeHandler.Always(() => FakeHandler.Json(HttpStatusCode.Conflict, """
            {"detail":"This item is already paid."}
            """));

        var result = await Api(handler).SkipAsync(Guid.NewGuid());

        Assert.Equal("This item is already paid.", result.Message);
    }

    // TC-PLN-061: the refusal names no field of a form; it must not become the general message.
    [Fact]
    public async Task A_copy_of_an_item_that_is_gone_says_that_the_item_is_not_valid()
    {
        var handler = FakeHandler.Always(() => FakeHandler.Json(HttpStatusCode.BadRequest, """
            {"errors":{"itemIds":["Item is not valid."]}}
            """));

        var result = await Api(handler).CopyAsync(new CopyPlanRequest("2090-12", [Guid.NewGuid()], Replace: false, []));

        Assert.Equal("Item is not valid.", result.FieldErrors["itemIds"]);
    }

    // TC-PLN-023.
    [Fact]
    public async Task An_action_on_a_deleted_item_says_that_it_no_longer_exists()
    {
        var api = Api(FakeHandler.Always(() => FakeHandler.Empty(HttpStatusCode.NotFound)));

        Assert.Equal("This planned item no longer exists.", (await api.UndoSkipAsync(Guid.NewGuid())).Message);
        Assert.Equal("This planned item no longer exists.", (await api.DeleteAsync(Guid.NewGuid())).Message);
        var expense = new ExpenseRequest(10m, "BAM", "2026-12-01T12:00", Guid.NewGuid(), "Cash", null, null, "", "", "");
        Assert.Equal("This planned item no longer exists.", (await api.PayAsync(Guid.NewGuid(), expense)).Message);
    }
}
