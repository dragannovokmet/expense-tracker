using Microsoft.Playwright;

namespace ExpenseTracker.UiTests.Support;

/// <summary>One category as the API returns it, for setting up and for checking a result without the UI.</summary>
public sealed record CategoryData(Guid Id, string Name, string Color, bool IsArchived);

/// <summary>
/// Sets up categories through the real API, with the request client of the browser context, so the data
/// belongs to the signed-in user of that context.
/// </summary>
public sealed class CategoriesApi(IAPIRequestContext api)
{
    // The palette colors of the test cases (docs/test-cases/03-categories.md), written out here on purpose:
    // a test must not take its expected values from the code it tests.
    public const string Green = "#2E7D32";
    public const string Indigo = "#283593";

    /// <summary>The predefined categories in the order of the list, with their colors (TC-CAT-001).</summary>
    public static readonly (string Name, string Color)[] Predefined =
    [
        ("Bills", "#1565C0"),
        ("Clothing", "#6A1B9A"),
        ("Entertainment", "#AD1457"),
        ("Food", "#2E7D32"),
        ("Fuel", "#E65100"),
        ("Health", "#C62828"),
        ("Housing", "#6D4C41"),
        ("Travel", "#00796B"),
        ("Other", "#546E7A"),
    ];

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

    /// <summary>The categories of the signed-in user, <paramref name="status"/> being active, archived or all.</summary>
    public async Task<IReadOnlyList<CategoryData>> ListAsync(string status = "active")
    {
        var response = await api.GetAsync($"{TestSettings.ApiBaseUrl}/api/categories?status={status}");
        Assert.That(response.Status, Is.EqualTo(200), "Setup: listing the categories through the API must succeed.");
        var json = await response.JsonAsync();

        return [.. json!.Value.EnumerateArray().Select(c => new CategoryData(
            c.GetProperty("id").GetGuid(),
            c.GetProperty("name").GetString()!,
            c.GetProperty("color").GetString()!,
            c.GetProperty("isArchived").GetBoolean()))];
    }

    public async Task<CategoryData> FindAsync(string name) =>
        (await ListAsync("all")).Single(c => c.Name == name);

    /// <summary>Renames a category and sets its color, through the API (setup of a test).</summary>
    public async Task RenameAsync(Guid id, string name, string color)
    {
        var response = await api.PutAsync($"{TestSettings.ApiBaseUrl}/api/categories/{id}", new()
        {
            DataObject = new { name, color },
        });
        Assert.That(response.Status, Is.EqualTo(200), $"Setup: renaming the category through the API must succeed. {await response.TextAsync()}");
    }

    public async Task ArchiveAsync(Guid id)
    {
        var response = await api.PostAsync($"{TestSettings.ApiBaseUrl}/api/categories/{id}/archive");
        Assert.That(response.Status, Is.EqualTo(204), $"Setup: archiving the category through the API must succeed. {await response.TextAsync()}");
    }

    public async Task RestoreAsync(Guid id)
    {
        var response = await api.PostAsync($"{TestSettings.ApiBaseUrl}/api/categories/{id}/restore");
        Assert.That(response.Status, Is.EqualTo(204), $"Setup: restoring the category through the API must succeed. {await response.TextAsync()}");
    }

    /// <summary>Archives every active category except the ones named, so a test can start from a short list.</summary>
    public async Task ArchiveAllExceptAsync(params string[] keep)
    {
        foreach (var category in await ListAsync())
        {
            if (!keep.Contains(category.Name))
            {
                await ArchiveAsync(category.Id);
            }
        }
    }
}
