using System.Text.Json;

using Dapper;

using ExpenseTracker.ApiTests.Expenses;

using Microsoft.Playwright;

namespace ExpenseTracker.ApiTests.Budgets;

/// <summary>
/// Base for the budget API tests. The API takes the month from the request and saves past months without a
/// question, so the tests use fixed months of 2026 and need no controlled clock.
/// </summary>
public abstract class BudgetApiTestBase : ExpenseApiTestBase
{
    // Copied from US-BUD-01 and US-EXP-01, not read from the code.
    protected const string CategoryNotValidMessage = "Category is not valid.";
    protected const string CategoryArchivedMessage = "This category is archived.";

    protected sealed record Summary(
        decimal? Amount, decimal Spent, decimal? Remaining, decimal? UsedPercent, string? State);

    protected sealed record CategoryLine(
        string Id, string Name, string Color, bool IsArchived,
        decimal? Amount, decimal Spent, decimal? Remaining, decimal? UsedPercent, string? State);

    protected sealed record Sum(string Currency, decimal Amount);

    protected sealed record Change(string? CategoryId, string Month, decimal? Amount);

    protected sealed record BudgetData(
        string Month, Summary Overall, List<CategoryLine> Categories, List<Sum> NotIncluded, List<Change> Changes)
    {
        public CategoryLine this[string name] => Categories.Single(c => c.Name == name);

        public List<string> Names => [.. Categories.Select(c => c.Name)];
    }

    protected static Task<IAPIResponse> GetRawAsync(TestUser user, string query) =>
        user.Api.GetAsync("/api/budgets" + (query.Length == 0 ? string.Empty : "?" + query));

    /// <summary>The budget of a month such as <c>2026-10</c>; the answer must be 200.</summary>
    protected static async Task<BudgetData> BudgetAsync(TestUser user, string month)
    {
        var response = await GetRawAsync(user, "month=" + month);
        Assert.That(response.Status, Is.EqualTo(200), await response.TextAsync());

        return JsonSerializer.Deserialize<BudgetData>(await response.TextAsync(), JsonSerializerOptions.Web)!;
    }

    protected static Task<IAPIResponse> SetAsync(TestUser user, string? month, decimal? amount, string? categoryId = null) =>
        user.Api.PutAsync("/api/budgets", new() { DataObject = new { month, categoryId, amount } });

    /// <summary>Sets a budget and checks that it worked.</summary>
    protected static async Task SetOkAsync(TestUser user, string month, decimal amount, string? categoryId = null)
    {
        var response = await SetAsync(user, month, amount, categoryId);
        Assert.That(response.Status, Is.EqualTo(200), await response.TextAsync());
    }

    protected static Task<IAPIResponse> RemoveAsync(TestUser user, string query) =>
        user.Api.DeleteAsync("/api/budgets" + (query.Length == 0 ? string.Empty : "?" + query));

    /// <summary>Removes a budget and checks that it worked.</summary>
    protected static async Task RemoveOkAsync(TestUser user, string month, string? categoryId = null)
    {
        var response = await RemoveAsync(user, "month=" + month + (categoryId is null ? "" : "&categoryId=" + categoryId));
        Assert.That(response.Status, Is.EqualTo(204), await response.TextAsync());
    }

    /// <summary>The overall amount of each month, in the order of the months.</summary>
    protected static async Task<List<decimal?>> OverallAsync(TestUser user, params string[] months)
    {
        var amounts = new List<decimal?>();
        foreach (var month in months)
        {
            amounts.Add((await BudgetAsync(user, month)).Overall.Amount);
        }

        return amounts;
    }

    protected static async Task<string> NewCategoryAsync(TestUser user, string name)
    {
        var response = await user.Api.PostAsync("/api/categories", new() { DataObject = new { name } });
        Assert.That(response.Status, Is.EqualTo(201), await response.TextAsync());

        return await IdAsync(response);
    }

    /// <summary>A cash expense of the category at noon of the day, for example <c>2026-10-15</c>.</summary>
    protected static Task<string> SpendAsync(
        TestUser user, string categoryId, decimal amount, string day = "2026-10-15", string currency = "BAM") =>
        AddExpenseOkAsync(user, Body(categoryId, amount, currency, day + "T12:00", "Cash"));

    /// <summary>The stored amounts of the user's budget rows, read with SQL.</summary>
    protected static async Task<List<decimal?>> StoredAmountsAsync(TestUser user)
    {
        await using var db = await OpenDatabaseAsync();

        return [.. await db.QueryAsync<decimal?>(
            """
            SELECT b.Amount FROM Budgets b JOIN AspNetUsers u ON u.Id = b.UserId
            WHERE u.NormalizedEmail = UPPER(@Email) ORDER BY b.Month
            """, new { user.Email })];
    }
}
