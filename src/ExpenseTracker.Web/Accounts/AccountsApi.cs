using System.Net.Http.Json;
using System.Text.Json;

namespace ExpenseTracker.Web.Accounts;

/// <summary>An account in the list. The number is reduced to its last 4 digits by the API (US-ACC-04/AC16).</summary>
public sealed record AccountSummary(
    Guid Id,
    string Type,
    string Name,
    string Currency,
    string? Country,
    string? BankName,
    string? Provider,
    string? NumberLast4,
    bool IsArchived);

/// <summary>Which accounts the list asks for. The values are what the API accepts in <c>?status=</c>.</summary>
public enum AccountStatusFilter
{
    Active,
    Archived,
    All,
}

/// <summary>The outcome of loading the account list: the accounts, or a message the page can show.</summary>
public sealed record AccountListResult(IReadOnlyList<AccountSummary> Accounts, string? Error)
{
    public bool Succeeded => Error is null;

    public static AccountListResult Failure(string message) => new([], message);
}

/// <summary>
/// An account as the form sends it. <c>Type</c> is <c>Bank</c> or <c>Online</c>; <c>Currency</c> is the ISO code.
/// Fields that do not belong to the type are left <c>null</c>, because the API rejects them.
/// </summary>
public sealed record AccountRequest(
    string Type,
    string Name,
    string Currency,
    string? Number,
    string? Country,
    string? BankName,
    string? Provider);

/// <summary>The outcome of saving an account: done, or messages for single fields and for the whole form.</summary>
/// <param name="FieldErrors">Messages by field name, as the API names them ("name", "number", "country"...).</param>
public sealed record AccountSaveResult(bool Succeeded, IReadOnlyDictionary<string, string> FieldErrors, string? Message)
{
    public static AccountSaveResult Success { get; } = new(true, new Dictionary<string, string>(), null);

    public static AccountSaveResult Failure(string message) => new(false, new Dictionary<string, string>(), message);
}

/// <summary>Calls the account endpoints of the API (/api/accounts).</summary>
public sealed class AccountsApi(HttpClient http)
{
    public const string LoadFailedMessage = "Could not load the accounts. Try again.";
    public const string ServerUnreachableMessage = "Could not reach the server. Try again.";
    private const string UnexpectedErrorMessage = "Something went wrong. Try again.";

    private static readonly HashSet<string> FormFields =
        new(["type", "name", "currency", "number", "country", "bankName", "provider"], StringComparer.OrdinalIgnoreCase);

    public async Task<AccountSaveResult> AddAsync(AccountRequest account)
    {
        try
        {
            using var response = await http.PostAsJsonAsync("api/accounts", account);

            return response.IsSuccessStatusCode ? AccountSaveResult.Success : await ReadFailureAsync(response);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            return AccountSaveResult.Failure(ServerUnreachableMessage);
        }
    }

    /// <summary>Bank names the user typed before, to offer them again. Empty when they cannot be loaded.</summary>
    public Task<IReadOnlyList<string>> OwnBanksAsync() => ListOfNamesAsync("api/accounts/banks");

    /// <summary>Providers the user typed before. Empty when they cannot be loaded.</summary>
    public Task<IReadOnlyList<string>> OwnProvidersAsync() => ListOfNamesAsync("api/accounts/providers");

    // Suggestions are a convenience: without them the user can still type the name, so a failure is not shown.
    private async Task<IReadOnlyList<string>> ListOfNamesAsync(string path)
    {
        try
        {
            using var response = await http.GetAsync(path);

            return response.IsSuccessStatusCode
                ? await response.Content.ReadFromJsonAsync<List<string>>() ?? []
                : [];
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            return [];
        }
    }

    // The API answers errors as ProblemDetails: field errors under "errors", a general message in "detail".
    private static async Task<AccountSaveResult> ReadFailureAsync(HttpResponseMessage response)
    {
        try
        {
            using var json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
            var root = json.RootElement;

            if (root.ValueKind != JsonValueKind.Object)
            {
                return AccountSaveResult.Failure(UnexpectedErrorMessage);
            }

            var fieldErrors = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
            {
                foreach (var field in errors.EnumerateObject())
                {
                    // Only fields of the form can show a message next to them. Other keys come from a body the API
                    // could not read, so they get the general message below.
                    if (FormFields.Contains(field.Name)
                        && field.Value.ValueKind == JsonValueKind.Array && field.Value.GetArrayLength() > 0
                        && field.Value[0].ValueKind == JsonValueKind.String
                        && field.Value[0].GetString() is { } message)
                    {
                        fieldErrors[field.Name] = message;
                    }
                }
            }

            var detail = root.TryGetProperty("detail", out var d) && d.ValueKind == JsonValueKind.String ? d.GetString() : null;

            return fieldErrors.Count > 0
                ? new AccountSaveResult(false, fieldErrors, null)
                : AccountSaveResult.Failure(detail ?? UnexpectedErrorMessage);
        }
        catch (JsonException)
        {
            return AccountSaveResult.Failure(UnexpectedErrorMessage);
        }
    }

    public async Task<AccountListResult> ListAsync(AccountStatusFilter status)
    {
        var query = status.ToString().ToLowerInvariant();

        try
        {
            using var response = await http.GetAsync($"api/accounts?status={query}");

            // A 401 has already been handled by UnauthorizedHandler (the user is sent to the sign-in page).
            if (!response.IsSuccessStatusCode)
            {
                return AccountListResult.Failure(LoadFailedMessage);
            }

            var accounts = await response.Content.ReadFromJsonAsync<List<AccountSummary>>();

            return accounts is null ? AccountListResult.Failure(LoadFailedMessage) : new AccountListResult(accounts, null);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            // No answer, no answer in time, or an answer that is not JSON (for example the page of a proxy).
            return AccountListResult.Failure(LoadFailedMessage);
        }
    }
}
