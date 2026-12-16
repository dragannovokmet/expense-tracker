using System.Text.Json;

using Dapper;

using ExpenseTracker.ApiTests.Accounts;

using Microsoft.Playwright;

namespace ExpenseTracker.ApiTests.Expenses;

/// <summary>
/// Base for the expense API tests. Every test has its own signed-in user (<see cref="AccountApiTestBase.Me"/>) with
/// the predefined categories, and builds the accounts and cards it needs (names and numbers of
/// docs/test-cases/02-accounts.md and 04-expenses.md).
/// </summary>
public abstract class ExpenseApiTestBase : AccountApiTestBase
{
    // Copied from US-EXP-01 and US-EXP-02, not read from the code.
    protected const string AmountDecimalsMessage = "Amount can have at most 2 decimals.";
    protected const string AmountNotPositiveMessage = "Amount must be greater than 0.";
    protected const string AmountTooLargeMessage = "Amount can be at most 999,999.99.";
    protected const string DateInFutureMessage = "Date cannot be in the future.";
    protected const string DateNotValidMessage = "Date is not valid.";
    protected const string TimeDoesNotExistMessage =
        "This time does not exist in your time zone because of the daylight saving time change.";
    protected const string CurrencyMessage = "Currency is not supported.";
    protected const string PaymentMethodMessage = "Payment method is not valid.";
    protected const string CashMessage = "A cash expense cannot have an account or a card.";
    protected const string BankTransferMessage = "A bank transfer must be from a bank account and cannot have a card.";
    protected const string CardMismatchMessage = "The card does not belong to the selected account.";

    /// <summary>A date in the past, so a test never depends on the clock.</summary>
    protected const string PastDate = "2026-11-30T12:00";

    /// <summary>
    /// A request body as a dictionary, so a test can leave a field out. Defaults: 10 KM, Card, a date in the past.
    /// </summary>
    protected static Dictionary<string, object?> Body(
        string categoryId,
        object? amount = null,
        string currency = "BAM",
        string date = PastDate,
        string paymentMethod = "Card",
        string? accountId = null,
        string? cardId = null,
        string? merchant = null,
        string? description = null,
        string? note = null) => new()
    {
        ["amount"] = amount ?? 10m,
        ["currency"] = currency,
        ["date"] = date,
        ["categoryId"] = categoryId,
        ["paymentMethod"] = paymentMethod,
        ["accountId"] = accountId,
        ["cardId"] = cardId,
        ["merchant"] = merchant,
        ["description"] = description,
        ["note"] = note,
    };

    protected static Task<IAPIResponse> AddExpenseAsync(TestUser user, object body) =>
        user.Api.PostAsync("/api/expenses", new() { DataObject = body });

    protected static Task<IAPIResponse> GetExpenseAsync(TestUser user, string id) =>
        user.Api.GetAsync($"/api/expenses/{id}");

    /// <summary>Adds an expense as the setup of a test, checks that it worked and returns its ID.</summary>
    protected static async Task<string> AddExpenseOkAsync(TestUser user, object body)
    {
        var response = await AddExpenseAsync(user, body);
        Assert.That(response.Status, Is.EqualTo(201), "Setup: adding the expense must succeed. " + await response.TextAsync());

        return await IdAsync(response);
    }

    protected static Task<IAPIResponse> ChangeExpenseAsync(TestUser user, string id, object body) =>
        user.Api.PutAsync($"/api/expenses/{id}", new() { DataObject = body });

    protected static Task<IAPIResponse> DeleteExpenseAsync(TestUser user, string id) =>
        user.Api.DeleteAsync($"/api/expenses/{id}");

    /// <summary>The version of an expense, as it is sent back when the expense is changed.</summary>
    protected static async Task<string> VersionAsync(IAPIResponse response)
    {
        using var json = JsonDocument.Parse(await response.TextAsync());

        return json.RootElement.GetProperty("version").GetString()!;
    }

    /// <summary>The current version of an expense, read with GET.</summary>
    protected static async Task<string> CurrentVersionAsync(TestUser user, string id) =>
        await VersionAsync(await GetExpenseAsync(user, id));

    /// <summary>A request body to change an expense: the same fields as <see cref="Body"/> and the version.</summary>
    protected static Dictionary<string, object?> ChangeBody(
        string categoryId,
        string? version,
        object? amount = null,
        string date = PastDate,
        string paymentMethod = "Card",
        string? accountId = null,
        string? cardId = null,
        string? merchant = null,
        string? description = null,
        string? note = null)
    {
        var body = Body(categoryId, amount, "BAM", date, paymentMethod, accountId, cardId, merchant, description, note);
        body["version"] = version;

        return body;
    }

