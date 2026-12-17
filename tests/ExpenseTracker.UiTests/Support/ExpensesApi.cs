using System.Text.Json;

using Microsoft.Playwright;

namespace ExpenseTracker.UiTests.Support;

/// <summary>One expense as the API has it, for checking a result without the UI.</summary>
public sealed record ExpenseData(
    Guid Id,
    decimal Amount,
    string Currency,
    string Date,
    Guid CategoryId,
    string PaymentMethod,
    Guid? AccountId,
    Guid? CardId,
    string? Merchant,
    string? Description,
    string? Note);

/// <summary>
/// Sets up expenses through the real API, with the request client of the browser context, so the data
/// belongs to the signed-in user of that context. It also reads them back, as an independent check of what
/// the form saved.
/// </summary>
public sealed class ExpensesApi(IAPIRequestContext api)
{
    /// <summary>
    /// Adds an expense and returns its id. Without a date it is dated yesterday at noon, which is in the past in the
    /// user's time zone whatever the time of the test run. <paramref name="date"/> is local time without an offset
    /// (<c>2026-11-30T23:59</c>), as the API expects it.
    /// </summary>
    public async Task<Guid> AddAsync(
        decimal amount,
        Guid categoryId,
        string currency = "BAM",
        string? date = null,
        string paymentMethod = "Card",
        Guid? accountId = null,
        Guid? cardId = null,
        string? merchant = null,
        string? description = null,
        string? note = null)
    {
        date ??= $"{DateTime.UtcNow.AddDays(-1):yyyy-MM-dd}T12:00";
        var response = await api.PostAsync($"{TestSettings.ApiBaseUrl}/api/expenses", new()
        {
            DataObject = new { amount, currency, date, categoryId, paymentMethod, accountId, cardId, merchant, description, note },
        });
        Assert.That(response.Status, Is.EqualTo(201), $"Setup: adding the expense through the API must succeed. {await response.TextAsync()}");
        var json = await response.JsonAsync();

        return json!.Value.GetProperty("id").GetGuid();
    }

    /// <summary>Adds the same expense many times with different amounts (1, 2, 3, ...), for tests of paging.</summary>
    public async Task AddManyAsync(int count, Guid categoryId, string currency = "BAM", Guid? accountId = null)
    {
        // One after another: the database is shared by the parallel tests and a burst of requests would only slow it down.
        for (var i = 1; i <= count; i++)
        {
            await AddAsync(i, categoryId, currency, accountId: accountId);
        }
    }

    public async Task<ExpenseData> GetAsync(Guid id)
    {
        var response = await api.GetAsync($"{TestSettings.ApiBaseUrl}/api/expenses/{id}");
        Assert.That(response.Status, Is.EqualTo(200), $"Check: the expense must be readable through the API. {await response.TextAsync()}");
        return Read((await response.JsonAsync())!.Value);
    }

    /// <summary>How the API answers a read of one expense (404 after a delete).</summary>
    public async Task<int> StatusOfAsync(Guid id) =>
        (await api.GetAsync($"{TestSettings.ApiBaseUrl}/api/expenses/{id}")).Status;

    /// <summary>All expenses of the signed-in user, newest first (the test's own user, so never the data of another test).</summary>
    public async Task<IReadOnlyList<ExpenseData>> ListAsync()
    {
        var response = await api.GetAsync($"{TestSettings.ApiBaseUrl}/api/expenses?pageSize=100");
        Assert.That(response.Status, Is.EqualTo(200), $"Check: the expense list must be readable through the API. {await response.TextAsync()}");
        var json = await response.JsonAsync();

        return [.. json!.Value.GetProperty("items").EnumerateArray().Select(Read)];
    }

    public async Task DeleteAsync(Guid id)
    {
        var response = await api.DeleteAsync($"{TestSettings.ApiBaseUrl}/api/expenses/{id}");
        Assert.That(response.Status, Is.EqualTo(204), "Setup: deleting the expense through the API must succeed.");
    }

    /// <summary>The amount of an expense changed through the API, so the version of the expense moves on (a second tab then holds an old one).</summary>
    public async Task ChangeAmountAsync(Guid id, decimal amount)
    {
        var current = await api.GetAsync($"{TestSettings.ApiBaseUrl}/api/expenses/{id}");
        var json = (await current.JsonAsync())!.Value;
        var response = await api.PutAsync($"{TestSettings.ApiBaseUrl}/api/expenses/{id}", new()
        {
            DataObject = new
            {
                amount,
                currency = json.GetProperty("currency").GetString(),
                date = json.GetProperty("date").GetString()![..16],
                categoryId = json.GetProperty("categoryId").GetGuid(),
                paymentMethod = json.GetProperty("paymentMethod").GetString(),
                version = json.GetProperty("version").GetString(),
            },
        });
        Assert.That(response.Status, Is.EqualTo(200), $"Setup: changing the expense through the API must succeed. {await response.TextAsync()}");
    }

    private static ExpenseData Read(JsonElement e) => new(
        e.GetProperty("id").GetGuid(),
        e.GetProperty("amount").GetDecimal(),
        e.GetProperty("currency").GetString()!,
        e.GetProperty("date").GetString()!,
        e.GetProperty("categoryId").GetGuid(),
        e.GetProperty("paymentMethod").GetString()!,
        ReadGuid(e, "accountId"),
        ReadGuid(e, "cardId"),
        Text(e, "merchant"),
        Text(e, "description"),
        Text(e, "note"));

    private static Guid? ReadGuid(JsonElement e, string name) =>
        e.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetGuid() : null;

    private static string? Text(JsonElement e, string name) =>
        e.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
