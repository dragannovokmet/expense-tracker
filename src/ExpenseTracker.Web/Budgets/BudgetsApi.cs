using System.Globalization;
using System.Net.Http.Json;

using ExpenseTracker.Web.Accounts;

namespace ExpenseTracker.Web.Budgets;

/// <summary>Calls the budget endpoints of the API (/api/budgets).</summary>
public sealed class BudgetsApi(HttpClient http)
{
    public const string LoadFailedMessage = "Could not load the budget. Try again.";

    public async Task<BudgetResult> GetAsync(DateOnly month)
    {
        try
        {
            using var response = await http.GetAsync($"api/budgets?month={Text(month)}");

            // A 401 has already been handled by UnauthorizedHandler (the user is sent to the sign-in page).
            if (!response.IsSuccessStatusCode)
            {
                return new BudgetResult(null, LoadFailedMessage);
            }

            var budget = await response.Content.ReadFromJsonAsync<BudgetResponse>();

            return budget is null ? new BudgetResult(null, LoadFailedMessage) : new BudgetResult(budget, null);
        }
        catch (Exception ex) when (ApiCalls.IsCommunicationFailure(ex))
        {
            return new BudgetResult(null, LoadFailedMessage);
        }
    }

    public Task<SaveResult> SetAsync(DateOnly month, Guid? categoryId, decimal amount) =>
        ApiCalls.ChangeAsync(() =>
            http.PutAsJsonAsync("api/budgets", new BudgetRequest(Text(month), categoryId, amount)));

    public Task<SaveResult> RemoveAsync(DateOnly month, Guid? categoryId) =>
        ApiCalls.ChangeAsync(() => http.DeleteAsync(
            $"api/budgets?month={Text(month)}" + (categoryId is null ? string.Empty : $"&categoryId={categoryId}")));

    private static string Text(DateOnly month) => month.ToString("yyyy-MM", CultureInfo.InvariantCulture);
}
