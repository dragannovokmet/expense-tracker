using Microsoft.Playwright;

namespace ExpenseTracker.UiTests.Support;

/// <summary>
/// Sets up planned expenses through the real API, with the request client of the browser context. Months are written
/// as <c>2090-12</c>; the API accepts new items only in the current and in future months of its own clock.
/// </summary>
public sealed class PlannedApi(IAPIRequestContext api)
{
    private static readonly string Url = $"{TestSettings.ApiBaseUrl}/api/planned-expenses";

    public async Task<Guid> AddAsync(
        string month, string description, decimal amount, Guid categoryId, string currency = "BAM", string? date = null)
    {
        var response = await api.PostAsync(Url, new()
        {
            DataObject = new { month, description, amount, categoryId, currency, expectedDate = date },
        });
        Assert.That(response.Status, Is.EqualTo(201), $"Setup: adding the planned item must succeed. {await response.TextAsync()}");

        return (await response.JsonAsync())!.Value.GetProperty("id").GetGuid();
    }

    /// <summary>Pays the item in cash, with an expense dated yesterday.</summary>
    public async Task PayAsync(Guid id, decimal amount, Guid categoryId, string currency = "BAM")
    {
        var date = $"{DateTime.UtcNow.AddDays(-1):yyyy-MM-dd}T12:00";
        var response = await api.PostAsync($"{Url}/{id}/pay", new()
        {
            DataObject = new { amount, currency, date, categoryId, paymentMethod = "Cash" },
        });
        Assert.That(response.Status, Is.EqualTo(201), $"Setup: paying the item must succeed. {await response.TextAsync()}");
    }

    public Task SkipAsync(Guid id) => PostAsync($"{Url}/{id}/skip");

    public Task UndoSkipAsync(Guid id) => PostAsync($"{Url}/{id}/undo-skip");

    private async Task PostAsync(string url)
    {
        var response = await api.PostAsync(url);
        Assert.That(response.Status, Is.EqualTo(204), $"Setup: the request must succeed. {await response.TextAsync()}");
    }
}
