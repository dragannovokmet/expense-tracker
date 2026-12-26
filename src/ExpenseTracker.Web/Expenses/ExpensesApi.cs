using System.Globalization;
using System.Net;
using System.Net.Http.Json;

using ExpenseTracker.Web.Accounts;

namespace ExpenseTracker.Web.Expenses;

/// <summary>Calls the expense endpoints of the API (/api/expenses).</summary>
public sealed class ExpensesApi(HttpClient http)
{
    public const string LoadFailedMessage = "Could not load the expenses. Try again.";
    public const string LoadOneFailedMessage = "Could not load the expense. Try again.";

    public const string ExportFailedMessage = "Could not export the expenses. Try again.";

    /// <summary>The answer for a change or a delete of an expense that was deleted in the meantime (US-EXP-03/AC7).</summary>
    public const string NoLongerExistsMessage = "This expense no longer exists.";

    /// <summary>The message of the API for a save with an old version (US-EXP-03/AC6).</summary>
    public const string ChangedMessage = "This expense was changed in the meantime. Reload it.";

    /// <summary><paramref name="withoutGroup"/> leaves only the expenses that can be added to a group.</summary>
    public async Task<ExpenseListResult> ListAsync(ExpenseListQuery query, bool withoutGroup = false)
    {
        try
        {
            using var response = await http.GetAsync(
                $"api/expenses?{BuildFilters(query)}&{BuildPage(query)}{(withoutGroup ? "&noGroup=true" : null)}");

            // A 401 has already been handled by UnauthorizedHandler (the user is sent to the sign-in page).
            if (!response.IsSuccessStatusCode)
            {
                return new ExpenseListResult(null, LoadFailedMessage);
            }

            var list = await response.Content.ReadFromJsonAsync<ExpenseListResponse>();

            return list is null ? new ExpenseListResult(null, LoadFailedMessage) : new ExpenseListResult(list, null);
        }
        catch (Exception ex) when (ApiCalls.IsCommunicationFailure(ex))
        {
            return new ExpenseListResult(null, LoadFailedMessage);
        }
    }

    /// <summary>
    /// The CSV file of all expenses that match the filters, search and sorting of the list (US-CSV-01). The server
    /// names the file, so an answer without a name is a failure.
    /// </summary>
    public async Task<ExpenseExportResult> ExportAsync(ExpenseListQuery query)
    {
        var failed = new ExpenseExportResult(null, null, ExportFailedMessage);
        try
        {
            using var response = await http.GetAsync($"api/expenses/export?{BuildFilters(query)}");

            if (!response.IsSuccessStatusCode)
            {
                return failed;
            }

            // The API is on another origin: the header is readable because CORS exposes it.
            var fileName = response.Content.Headers.ContentDisposition?.FileName?.Trim('"');

            return string.IsNullOrEmpty(fileName)
                ? failed
                : new ExpenseExportResult(await response.Content.ReadAsByteArrayAsync(), fileName, null);
        }
        catch (Exception ex) when (ApiCalls.IsCommunicationFailure(ex))
        {
            return failed;
        }
    }

    private static string BuildPage(ExpenseListQuery query) => string.Create(
        CultureInfo.InvariantCulture, $"page={query.Page}&pageSize={query.PageSize}");

    // The parameters of the list as the API names them (US-EXP-04 notes). Values that are texts are escaped.
    private static string BuildFilters(ExpenseListQuery query)
    {
        var parts = new List<string>();

        void Add(string name, string value) => parts.Add($"{name}={Uri.EscapeDataString(value)}");

        if (query.From is { } from)
        {
            Add("from", from.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        }

        if (query.To is { } to)
        {
            Add("to", to.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        }

        foreach (var id in query.CategoryIds)
        {
            Add("categoryId", id.ToString());
        }

        foreach (var method in query.PaymentMethods)
        {
            Add("paymentMethod", method);
        }

        foreach (var id in query.AccountIds)
        {
            Add("accountId", id.ToString());
        }

        if (query.NoAccount)
        {
            Add("noAccount", "true");
        }

        if (query.MinAmount is { } min)
        {
            Add("minAmount", min.ToString(CultureInfo.InvariantCulture));
        }

        if (query.MaxAmount is { } max)
        {
            Add("maxAmount", max.ToString(CultureInfo.InvariantCulture));
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            Add("search", query.Search.Trim());
        }

        Add("sort", query.Sort);
        Add("direction", query.Direction);

        return string.Join('&', parts);
    }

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
