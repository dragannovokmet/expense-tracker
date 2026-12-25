using System.Text.Json;

using Microsoft.Playwright;

namespace ExpenseTracker.UiTests.Support;

/// <summary>One group as the API has it, for checking a result without the UI.</summary>
public sealed record GroupData(Guid Id, string Name, string Note, string? From, string? To, int ExpenseCount);

/// <summary>Sets up groups through the real API, for the signed-in user of the browser context.</summary>
public sealed class GroupsApi(IAPIRequestContext api)
{
    private static string Url(string path = "") => $"{TestSettings.ApiBaseUrl}/api/groups{path}";

    public async Task<Guid> AddAsync(string name, string? note = null, string? from = null, string? to = null)
    {
        var response = await api.PostAsync(Url(), new() { DataObject = new { name, note, from, to } });
        Assert.That(response.Status, Is.EqualTo(201), $"Setup: adding the group through the API must succeed. {await response.TextAsync()}");

        return (await response.JsonAsync())!.Value.GetProperty("id").GetGuid();
    }

    public async Task PutInAsync(Guid groupId, params Guid[] expenseIds)
    {
        var response = await api.PostAsync(Url($"/{groupId}/expenses"), new() { DataObject = new { expenseIds } });
        Assert.That(response.Status, Is.EqualTo(204), $"Setup: adding expenses to the group must succeed. {await response.TextAsync()}");
    }

    public async Task DeleteAsync(Guid id) =>
        Assert.That((await api.DeleteAsync(Url($"/{id}"))).Status, Is.EqualTo(204), "Setup: deleting the group must succeed.");

    public async Task<IReadOnlyList<GroupData>> ListAsync()
    {
        var response = await api.GetAsync(Url());
        Assert.That(response.Status, Is.EqualTo(200), "Check: the groups must be readable through the API.");

        return [.. (await response.JsonAsync())!.Value.EnumerateArray().Select(g => new GroupData(
            g.GetProperty("id").GetGuid(),
            g.GetProperty("name").GetString()!,
            g.GetProperty("note").GetString()!,
            g.GetProperty("from").GetString(),
            g.GetProperty("to").GetString(),
            g.GetProperty("expenseCount").GetInt32()))];
    }
}
