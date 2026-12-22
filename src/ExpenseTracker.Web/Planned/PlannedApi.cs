using System.Globalization;
using System.Net.Http.Json;

using ExpenseTracker.Web.Accounts;

namespace ExpenseTracker.Web.Planned;

/// <summary>Calls the endpoints of planned expenses (/api/planned-expenses).</summary>
public sealed class PlannedApi(HttpClient http)
{
    public const string LoadFailedMessage = "Could not load the plan. Try again.";

    public async Task<PlanResult> GetAsync(DateOnly month)
    {
        try
        {
            var text = month.ToString("yyyy-MM", CultureInfo.InvariantCulture);
            using var response = await http.GetAsync($"api/planned-expenses?month={text}");

            // A 401 has already been handled by UnauthorizedHandler (the user is sent to the sign-in page).
            if (!response.IsSuccessStatusCode)
            {
                return new PlanResult(null, LoadFailedMessage);
            }

            var plan = await response.Content.ReadFromJsonAsync<PlanResponse>();

            return plan is null ? new PlanResult(null, LoadFailedMessage) : new PlanResult(plan, null);
        }
        catch (Exception ex) when (ApiCalls.IsCommunicationFailure(ex))
        {
            return new PlanResult(null, LoadFailedMessage);
        }
    }
}
