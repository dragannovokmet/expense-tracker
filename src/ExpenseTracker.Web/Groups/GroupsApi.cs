using System.Net;
using System.Net.Http.Json;

using ExpenseTracker.Web.Accounts;

namespace ExpenseTracker.Web.Groups;

/// <summary>Calls the group endpoints of the API (/api/groups).</summary>
public sealed class GroupsApi(HttpClient http)
{
    public const string LoadFailedMessage = "Could not load the groups. Try again.";
    public const string LoadOneFailedMessage = "Could not load the group. Try again.";
    public const string NoLongerExistsMessage = "This group no longer exists.";

    /// <summary>The answer for removing an expense that is not in the group any more (US-GRP-02/AC20).</summary>
    public const string NotInGroupMessage = "This expense is no longer in this group.";

    public async Task<GroupListResult> ListAsync()
    {
        try
        {
            using var response = await http.GetAsync("api/groups");

            // A 401 has already been handled by UnauthorizedHandler (the user is sent to the sign-in page).
            var groups = response.IsSuccessStatusCode
                ? await response.Content.ReadFromJsonAsync<List<GroupSummary>>()
                : null;

            return groups is null ? new([], LoadFailedMessage) : new(groups, null);
        }
        catch (Exception ex) when (ApiCalls.IsCommunicationFailure(ex))
        {
            return new([], LoadFailedMessage);
        }
    }

    public async Task<GroupResult> GetAsync(Guid id)
    {
        try
        {
            using var response = await http.GetAsync($"api/groups/{id}");

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return new(null, null, NotFound: true);
            }

            var group = response.IsSuccessStatusCode
                ? await response.Content.ReadFromJsonAsync<GroupDetails>()
                : null;

            return group is null ? new(null, LoadOneFailedMessage) : new(group, null);
        }
        catch (Exception ex) when (ApiCalls.IsCommunicationFailure(ex))
        {
            return new(null, LoadOneFailedMessage);
        }
    }

    /// <summary>
    /// Adds a group. When it worked, the ID says which page to show (US-GRP-01/AC21). It is <c>null</c> when the
    /// answer does not name the group: the group is saved all the same.
    /// </summary>
    public async Task<(SaveResult Result, Guid? Id)> AddAsync(GroupRequest group)
    {
        Guid? id = null;
        var result = await ApiCalls.ChangeAsync(async () =>
        {
            var response = await http.PostAsJsonAsync("api/groups", group);
            if (response.IsSuccessStatusCode)
            {
                id = await ReadIdAsync(response);
            }

            return response;
        });

        return (result, id);
    }

    // An answer that cannot be read must not become "Could not reach the server": the user would save again and be
    // told that the name is taken.
    private static async Task<Guid?> ReadIdAsync(HttpResponseMessage response)
    {
        try
        {
            var added = await response.Content.ReadFromJsonAsync<GroupSummary>();

            return added is null || added.Id == Guid.Empty ? null : added.Id;
        }
        catch (Exception ex) when (ApiCalls.IsCommunicationFailure(ex))
        {
            return null;
        }
    }

    public Task<SaveResult> ChangeAsync(Guid id, GroupRequest group) =>
        ApiCalls.ChangeAsync(() => http.PutAsJsonAsync($"api/groups/{id}", group), NoLongerExistsMessage);

    public Task<SaveResult> DeleteAsync(Guid id) =>
        ApiCalls.ChangeAsync(() => http.DeleteAsync($"api/groups/{id}"), NoLongerExistsMessage);

    public Task<SaveResult> AddExpensesAsync(Guid id, IReadOnlyCollection<Guid> expenseIds) =>
        ApiCalls.ChangeAsync(
            () => http.PostAsJsonAsync($"api/groups/{id}/expenses", new { expenseIds }), NoLongerExistsMessage);

    /// <summary>
    /// A 404 means that the expense is not in the group, or that the group is gone; the page reads the group again
    /// to tell which.
    /// </summary>
    public Task<SaveResult> RemoveExpenseAsync(Guid id, Guid expenseId) =>
        ApiCalls.ChangeAsync(() => http.DeleteAsync($"api/groups/{id}/expenses/{expenseId}"), NotInGroupMessage);
}
