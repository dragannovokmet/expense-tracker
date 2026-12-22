using System.Text.Json;

using Microsoft.Playwright;

namespace ExpenseTracker.UiTests.Support;

/// <summary>
/// Sets up budgets through the real API, with the request client of the browser context, and reads them back as an
/// independent check of what the page saved. Months are written as <c>2026-10</c>.
/// </summary>
public sealed class BudgetsApi(IAPIRequestContext api)
{
    /// <summary>Sets the budget from the month on; without a category it is the overall budget.</summary>
    public async Task SetAsync(string month, decimal amount, Guid? categoryId = null)
    {
        var response = await api.PutAsync($"{TestSettings.ApiBaseUrl}/api/budgets", new()
        {
            DataObject = new { month, categoryId = categoryId?.ToString(), amount },
        });
        Assert.That(response.Status, Is.EqualTo(200), $"Setup: setting the budget through the API must succeed. {await response.TextAsync()}");
    }

    /// <summary>Removes the overall budget from the month on.</summary>
    public async Task RemoveAsync(string month)
    {
        var response = await api.DeleteAsync($"{TestSettings.ApiBaseUrl}/api/budgets?month={month}");
        Assert.That(response.Status, Is.EqualTo(204), $"Setup: removing the budget through the API must succeed. {await response.TextAsync()}");
    }

    /// <summary>The overall budget of the month, or the one of the category; <c>null</c> without a budget.</summary>
    public async Task<decimal?> AmountOfAsync(string month, Guid? categoryId = null)
    {
        var response = await api.GetAsync($"{TestSettings.ApiBaseUrl}/api/budgets?month={month}");
        Assert.That(response.Status, Is.EqualTo(200), $"Check: the budget must be readable through the API. {await response.TextAsync()}");
        var json = (await response.JsonAsync())!.Value;

        var line = categoryId is null
            ? json.GetProperty("overall")
            : json.GetProperty("categories").EnumerateArray()
                .FirstOrDefault(c => c.GetProperty("id").GetGuid() == categoryId);

        return line.ValueKind == JsonValueKind.Object
            && line.GetProperty("amount") is { ValueKind: JsonValueKind.Number } amount ? amount.GetDecimal() : null;
    }
}
