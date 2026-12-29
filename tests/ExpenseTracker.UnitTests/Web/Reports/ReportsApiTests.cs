using System.Net;

using ExpenseTracker.Core.Reports;
using ExpenseTracker.UnitTests.Web.Auth;
using ExpenseTracker.Web.Reports;

namespace ExpenseTracker.UnitTests.Web.Reports;

/// <summary>
/// The report page must show a message and never crash, whatever the server or the network does (TC-REP-014, error
/// guessing), and must ask the API for exactly the period and date the page chose.
/// </summary>
public sealed class ReportsApiTests
{
    // Copied from US-REP-01/AC13.
    private const string LoadFailed = "Could not load the report. Try again.";

    private static ReportsApi Api(HttpMessageHandler handler) => new(FakeHandler.Client(handler));

    private static readonly DateOnly Day = new(2026, 11, 16);

    [Fact]
    public async Task A_report_is_read_from_the_answer()
    {
        var api = Api(FakeHandler.Always(() => FakeHandler.Json(HttpStatusCode.OK, """
            {"period":"month","from":"2026-11-01","to":"2026-11-30","currencies":[
              {"currency":"BAM","total":250.00,"count":2,
               "categories":[{"id":"0b9a3c1e-5a43-4b7e-9c0e-2f6d1d2c7a10","name":"Food","color":"#2E7D32","isArchived":false,"amount":250.00,"count":2,"share":100.0}],
               "accounts":[{"id":null,"name":null,"isArchived":false,"amount":250.00,"count":2,"share":100.0}]}]}
            """)));

        var result = await api.GetAsync(ReportPeriodKind.Month, Day);

        Assert.Null(result.Error);
        var currency = Assert.Single(result.Report!.Currencies);
        Assert.Equal(250.00m, currency.Total);
        Assert.Equal("Food", currency.Categories[0].Name);
        Assert.Null(currency.Accounts[0].Id);
        Assert.Equal(new DateOnly(2026, 11, 30), result.Report.To);
    }

    // Equivalence partitions: each kind of period is sent as the word the API accepts, with the date as yyyy-MM-dd.
    [Theory]
    [InlineData(ReportPeriodKind.Day, "?period=day&date=2026-11-16")]
    [InlineData(ReportPeriodKind.Week, "?period=week&date=2026-11-16")]
    [InlineData(ReportPeriodKind.Month, "?period=month&date=2026-11-16")]
    public async Task The_request_names_the_period_and_the_date(ReportPeriodKind kind, string expectedQuery)
    {
        var handler = FakeHandler.Always(() => FakeHandler.Json(HttpStatusCode.OK, """{"period":"day","from":"2026-11-16","to":"2026-11-16","currencies":[]}"""));

        await Api(handler).GetAsync(kind, Day);

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("/api/reports", request.RequestUri!.AbsolutePath);
        Assert.Equal(expectedQuery, request.RequestUri.Query);
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.BadGateway)]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.Unauthorized)]
    public async Task An_error_status_gives_a_message_and_no_report(HttpStatusCode status)
    {
        var result = await Api(FakeHandler.Always(() => FakeHandler.Empty(status))).GetAsync(ReportPeriodKind.Month, Day);

        Assert.Equal(LoadFailed, result.Error);
        Assert.Null(result.Report);
    }

    [Fact]
    public async Task An_unreachable_server_gives_a_message()
    {
        var result = await Api(FakeHandler.Throwing(FakeHandler.Unreachable())).GetAsync(ReportPeriodKind.Month, Day);

        Assert.Equal(LoadFailed, result.Error);
    }

    [Fact]
    public async Task A_server_that_does_not_answer_in_time_gives_a_message()
    {
        var result = await Api(FakeHandler.Throwing(FakeHandler.Timeout())).GetAsync(ReportPeriodKind.Month, Day);

        Assert.Equal(LoadFailed, result.Error);
    }

    [Fact]
    public async Task An_answer_with_an_unknown_encoding_gives_a_message()
    {
        var api = Api(FakeHandler.Always(() => FakeHandler.UnknownCharset(
            HttpStatusCode.OK, """{"period":"month","from":"2026-11-01","to":"2026-11-30","currencies":[]}""")));

        var result = await api.GetAsync(ReportPeriodKind.Month, Day);

        Assert.Equal(LoadFailed, result.Error);
        Assert.Null(result.Report);
    }

    [Theory]
    [InlineData("<html><body>Bad gateway</body></html>", "text/html")]
    [InlineData("null", "application/json")]
    [InlineData("[1,2]", "application/json")]
    public async Task An_answer_that_is_not_a_report_gives_a_message(string body, string mediaType)
    {
        var api = Api(FakeHandler.Always(() => FakeHandler.Json(HttpStatusCode.OK, body, mediaType)));

        var result = await api.GetAsync(ReportPeriodKind.Month, Day);

        Assert.Equal(LoadFailed, result.Error);
    }
}
