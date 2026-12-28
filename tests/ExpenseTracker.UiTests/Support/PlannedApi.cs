using System.Text.Json;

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

    /// <summary>
    /// Adds an item through the test-only endpoint, which also takes a past month. It checks almost nothing, so it is
    /// used only to set up what the real API refuses.
    /// </summary>
    public async Task<Guid> SeedAsync(
        string month, string description, decimal amount, Guid categoryId, string currency = "BAM", string? date = null)
    {
        var response = await api.PostAsync($"{TestSettings.ApiBaseUrl}/api/test/planned-expenses", new()
        {
            DataObject = new { month, description, amount, categoryId, currency, expectedDate = date },
        });
        Assert.That(response.Status, Is.EqualTo(201), $"Setup: seeding the planned item must succeed. {await response.TextAsync()}");

        return (await response.JsonAsync())!.Value.GetProperty("id").GetGuid();
    }

    /// <summary>Adds an item with any fields of the API (payment, account, card, note).</summary>
    public async Task<Guid> AddAsync(object item)
    {
        var response = await api.PostAsync(Url, new() { DataObject = item });
        Assert.That(response.Status, Is.EqualTo(201), $"Setup: adding the planned item must succeed. {await response.TextAsync()}");

        return (await response.JsonAsync())!.Value.GetProperty("id").GetGuid();
    }

    /// <summary>The items of a month as the API has them, to check what the page saved.</summary>
    public async Task<IReadOnlyList<JsonElement>> ItemsAsync(string month)
    {
        var response = await api.GetAsync($"{Url}?month={month}");
        Assert.That(response.Status, Is.EqualTo(200), "Check: the plan must be readable through the API.");

        return [.. (await response.JsonAsync())!.Value.GetProperty("items").EnumerateArray()];
    }

    public async Task DeleteAsync(Guid id)
    {
        var response = await api.DeleteAsync($"{Url}/{id}");
        Assert.That(response.Status, Is.EqualTo(204), $"Setup: deleting the item must succeed. {await response.TextAsync()}");
    }

    /// <summary>Pays the item in cash, with an expense of the day (<c>2026-12-10</c>), or of yesterday.</summary>
    public async Task PayAsync(Guid id, decimal amount, Guid categoryId, string currency = "BAM", string? day = null)
    {
        var date = $"{day ?? $"{DateTime.UtcNow.AddDays(-1):yyyy-MM-dd}"}T12:00";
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
