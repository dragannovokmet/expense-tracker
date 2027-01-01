using System.Globalization;
using System.Text.Json;

using Dapper;

using ExpenseTracker.ApiTests.Budgets;

using Microsoft.Playwright;

namespace ExpenseTracker.ApiTests.Planned;

/// <summary>
/// Base for the planned expense API tests (docs/test-cases/07-planned-expenses.md). The server decides whether a
/// month is future, current or past by its own clock, so the tests use months of 2090 as future ones and November
/// 2025 as a past one. Items of a past month are made with the test-only seeding endpoint.
/// </summary>
public abstract class PlannedApiTestBase : BudgetApiTestBase
{
    protected const string December = "2090-12";
    protected const string January = "2091-01";
    protected const string Past = "2025-11";

    // Copied from US-PLN-01 to US-PLN-05 and US-EXP-01.
    protected const string Closed = "This month is closed.";
    protected const string PaidCurrent = "A paid item of the current month cannot be deleted.";
    protected const string FutureOnly = "All items can be deleted only in a future month.";
    protected const string AlreadyPaid = "This item is already paid.";
    protected const string Skipped = "This item is skipped.";
    protected const string Changed = "This item was changed in the meantime. Reload it.";

    protected sealed record Item(
        string Id, string Month, string? ExpectedDate, decimal Amount, string Currency, string CategoryId,
        string? PaymentMethod, string? AccountId, string? CardId, string? CardName, string? CardLast4,
        string Description, string Note, string State,
        string Version, string? ExpenseId, decimal? PaidAmount, string? PaidCurrency, decimal? Difference,
        bool CategoryArchived, bool AccountArchived, bool CardArchived);

    protected sealed record ItemDetails(string Kind, Item Item);

    protected sealed record Total(string Currency, decimal Planned, decimal Paid, decimal StillToPay);

    protected sealed record Warning(string? CategoryId, decimal Planned, decimal Budget, string Message);

    protected sealed record Plan(
        string Month, string Kind, List<Item> Items, List<Total> Totals, List<Warning> Warnings, List<Sum> NotCompared);

    /// <summary>The month of today in Europe/Sarajevo, written as <c>2026-12</c>.</summary>
    protected static string CurrentMonth => Today.ToString("yyyy-MM", CultureInfo.InvariantCulture);

    protected static DateTime Today => TimeZoneInfo.ConvertTimeFromUtc(
        DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("Europe/Sarajevo")).Date;

    /// <summary>The start of today, which is never in the future.</summary>
    protected static string TodayNoon => Today.ToString("yyyy-MM-dd'T'00:00", CultureInfo.InvariantCulture);

    /// <summary>A request body as a dictionary, so a test can leave a field out. Defaults: Kasko, KM 122.54.</summary>
    protected static Dictionary<string, object?> PlanBody(
        string month,
        string categoryId,
        object? amount = null,
        string currency = "BAM",
        string description = "Kasko insurance",
        string? expectedDate = null,
        string? paymentMethod = null,
        string? accountId = null,
        string? cardId = null,
        string? note = null) => new()
    {
        ["month"] = month,
        ["expectedDate"] = expectedDate,
        ["amount"] = amount ?? 122.54m,
        ["currency"] = currency,
        ["categoryId"] = categoryId,
        ["paymentMethod"] = paymentMethod,
        ["accountId"] = accountId,
        ["cardId"] = cardId,
        ["description"] = description,
        ["note"] = note,
    };

    /// <summary>Every field of an item as it is sent back with a change.</summary>
    protected static Dictionary<string, object?> BodyOf(Item item)
    {
        var body = PlanBody(
            item.Month, item.CategoryId, item.Amount, item.Currency, item.Description, item.ExpectedDate,
            item.PaymentMethod, item.AccountId, item.CardId, item.Note);
        body["version"] = item.Version;

        return body;
    }

    protected static Dictionary<string, object?> With(Dictionary<string, object?> body, string field, object? value)
    {
        var copy = new Dictionary<string, object?>(body) { [field] = value };

        return copy;
    }

    protected static Task<IAPIResponse> AddItemRawAsync(TestUser user, object body) =>
        user.Api.PostAsync("/api/planned-expenses", new() { DataObject = body });

    protected static async Task<Item> AddItemAsync(TestUser user, object body)
    {
        var response = await AddItemRawAsync(user, body);
        Assert.That(response.Status, Is.EqualTo(201), await response.TextAsync());

        return await ReadAsync<Item>(response);
    }

