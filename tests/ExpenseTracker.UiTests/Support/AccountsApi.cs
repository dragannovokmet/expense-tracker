using Microsoft.Playwright;

namespace ExpenseTracker.UiTests.Support;

/// <summary>
/// Sets up accounts and cards through the real API, with the request client of the browser context, so the data
/// belongs to the signed-in user of that context. Tests use it for what they need, and check the behavior under
/// test in the UI (CLAUDE.md, test rules).
/// </summary>
public sealed class AccountsApi(IAPIRequestContext api)
{
    // Invented numbers with correct check digits (test cases, "Account numbers used below").
    public const string UniCredit = "3380001234567863";
    public const string Intesa = "1540001234567810";
    public const string Sparkasse = "1990001234567814";
    public const string UnknownBank = "9990001234567842";
    public const string GermanIban = "DE89370400440532013000";

    /// <summary>A name no other test uses, so tests never meet each other's data.</summary>
    public static string UniqueName(string prefix = "Racun") => $"{prefix} {Guid.NewGuid():N}"[..Math.Min(prefix.Length + 9, 50)];

    public async Task<Guid> AddBankAccountAsync(string name, string number, string currency = "BAM", string? country = null, string? bankName = null)
    {
        var response = await api.PostAsync($"{TestSettings.ApiBaseUrl}/api/accounts", new()
        {
            DataObject = new { type = "Bank", name, currency, number, country, bankName },
        });
        return await ReadIdAsync(response, "account");
    }

    /// <summary>Renames a bank account (every field is sent again, as the API expects), through the API (setup of a test).</summary>
    public async Task RenameBankAccountAsync(Guid id, string name, string number, string currency = "BAM")
    {
        var response = await api.PutAsync($"{TestSettings.ApiBaseUrl}/api/accounts/{id}", new()
        {
            DataObject = new { type = "Bank", name, currency, number },
        });
        Assert.That(response.Status, Is.EqualTo(200), $"Setup: renaming the account through the API must succeed. {await response.TextAsync()}");
    }

    public async Task<Guid> AddOnlineAccountAsync(string name, string provider = "AirCash", string currency = "BAM")
    {
        var response = await api.PostAsync($"{TestSettings.ApiBaseUrl}/api/accounts", new()
        {
            DataObject = new { type = "Online", name, currency, provider },
        });
        return await ReadIdAsync(response, "account");
    }

    public async Task<Guid> AddCardAsync(Guid accountId, string name, string last4, string type = "Debit", bool isVirtual = false)
    {
        var response = await api.PostAsync($"{TestSettings.ApiBaseUrl}/api/accounts/{accountId}/cards", new()
        {
            DataObject = new { name, last4, type, isVirtual },
        });
        return await ReadIdAsync(response, "card");
    }

    public async Task ArchiveCardAsync(Guid cardId) =>
        await ExpectNoContentAsync(await api.PostAsync($"{TestSettings.ApiBaseUrl}/api/cards/{cardId}/archive"));

    public async Task RestoreCardAsync(Guid cardId) =>
        await ExpectNoContentAsync(await api.PostAsync($"{TestSettings.ApiBaseUrl}/api/cards/{cardId}/restore"));

    public async Task RestoreAccountAsync(Guid accountId) =>
        await ExpectNoContentAsync(await api.PostAsync($"{TestSettings.ApiBaseUrl}/api/accounts/{accountId}/restore"));

    public async Task ArchiveAccountAsync(Guid accountId) =>
        await ExpectNoContentAsync(await api.PostAsync($"{TestSettings.ApiBaseUrl}/api/accounts/{accountId}/archive"));

    /// <summary>The cards of an account as the API has them, to check what the UI saved (name, last4, type, virtual, archived).</summary>
    public async Task<IReadOnlyList<ApiCard>> CardsOfAsync(Guid accountId)
    {
        var response = await api.GetAsync($"{TestSettings.ApiBaseUrl}/api/accounts/{accountId}");
        Assert.That(response.Status, Is.EqualTo(200), "Check: the account must be readable through the API.");
        var json = await response.JsonAsync();
        return [.. json!.Value.GetProperty("cards").EnumerateArray().Select(card => new ApiCard(
            card.GetProperty("name").GetString()!,
            card.GetProperty("last4").GetString()!,
            card.GetProperty("type").GetString()!,
            card.GetProperty("isVirtual").GetBoolean(),
            card.GetProperty("isArchived").GetBoolean()))];
    }

    /// <summary>The accounts of the signed-in user as the API has them (all, archived too): the names.</summary>
    public async Task<IReadOnlyList<ApiAccount>> AccountsAsync()
    {
        var response = await api.GetAsync($"{TestSettings.ApiBaseUrl}/api/accounts?status=all");
        Assert.That(response.Status, Is.EqualTo(200), "Check: the account list must be readable through the API.");
        var json = await response.JsonAsync();
        return [.. json!.Value.EnumerateArray().Select(account => new ApiAccount(
            account.GetProperty("id").GetGuid(),
            account.GetProperty("name").GetString()!,
            account.GetProperty("type").GetString()!,
            account.GetProperty("currency").GetString()!,
            account.GetProperty("isArchived").GetBoolean()))];
    }

    /// <summary>One account with its full number, as the API stores it.</summary>
    public async Task<string?> NumberOfAsync(Guid accountId)
    {
        var response = await api.GetAsync($"{TestSettings.ApiBaseUrl}/api/accounts/{accountId}");
        Assert.That(response.Status, Is.EqualTo(200), "Check: the account must be readable through the API.");
        var json = await response.JsonAsync();
        var number = json!.Value.GetProperty("number");
        return number.ValueKind == System.Text.Json.JsonValueKind.Null ? null : number.GetString();
    }

    private static async Task<Guid> ReadIdAsync(IAPIResponse response, string what)
    {
        Assert.That(response.Status, Is.EqualTo(201), $"Setup: adding the {what} through the API must succeed. {await response.TextAsync()}");
        var json = await response.JsonAsync();
        return json!.Value.GetProperty("id").GetGuid();
    }

    private static Task ExpectNoContentAsync(IAPIResponse response)
    {
        Assert.That(response.Status, Is.EqualTo(204), "Setup: the request must succeed.");
        return Task.CompletedTask;
    }
}

public sealed record ApiCard(string Name, string Last4, string Type, bool IsVirtual, bool IsArchived);

public sealed record ApiAccount(Guid Id, string Name, string Type, string Currency, bool IsArchived);
