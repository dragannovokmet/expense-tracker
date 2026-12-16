using Microsoft.Playwright;

namespace ExpenseTracker.UiTests.Support;

/// <summary>
/// Sets up expenses through the real API, with the request client of the browser context, so the data
/// belongs to the signed-in user of that context.
/// </summary>
public sealed class ExpensesApi(IAPIRequestContext api)
{
    /// <summary>
    /// Adds a card expense in KM dated yesterday at noon, which is in the past in the user's time zone whatever the
    /// time of the test run. Returns its id.
    /// </summary>
    public async Task<Guid> AddAsync(decimal amount, Guid categoryId)
    {
        var yesterday = DateTime.UtcNow.AddDays(-1);
        var response = await api.PostAsync($"{TestSettings.ApiBaseUrl}/api/expenses", new()
        {
            DataObject = new
            {
                amount,
                currency = "BAM",
                date = $"{yesterday:yyyy-MM-dd}T12:00",
                categoryId,
                paymentMethod = "Card",
            },
        });
        Assert.That(response.Status, Is.EqualTo(201), $"Setup: adding the expense through the API must succeed. {await response.TextAsync()}");
        var json = await response.JsonAsync();

        return json!.Value.GetProperty("id").GetGuid();
    }
}