    /// <summary>The ID of one of the user's categories, for example a predefined one such as "Food".</summary>
    protected static async Task<string> CategoryIdAsync(TestUser user, string name)
    {
        var response = await user.Api.GetAsync("/api/categories?status=all");
        using var json = JsonDocument.Parse(await response.TextAsync());

        return json.RootElement.EnumerateArray()
            .Single(c => c.GetProperty("name").GetString() == name)
            .GetProperty("id").GetString()!;
    }

    protected static async Task ArchiveCategoryAsync(TestUser user, string id) =>
        Assert.That((await user.Api.PostAsync($"/api/categories/{id}/archive")).Status, Is.EqualTo(204));

    /// <summary>The errors of a 400 answer: field name to its messages.</summary>
    protected static async Task<Dictionary<string, string[]>> ErrorsAsync(IAPIResponse response)
    {
        using var json = JsonDocument.Parse(await response.TextAsync());

        return json.RootElement.GetProperty("errors").EnumerateObject()
            .ToDictionary(p => p.Name, p => p.Value.EnumerateArray().Select(e => e.GetString()!).ToArray());
    }

    /// <summary>Asserts a 400 answer with exactly this message under this field.</summary>
    protected static async Task AssertRejectedAsync(IAPIResponse response, string field, string message)
    {
        Assert.That(response.Status, Is.EqualTo(400), await response.TextAsync());
        Assert.That((await ErrorsAsync(response)).GetValueOrDefault(field), Is.EqualTo(new[] { message }));
    }

    /// <summary>The expense list with a query string such as <c>pageSize=50&amp;sort=amount</c>.</summary>
    protected static Task<IAPIResponse> ListAsync(TestUser user, string query = "") =>
        user.Api.GetAsync("/api/expenses" + (query.Length == 0 ? string.Empty : "?" + query));

    /// <summary>Reads a 200 answer of the list.</summary>
    protected static async Task<ExpenseList> ReadListAsync(IAPIResponse response)
    {
        Assert.That(response.Status, Is.EqualTo(200), await response.TextAsync());
        using var json = JsonDocument.Parse(await response.TextAsync());
        var root = json.RootElement;

        return new ExpenseList(
            [.. root.GetProperty("items").EnumerateArray().Select(e => new ListedExpense(
                e.GetProperty("id").GetString()!,
                e.GetProperty("amount").GetDecimal(),
                e.GetProperty("currency").GetString()!,
                e.GetProperty("merchant").GetString()!))],
            root.GetProperty("totalCount").GetInt32(),
            root.GetProperty("page").GetInt32(),
            root.GetProperty("pageSize").GetInt32(),
            root.GetProperty("totals").EnumerateArray()
                .ToDictionary(t => t.GetProperty("currency").GetString()!, t => t.GetProperty("amount").GetDecimal()));
    }

    /// <summary>The IDs of the expenses on the answered page, in order.</summary>
    protected static async Task<List<string>> ListedIdsAsync(TestUser user, string query) =>
        (await ReadListAsync(await ListAsync(user, query))).Items.Select(i => i.Id).ToList();

    protected sealed record ListedExpense(string Id, decimal Amount, string Currency, string Merchant);

    protected sealed record ExpenseList(
        List<ListedExpense> Items, int TotalCount, int Page, int PageSize, Dictionary<string, decimal> Totals);

    /// <summary>A date of the test: day <paramref name="day"/> of November 2026, at noon (always in the past).</summary>
    protected static string November(int day) => $"2026-11-{day:00}T12:00";

    protected static string Enc(string text) => Uri.EscapeDataString(text);

    /// <summary>The number of expenses of the user in the database.</summary>
    protected static async Task<int> CountExpensesAsync(TestUser user)
    {
        await using var db = await OpenDatabaseAsync();

        return await db.QuerySingleAsync<int>(
            """
            SELECT COUNT(*) FROM Expenses e JOIN AspNetUsers u ON u.Id = e.UserId
            WHERE u.NormalizedEmail = UPPER(@Email)
            """, new { user.Email });
    }

    /// <summary>The stored columns of one expense, read with SQL.</summary>
    protected static async Task<StoredExpense?> StoredExpenseAsync(string id)
    {
        await using var db = await OpenDatabaseAsync();

        return await db.QuerySingleOrDefaultAsync<StoredExpense>(
            """
            SELECT Id, Amount, Currency,
                   CONVERT(varchar(19), CAST(Date AS datetime2), 126) AS LocalTime,
                   DATEPART(TZoffset, Date) AS OffsetMinutes,
                   CategoryId, AccountId, CardId, PaymentMethod, Merchant, Description, Note, Source, Status
            FROM Expenses WHERE Id = @id
            """, new { id });
    }

    protected sealed record StoredExpense(
        Guid Id, decimal Amount, string Currency, string LocalTime, int OffsetMinutes, Guid CategoryId,
        Guid? AccountId, Guid? CardId, string PaymentMethod, string Merchant, string Description, string Note,
        string Source, string Status);
}
