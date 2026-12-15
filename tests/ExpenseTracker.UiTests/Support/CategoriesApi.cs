using Microsoft.Playwright;

namespace ExpenseTracker.UiTests.Support;

/// <summary>
/// Sets up categories through the real API, with the request client of the browser context, so the data
/// belongs to the signed-in user of that context.
/// </summary>
public sealed class CategoriesApi(IAPIRequestContext api)
{
    /// <summary>A name no other test uses, so tests never meet each other's data.</summary>
    public static string UniqueName(string prefix = "Kategorija") => $"{prefix} {Guid.NewGuid():N}"[..Math.Min(prefix.Length + 9, 30)];

    public async Task<Guid> AddAsync(string name, string? color = null)
    {
        var response = await api.PostAsync($"{TestSettings.ApiBaseUrl}/api/categories", new()
        {
            DataObject = new { name, color },
        });
        Assert.That(response.Status, Is.EqualTo(201), $"Setup: adding the category through the API must succeed. {await response.TextAsync()}");
        var json = await response.JsonAsync();

        return json!.Value.GetProperty("id").GetGuid();
    }
}
