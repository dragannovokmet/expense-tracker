using System.Net;
using System.Net.Http.Json;

using ExpenseTracker.Web.Accounts;

namespace ExpenseTracker.Web.Expenses;

/// <summary>Calls the expense endpoints of the API (/api/expenses).</summary>
public sealed class ExpensesApi(HttpClient http)
{
    public const string LoadOneFailedMessage = "Could not load the expense. Try again.";

    /// <summary>The answer for a change or a delete of an expense that was deleted in the meantime (US-EXP-03/AC7).</summary>
    public const string NoLongerExistsMessage = "This expense no longer exists.";

    /// <summary>The message of the API for a save with an old version (US-EXP-03/AC6).</summary>
    public const string ChangedMessage = "This expense was changed in the meantime. Reload it.";

    public async Task<ExpenseResult> GetAsync(Guid id)
    {
        try
        {
            using var response = await http.GetAsync($"api/expenses/{id}");

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return new ExpenseResult(null, null, NotFound: true);
            }

            if (!response.IsSuccessStatusCode)
            {
                return new ExpenseResult(null, LoadOneFailedMessage);
            }

            var expense = await response.Content.ReadFromJsonAsync<ExpenseDetails>();

            return expense is null ? new ExpenseResult(null, LoadOneFailedMessage) : new ExpenseResult(expense, null);
        }
        catch (Exception ex) when (ApiCalls.IsCommunicationFailure(ex))
        {
            return new ExpenseResult(null, LoadOneFailedMessage);
        }
    }

    public Task<SaveResult> AddAsync(ExpenseRequest expense) =>
        ApiCalls.ChangeAsync(() => http.PostAsJsonAsync("api/expenses", expense), NoLongerExistsMessage);

    public Task<SaveResult> ChangeAsync(Guid id, ExpenseRequest expense) =>
        ApiCalls.ChangeAsync(() => http.PutAsJsonAsync($"api/expenses/{id}", expense), NoLongerExistsMessage);

    public Task<SaveResult> DeleteAsync(Guid id) =>
        ApiCalls.ChangeAsync(() => http.DeleteAsync($"api/expenses/{id}"), NoLongerExistsMessage);
}
