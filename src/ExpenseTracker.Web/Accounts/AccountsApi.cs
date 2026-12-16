using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace ExpenseTracker.Web.Accounts;

/// <summary>Calls the account and card endpoints of the API (/api/accounts, /api/cards).</summary>
public sealed class AccountsApi(HttpClient http)
{
    public const string LoadFailedMessage = "Could not load the accounts. Try again.";
    public const string LoadAccountFailedMessage = "Could not load the account. Try again.";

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
        catch (Exception ex) when (ApiCalls.IsCommunicationFailure(ex))
        {
            return AccountListResult.Failure(LoadFailedMessage);
        }
    }

    public async Task<AccountDetailsResult> GetAsync(Guid id)
    {
        try
        {
            using var response = await http.GetAsync($"api/accounts/{id}");

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return new AccountDetailsResult(null, null, NotFound: true);
            }

            if (!response.IsSuccessStatusCode)
            {
                return new AccountDetailsResult(null, LoadAccountFailedMessage);
            }

            var account = await response.Content.ReadFromJsonAsync<AccountDetails>();

            return account is null ? new AccountDetailsResult(null, LoadAccountFailedMessage) : new AccountDetailsResult(account, null);
        }
        catch (Exception ex) when (ApiCalls.IsCommunicationFailure(ex))
        {
            return new AccountDetailsResult(null, LoadAccountFailedMessage);
        }
    }

    public Task<SaveResult> AddAsync(AccountRequest account) =>
        ApiCalls.ChangeAsync(() => http.PostAsJsonAsync("api/accounts", account));

    public Task<SaveResult> ChangeAsync(Guid id, AccountRequest account) =>
        ApiCalls.ChangeAsync(() => http.PutAsJsonAsync($"api/accounts/{id}", account));

    public Task<SaveResult> ArchiveAsync(Guid id) =>
        ApiCalls.ChangeAsync(() => http.PostAsync($"api/accounts/{id}/archive", null));

    public Task<SaveResult> RestoreAsync(Guid id) =>
        ApiCalls.ChangeAsync(() => http.PostAsync($"api/accounts/{id}/restore", null));

    public Task<SaveResult> DeleteAsync(Guid id) =>
        ApiCalls.ChangeAsync(() => http.DeleteAsync($"api/accounts/{id}"));

    public Task<SaveResult> AddCardAsync(Guid accountId, CardRequest card) =>
        ApiCalls.ChangeAsync(() => http.PostAsJsonAsync($"api/accounts/{accountId}/cards", card));

    public Task<SaveResult> ChangeCardAsync(Guid cardId, CardRequest card) =>
        ApiCalls.ChangeAsync(() => http.PutAsJsonAsync($"api/cards/{cardId}", card));

    public Task<SaveResult> ArchiveCardAsync(Guid cardId) =>
        ApiCalls.ChangeAsync(() => http.PostAsync($"api/cards/{cardId}/archive", null));

    public Task<SaveResult> RestoreCardAsync(Guid cardId) =>
        ApiCalls.ChangeAsync(() => http.PostAsync($"api/cards/{cardId}/restore", null));

    public Task<SaveResult> DeleteCardAsync(Guid cardId) =>
        ApiCalls.ChangeAsync(() => http.DeleteAsync($"api/cards/{cardId}"));

    /// <summary>Active cards of active accounts: the ones that can be chosen for a new expense (US-ACC-03/AC13). Empty when they cannot be loaded.</summary>
    public async Task<CardListResult> CardsForNewExpenseAsync()
    {
        try
        {
            using var response = await http.GetAsync("api/cards/for-new-expense");

            var cards = response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<List<CardDetails>>() : null;

            return cards is null ? new CardListResult([], false) : new CardListResult(cards, true);
        }
        catch (Exception ex) when (ApiCalls.IsCommunicationFailure(ex))
        {
            return new CardListResult([], false);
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
        catch (Exception ex) when (ApiCalls.IsCommunicationFailure(ex))
        {
            return [];
        }
    }
}
