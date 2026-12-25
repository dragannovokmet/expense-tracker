using System.Text.Json;

using Dapper;

using ExpenseTracker.ApiTests.Expenses;

using Microsoft.Playwright;

namespace ExpenseTracker.ApiTests.Groups;

/// <summary>
/// Base for the group API tests (docs/test-cases/08-groups.md). Every test has its own user with the predefined
/// categories and builds the groups and expenses it needs.
/// </summary>
public abstract class GroupApiTestBase : ExpenseApiTestBase
{
    // Copied from US-GRP-01 and US-GRP-02, not read from the code.
    protected const string NameRequiredMessage = "Name is required.";
    protected const string NameTooLongMessage = "Name can have at most 50 characters.";
    protected const string LineBreakMessage = "Name cannot contain line breaks or tabs.";
    protected const string InvisibleMessage = "Name cannot contain invisible characters.";
    protected const string DuplicateNameMessage = "You already have a group with this name.";
    protected const string NoteTooLongMessage = "Note can have at most 1000 characters.";
    protected const string PeriodMessage = "The start of the period cannot be after its end.";
    protected const string AlreadyGroupedMessage = "This expense is already in a group.";
    protected const string ExpenseNotValidMessage = "Expense is not valid.";
    protected const string NothingChosenMessage = "Choose at least one expense.";

    protected sealed record Sum(string Currency, decimal Amount);

    protected sealed record Listed(
        string Id, string Name, string Note, string? From, string? To, int ExpenseCount, List<Sum> Totals);

    protected sealed record Member(
        string Id, decimal Amount, string Currency, string Date, string Merchant, string? GroupName);

    protected sealed record Details(
        string Id, string Name, string Note, string? From, string? To, List<Member> Expenses, List<Sum> Totals);

    protected static object Group(string name, string? note = null, string? from = null, string? to = null) =>
        new { name, note, from, to };

    protected static Task<IAPIResponse> AddGroupAsync(TestUser user, object body) =>
        user.Api.PostAsync("/api/groups", new() { DataObject = body });

    protected static async Task<string> AddGroupOkAsync(TestUser user, string name)
    {
        var response = await AddGroupAsync(user, Group(name));
        Assert.That(response.Status, Is.EqualTo(201), "Setup: adding the group must succeed. " + await response.TextAsync());

        return await IdAsync(response);
    }

    protected static Task<IAPIResponse> ChangeGroupAsync(TestUser user, string id, object body) =>
        user.Api.PutAsync($"/api/groups/{id}", new() { DataObject = body });

    protected static Task<IAPIResponse> DeleteGroupAsync(TestUser user, string id) =>
        user.Api.DeleteAsync($"/api/groups/{id}");

    protected static Task<IAPIResponse> GetGroupAsync(TestUser user, string id) =>
        user.Api.GetAsync($"/api/groups/{id}");

    protected static Task<IAPIResponse> PutInAsync(TestUser user, string groupId, params string[] expenseIds) =>
        user.Api.PostAsync($"/api/groups/{groupId}/expenses", new() { DataObject = new { expenseIds } });

    protected static async Task PutInOkAsync(TestUser user, string groupId, params string[] expenseIds)
    {
        var response = await PutInAsync(user, groupId, expenseIds);
        Assert.That(response.Status, Is.EqualTo(204), await response.TextAsync());
    }

    protected static Task<IAPIResponse> TakeOutAsync(TestUser user, string groupId, string expenseId) =>
        user.Api.DeleteAsync($"/api/groups/{groupId}/expenses/{expenseId}");

    protected static async Task<List<Listed>> GroupsAsync(TestUser user)
    {
        var response = await user.Api.GetAsync("/api/groups");

        return await ReadOkAsync<List<Listed>>(response);
    }

    protected static async Task<Details> GroupAsync(TestUser user, string id)
    {
        var json = await ReadOkAsync<JsonElement>(await GetGroupAsync(user, id));

        return new Details(
            json.GetProperty("id").GetString()!,
            json.GetProperty("name").GetString()!,
            json.GetProperty("note").GetString()!,
            json.GetProperty("from").GetString(),
            json.GetProperty("to").GetString(),
            [.. json.GetProperty("expenses").EnumerateArray().Select(e => new Member(
                e.GetProperty("id").GetString()!,
                e.GetProperty("amount").GetDecimal(),
                e.GetProperty("currency").GetString()!,
                e.GetProperty("date").GetString()!,
                e.GetProperty("merchant").GetString()!,
                GroupName(e)))],
            json.GetProperty("totals").Deserialize<List<Sum>>(JsonSerializerOptions.Web)!);
    }

    /// <summary>The name of the group of an expense, <c>null</c> when it has none.</summary>
    protected static async Task<string?> GroupOfAsync(TestUser user, string expenseId) =>
        GroupName(await ReadOkAsync<JsonElement>(await GetExpenseAsync(user, expenseId)));

    private static string? GroupName(JsonElement expense) =>
        expense.GetProperty("group") is { ValueKind: not JsonValueKind.Null } group
            ? group.GetProperty("name").GetString()
            : null;

    protected static async Task<T> ReadOkAsync<T>(IAPIResponse response)
    {
        Assert.That(response.Status, Is.EqualTo(200), await response.TextAsync());

        return JsonSerializer.Deserialize<T>(await response.TextAsync(), JsonSerializerOptions.Web)!;
    }

    /// <summary>A cash expense with a fixed date in the past.</summary>
    protected async Task<string> SpendAsync(
        TestUser user, decimal amount, string currency = "BAM", string date = PastDate,
        string category = "Food", string? merchant = null) =>
        await AddExpenseOkAsync(
            user, Body(await CategoryIdAsync(user, category), amount, currency, date, "Cash", merchant: merchant));

    protected Task<string> BingoAsync() => SpendAsync(Me, 35.58m, date: November(11), merchant: "Bingo");

    protected Task<string> PharmacyAsync() =>
        SpendAsync(Me, 25.00m, date: November(12), category: "Health", merchant: "Pharmacy");

    /// <summary>Asserts an answer with exactly this message under <c>expenseIds</c> and these rejected IDs.</summary>
    protected static async Task AssertNotAddedAsync(
        IAPIResponse response, int status, string message, params string[] rejected)
    {
        Assert.That(response.Status, Is.EqualTo(status), await response.TextAsync());
        Assert.That(await FieldErrorAsync(response, "expenseIds"), Is.EqualTo(message));
        using var json = JsonDocument.Parse(await response.TextAsync());
        Assert.That(
            json.RootElement.GetProperty("rejectedExpenseIds").EnumerateArray().Select(e => e.GetString()),
            Is.EquivalentTo(rejected));
    }

    /// <summary>The number of memberships of these expenses, read with SQL.</summary>
    protected static async Task<int> CountMembershipsAsync(params string[] expenseIds)
    {
        await using var db = await OpenDatabaseAsync();

        return await db.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM GroupExpenses WHERE ExpenseId IN @Ids",
            new { Ids = expenseIds.Select(Guid.Parse) });
    }
}
