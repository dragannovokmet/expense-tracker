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

/// <summary>Calls the account endpoints of the API (/api/accounts).</summary>
public sealed class AccountsApi(HttpClient http)
{
    public const string LoadFailedMessage = "Could not load the accounts. Try again.";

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
