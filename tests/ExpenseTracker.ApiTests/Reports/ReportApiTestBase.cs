using System.Text.Json;

using ExpenseTracker.ApiTests.Expenses;

using Microsoft.Playwright;

namespace ExpenseTracker.ApiTests.Reports;

/// <summary>
/// Base for the report API tests. Reports take the date from the request, so the tests use fixed dates in the past and
/// need no controlled clock. The amounts 1, 2, 4 and 8 are used on purpose in the boundary tests: every sum then shows
/// exactly which expenses were counted (6 = 2 + 4).
/// </summary>
public abstract class ReportApiTestBase : ExpenseApiTestBase
{
    protected const string PeriodMessage = "Period must be day, week or month.";
    protected const string DateRequiredMessage = "Date is required.";

    protected sealed record Line(
        string? Id, string? Name, string? Color, bool IsArchived, decimal Amount, int Count, decimal Share);

    protected sealed record CurrencyData(string Currency, decimal Total, int Count, List<Line> Categories, List<Line> Accounts);

    protected sealed record ReportData(string Period, string From, string To, List<CurrencyData> Currencies)
    {
        public CurrencyData this[string currency] => Currencies.Single(c => c.Currency == currency);

        public List<string> CurrencyCodes => [.. Currencies.Select(c => c.Currency)];
    }

    protected static Task<IAPIResponse> ReportRawAsync(TestUser user, string query) =>
        user.Api.GetAsync("/api/reports?" + query);

    /// <summary>The report of the period that contains the date (<c>2026-11-16</c>); the answer must be 200.</summary>
    protected static async Task<ReportData> ReportAsync(TestUser user, string period, string date)
    {
        var response = await ReportRawAsync(user, $"period={period}&date={date}");
        Assert.That(response.Status, Is.EqualTo(200), await response.TextAsync());

        using var json = JsonDocument.Parse(await response.TextAsync());
        var root = json.RootElement;

        return new ReportData(
            root.GetProperty("period").GetString()!,
            root.GetProperty("from").GetString()!,
            root.GetProperty("to").GetString()!,
            [.. root.GetProperty("currencies").EnumerateArray().Select(c => new CurrencyData(
                c.GetProperty("currency").GetString()!,
                c.GetProperty("total").GetDecimal(),
                c.GetProperty("count").GetInt32(),
                [.. c.GetProperty("categories").EnumerateArray().Select(ReadLine)],
                [.. c.GetProperty("accounts").EnumerateArray().Select(ReadLine)]))]);
    }

    private static Line ReadLine(JsonElement e) => new(
        Text(e, "id"),
        Text(e, "name"),
        e.TryGetProperty("color", out _) ? Text(e, "color") : null,
        e.GetProperty("isArchived").GetBoolean(),
        e.GetProperty("amount").GetDecimal(),
        e.GetProperty("count").GetInt32(),
        e.GetProperty("share").GetDecimal());

    private static string? Text(JsonElement e, string name) =>
        e.GetProperty(name) is { ValueKind: not JsonValueKind.Null } value ? value.GetString() : null;

    /// <summary>Adds a Bank account in KM and returns its ID (the name and number are the test's own).</summary>
    protected static Task<string> BankAccountAsync(TestUser user, string name, string number) =>
        AddOkAsync(user, Bank(name, number));

    protected static async Task ArchiveAccountAsync(TestUser user, string id) =>
        Assert.That((await PostActionAsync(user, id, "archive")).Status, Is.EqualTo(204));
}
