using System.Net;
using System.Net.Http.Json;

using ExpenseTracker.Web.Accounts;
using ExpenseTracker.Web.Expenses;

namespace ExpenseTracker.Web.Planned;

/// <summary>Calls the endpoints of planned expenses (/api/planned-expenses).</summary>
public sealed class PlannedApi(HttpClient http)
{
    public const string LoadFailedMessage = "Could not load the plan. Try again.";

    public const string LoadOneFailedMessage = "Could not load the planned item. Try again.";
    public const string NoLongerExistsMessage = "This planned item no longer exists.";

    /// <summary>The message of the API for a save with an old version (US-PLN-05/AC11).</summary>
    public const string ChangedMessage = "This item was changed in the meantime. Reload it.";

    public Task<SaveResult> AddAsync(PlannedRequest item) =>
        ApiCalls.ChangeAsync(() => http.PostAsJsonAsync("api/planned-expenses", item), NoLongerExistsMessage);

    public Task<SaveResult> ChangeAsync(Guid id, PlannedRequest item) =>
        ApiCalls.ChangeAsync(() => http.PutAsJsonAsync($"api/planned-expenses/{id}", item), NoLongerExistsMessage);

    /// <summary>Pays the item with a new expense (US-PLN-02).</summary>
    public Task<SaveResult> PayAsync(Guid id, ExpenseRequest expense) =>
        ApiCalls.ChangeAsync(() => http.PostAsJsonAsync($"api/planned-expenses/{id}/pay", expense), NoLongerExistsMessage);

    public Task<SaveResult> SkipAsync(Guid id) =>
        ApiCalls.ChangeAsync(() => http.PostAsync($"api/planned-expenses/{id}/skip", null), NoLongerExistsMessage);

    public Task<SaveResult> UndoSkipAsync(Guid id) =>
        ApiCalls.ChangeAsync(() => http.PostAsync($"api/planned-expenses/{id}/undo-skip", null), NoLongerExistsMessage);

    public Task<SaveResult> DeleteAsync(Guid id) =>
        ApiCalls.ChangeAsync(() => http.DeleteAsync($"api/planned-expenses/{id}"), NoLongerExistsMessage);

    /// <param name="month">The month whose plan is deleted.</param>
    /// <param name="itemIds">The items the user was asked about.</param>
    public Task<SaveResult> DeleteMonthAsync(DateOnly month, IReadOnlyList<Guid> itemIds) => ApiCalls.ChangeAsync(
        async () =>
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Delete, $"api/planned-expenses?month={PlanMonths.Text(month)}")
            {
                Content = JsonContent.Create(new DeleteMonthRequest(itemIds)),
            };

            return await http.SendAsync(request);
        },
        NoLongerExistsMessage);

    public Task<SaveResult> CopyAsync(CopyPlanRequest copy) =>
        ApiCalls.ChangeAsync(() => http.PostAsJsonAsync("api/planned-expenses/copy", copy), NoLongerExistsMessage);

    public async Task<PlannedItemResult> GetOneAsync(Guid id)
    {
        try
        {
            using var response = await http.GetAsync($"api/planned-expenses/{id}");

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return new PlannedItemResult(null, null, NotFound: true);
            }

            var details = response.IsSuccessStatusCode
                ? await response.Content.ReadFromJsonAsync<PlannedItemDetails>()
                : null;

            return details is null ? new PlannedItemResult(null, LoadOneFailedMessage) : new PlannedItemResult(details, null);
        }
        catch (Exception ex) when (ApiCalls.IsCommunicationFailure(ex))
        {
            return new PlannedItemResult(null, LoadOneFailedMessage);
        }
    }

    public async Task<PlanResult> GetAsync(DateOnly month)
    {
        try
        {
            using var response = await http.GetAsync($"api/planned-expenses?month={PlanMonths.Text(month)}");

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
