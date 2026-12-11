using System.Text.Json;

using Dapper;

using Microsoft.Playwright;

namespace ExpenseTracker.ApiTests.Accounts;

/// <summary>
/// Base for the account API tests. Every test has its own signed-in user (<see cref="Me"/>), so tests never
/// share accounts. The account numbers are the synthetic ones of the test cases (docs/test-cases/02-accounts.md).
/// </summary>
[Parallelizable(ParallelScope.Children)]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public abstract class AccountApiTestBase : ApiTestBase
{
    // Domestic (BBAN) and IBAN forms; the check digits were computed outside the app.
    protected const string UcDomestic = "3380001234567863";
    protected const string UcIban = "BA393380001234567863";
    protected const string InDomestic = "1540001234567810";
    protected const string InIban = "BA391540001234567810";
    protected const string SpDomestic = "1990001234567814";
    protected const string SpIban = "BA391990001234567814";
    protected const string UnkDomestic = "9990001234567842";
    protected const string UnkIban = "BA399990001234567842";
    protected const string GermanIban = "DE89370400440532013000";
    protected const string BritishIban = "GB82WEST12345698765432";

    protected sealed record TestUser(IAPIRequestContext Api, string Email);

    /// <summary>The user of the test, signed in.</summary>
    protected TestUser Me { get; private set; } = null!;

    [SetUp]
    public async Task SignInTestUser()
    {
        Me = await NewUserAsync();
    }

    /// <summary>A further user with a client of their own, for tests about two users.</summary>
    protected async Task<TestUser> NewUserAsync()
    {
        var api = await NewContextAsync();
        var email = UniqueEmail();
        await RegisterUserAsync(api, email);

        return new TestUser(api, email);
    }

    protected static string UniqueName(string prefix = "Account") => $"{prefix} {Guid.NewGuid().ToString("N")[..8]}";

    /// <summary>A bank account request body.</summary>
    protected static object Bank(
        string name, string number, string currency = "BAM", string? country = null, string? bankName = null) =>
        new { type = "Bank", name, currency, number, country, bankName };

    /// <summary>An online account request body.</summary>
    protected static object Online(string name, string provider = "PayPal", string currency = "EUR") =>
        new { type = "Online", name, currency, provider };

    protected static Task<IAPIResponse> AddAsync(TestUser user, object body) =>
        user.Api.PostAsync("/api/accounts", new() { DataObject = body });

    protected static Task<IAPIResponse> ChangeAsync(TestUser user, string id, object body) =>
        user.Api.PutAsync($"/api/accounts/{id}", new() { DataObject = body });

    protected static Task<IAPIResponse> GetAccountAsync(TestUser user, string id) =>
        user.Api.GetAsync($"/api/accounts/{id}");

    protected static Task<IAPIResponse> PostActionAsync(TestUser user, string id, string action) =>
        user.Api.PostAsync($"/api/accounts/{id}/{action}");

    /// <summary>Adds an account as the setup of a test, checks that it worked and returns its ID.</summary>
    protected static async Task<string> AddOkAsync(TestUser user, object body)
    {
        var response = await AddAsync(user, body);
        Assert.That(response.Status, Is.EqualTo(201), "Setup: adding the account must succeed. " + await response.TextAsync());

        return await IdAsync(response);
    }

    protected static async Task<string> IdAsync(IAPIResponse response) =>
        (await ReadAsync(response, json => json.GetProperty("id").GetString()))!;

    /// <summary>Reads a property of a JSON object answer, for example <c>bankName</c>; <c>null</c> when it is null.</summary>
    protected static async Task<string?> PropertyAsync(IAPIResponse response, string name) =>
        await ReadAsync(response, json => json.GetProperty(name) is { ValueKind: not JsonValueKind.Null } value ? value.GetString() : null);

    /// <summary>The names or values of a JSON array of strings.</summary>
    protected static async Task<List<string>> StringsAsync(IAPIResponse response) =>
        await ReadAsync(response, json => json.EnumerateArray().Select(e => e.GetString()!).ToList());

    /// <summary>One property of every object in a JSON array.</summary>
    protected static async Task<List<string?>> PropertiesAsync(IAPIResponse response, string name) =>
        await ReadAsync(response, json => json.EnumerateArray()
            .Select(e => e.GetProperty(name) is { ValueKind: not JsonValueKind.Null } value ? value.GetString() : null)
            .ToList());

    private static async Task<T> ReadAsync<T>(IAPIResponse response, Func<JsonElement, T> read)
    {
        using var json = JsonDocument.Parse(await response.TextAsync());
        return read(json.RootElement);
    }

    /// <summary>The number of accounts of the user in the database.</summary>
    protected static async Task<int> CountAccountsAsync(TestUser user)
    {
        await using var db = await OpenDatabaseAsync();

        return await db.QuerySingleAsync<int>(
            """
            SELECT COUNT(*) FROM Accounts a JOIN AspNetUsers u ON u.Id = a.UserId
            WHERE u.NormalizedEmail = UPPER(@Email)
            """, new { user.Email });
    }

    /// <summary>The stored columns of one account, read with SQL.</summary>
    protected static async Task<StoredAccount?> StoredAsync(string id)
    {
        await using var db = await OpenDatabaseAsync();

        return await db.QuerySingleOrDefaultAsync<StoredAccount>(
            """
            SELECT Id, Type, Name, Currency, Number, Country, BankCode, BankName, Provider, IsArchived
            FROM Accounts WHERE Id = @id
            """, new { id });
    }

    protected sealed record StoredAccount(
        Guid Id, string Type, string Name, string Currency, string? Number, string? Country,
        string? BankCode, string? BankName, string? Provider, bool IsArchived);

    /// <summary>A card request body. A <c>null</c> type is not sent as a value, so the API chooses Debit.</summary>
    protected static object Card(string name, string last4, string? type = null, bool isVirtual = false, string? accountId = null) =>
        new { name, last4, type, isVirtual, accountId };

    protected static Task<IAPIResponse> AddCardAsync(TestUser user, string accountId, object body) =>
        user.Api.PostAsync($"/api/accounts/{accountId}/cards", new() { DataObject = body });

    protected static Task<IAPIResponse> ChangeCardAsync(TestUser user, string cardId, object body) =>
        user.Api.PutAsync($"/api/cards/{cardId}", new() { DataObject = body });

    protected static Task<IAPIResponse> CardActionAsync(TestUser user, string cardId, string action) =>
        user.Api.PostAsync($"/api/cards/{cardId}/{action}");

    /// <summary>Adds a card as the setup of a test, checks that it worked and returns its ID.</summary>
    protected static async Task<string> AddCardOkAsync(TestUser user, string accountId, object body)
    {
        var response = await AddCardAsync(user, accountId, body);
        Assert.That(response.Status, Is.EqualTo(201), "Setup: adding the card must succeed. " + await response.TextAsync());

        return await IdAsync(response);
    }

    /// <summary>One property of every card in the <c>cards</c> array of an account's details, as text.</summary>
    protected static async Task<List<string?>> CardPropertiesAsync(IAPIResponse details, string name)
    {
        using var json = JsonDocument.Parse(await details.TextAsync());

        return [.. json.RootElement.GetProperty("cards").EnumerateArray().Select(e => e.GetProperty(name).ToString())];
    }

    /// <summary>The stored columns of one card, read with SQL.</summary>
    protected static async Task<StoredCard?> StoredCardAsync(string id)
    {
        await using var db = await OpenDatabaseAsync();

        return await db.QuerySingleOrDefaultAsync<StoredCard>(
            "SELECT Id, AccountId, Name, Last4, Type, IsVirtual, IsArchived FROM Cards WHERE Id = @id", new { id });
    }

    /// <summary>The number of cards of one account in the database.</summary>
    protected static async Task<int> CountCardsAsync(string accountId)
    {
        await using var db = await OpenDatabaseAsync();

        return await db.QuerySingleAsync<int>("SELECT COUNT(*) FROM Cards WHERE AccountId = @accountId", new { accountId });
    }

    protected sealed record StoredCard(
        Guid Id, Guid AccountId, string Name, string Last4, string Type, bool IsVirtual, bool IsArchived);
}