    /// <summary>An item made by the seeding endpoint, also in a past month.</summary>
    protected async Task<Item> SeedAsync(TestUser user, string month, Dictionary<string, object?>? body = null)
    {
        body ??= PlanBody(month, await CategoryIdAsync(user, "Bills"));
        var response = await user.Api.PostAsync("/api/test/planned-expenses", new() { DataObject = body });
        Assert.That(response.Status, Is.EqualTo(201), await response.TextAsync());

        return await ItemAsync(user, month, await IdAsync(response));
    }

    protected static async Task<Plan> PlanAsync(TestUser user, string month)
    {
        var response = await user.Api.GetAsync($"/api/planned-expenses?month={month}");
        Assert.That(response.Status, Is.EqualTo(200), await response.TextAsync());

        return await ReadAsync<Plan>(response);
    }

    protected static async Task<Item> ItemAsync(TestUser user, string month, string id) =>
        (await PlanAsync(user, month)).Items.Single(i => i.Id == id);

    protected static Task<IAPIResponse> ReadItemAsync(TestUser user, string id) =>
        user.Api.GetAsync($"/api/planned-expenses/{id}");

    protected static Task<IAPIResponse> ChangeItemAsync(TestUser user, string id, object body) =>
        user.Api.PutAsync($"/api/planned-expenses/{id}", new() { DataObject = body });

    protected static Task<IAPIResponse> DeleteItemAsync(TestUser user, string id) =>
        user.Api.DeleteAsync($"/api/planned-expenses/{id}");

    /// <summary>Delete all, with the items the user was asked about.</summary>
    protected static Task<IAPIResponse> DeleteMonthAsync(TestUser user, string month, params string[] ids) =>
        user.Api.DeleteAsync($"/api/planned-expenses?month={month}", new() { DataObject = new { itemIds = ids } });

    protected static Task<IAPIResponse> PayRawAsync(TestUser user, string id, object body) =>
        user.Api.PostAsync($"/api/planned-expenses/{id}/pay", new() { DataObject = body });

    /// <summary>Pays the item with today's date and returns the ID of the expense.</summary>
    protected async Task<string> PayAsync(TestUser user, Item item, decimal? amount = null, string? date = null)
    {
        var response = await PayRawAsync(
            user, item.Id, Body(item.CategoryId, amount ?? item.Amount, item.Currency, date ?? TodayNoon));
        Assert.That(response.Status, Is.EqualTo(201), await response.TextAsync());

        return await IdAsync(response);
    }

    protected static Task<IAPIResponse> SkipAsync(TestUser user, string id) =>
        user.Api.PostAsync($"/api/planned-expenses/{id}/skip");

    protected static Task<IAPIResponse> UndoSkipAsync(TestUser user, string id) =>
        user.Api.PostAsync($"/api/planned-expenses/{id}/undo-skip");

    protected static Task<IAPIResponse> CopyRawAsync(
        TestUser user, string month, IEnumerable<string>? ids, bool replace = false, params string[] replaceIds) =>
        user.Api.PostAsync(
            "/api/planned-expenses/copy", new() { DataObject = new { month, itemIds = ids, replace, replaceIds } });

    protected static async Task<List<Item>> CopyAsync(
        TestUser user, string month, IEnumerable<string> ids, bool replace = false, params string[] replaceIds)
    {
        var response = await CopyRawAsync(user, month, ids, replace, replaceIds);
        Assert.That(response.Status, Is.EqualTo(201), await response.TextAsync());

        return await ReadAsync<List<Item>>(response);
    }

    protected static async Task AssertConflictAsync(IAPIResponse response, string detail)
    {
        Assert.That(response.Status, Is.EqualTo(409), await response.TextAsync());
        Assert.That(await DetailAsync(response), Is.EqualTo(detail));
    }

    protected static async Task<T> ReadAsync<T>(IAPIResponse response) =>
        JsonSerializer.Deserialize<T>(await response.TextAsync(), JsonSerializerOptions.Web)!;

    /// <summary>The number of planned items of the user in the database.</summary>
    protected static async Task<int> CountItemsAsync(TestUser user)
    {
        await using var db = await OpenDatabaseAsync();

        return await db.QuerySingleAsync<int>(
            """
            SELECT COUNT(*) FROM PlannedExpenses p JOIN AspNetUsers u ON u.Id = p.UserId
            WHERE u.NormalizedEmail = UPPER(@Email)
            """, new { user.Email });
    }
}
