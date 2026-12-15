using System.Net.Http.Json;

using ExpenseTracker.Web.Accounts;

namespace ExpenseTracker.Web.Categories;

/// <summary>Calls the category endpoints of the API (/api/categories).</summary>
public sealed class CategoriesApi(HttpClient http)
{
    public async Task<CategoryListResult> ListAsync(CategoryStatusFilter status)
    {
        var query = status.ToString().ToLowerInvariant();

        try
        {
            using var response = await http.GetAsync($"api/categories?status={query}");

            // A 401 has already been handled by UnauthorizedHandler (the user is sent to the sign-in page).
            if (!response.IsSuccessStatusCode)
            {
                return CategoryListResult.Failure(CategoryMessages.LoadFailed);
            }

            var categories = await response.Content.ReadFromJsonAsync<List<CategorySummary>>();

            return categories is null
                ? CategoryListResult.Failure(CategoryMessages.LoadFailed)
                : new CategoryListResult(categories, null);
        }
        catch (Exception ex) when (ApiCalls.IsCommunicationFailure(ex))
        {
            return CategoryListResult.Failure(CategoryMessages.LoadFailed);
        }
    }

    /// <summary>
    /// One category. The API has no endpoint for a single category, so it is found in the list of all of them:
    /// a category that does not exist, was deleted or belongs to another user is simply not in it.
    /// </summary>
    public async Task<CategoryResult> GetAsync(Guid id)
    {
        var all = await ListAsync(CategoryStatusFilter.All);

        if (!all.Succeeded)
        {
            return new CategoryResult(null, CategoryMessages.LoadOneFailed);
        }

        return all.Categories.FirstOrDefault(c => c.Id == id) is { } category
            ? new CategoryResult(category, null)
            : new CategoryResult(null, null, NotFound: true);
    }

    public Task<SaveResult> AddAsync(CategoryRequest category) =>
        ApiCalls.ChangeAsync(() => http.PostAsJsonAsync("api/categories", category));

    public Task<SaveResult> ChangeAsync(Guid id, CategoryRequest category) =>
        ApiCalls.ChangeAsync(() => http.PutAsJsonAsync($"api/categories/{id}", category));

    public Task<SaveResult> ArchiveAsync(Guid id) =>
        ApiCalls.ChangeAsync(() => http.PostAsync($"api/categories/{id}/archive", null));

    public Task<SaveResult> RestoreAsync(Guid id) =>
        ApiCalls.ChangeAsync(() => http.PostAsync($"api/categories/{id}/restore", null));

    public Task<SaveResult> DeleteAsync(Guid id) =>
        ApiCalls.ChangeAsync(() => http.DeleteAsync($"api/categories/{id}"));
}
