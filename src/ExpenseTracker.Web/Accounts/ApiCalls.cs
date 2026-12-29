using System.Net;
using System.Text.Json;

namespace ExpenseTracker.Web.Accounts;

/// <summary>What accounts and cards calls have in common: sending a change and turning every answer into a result.</summary>
internal static class ApiCalls
{
    public const string ServerUnreachableMessage = "Could not reach the server. Try again.";
    public const string UnexpectedErrorMessage = "Something went wrong. Try again.";
    public const string NotFoundMessage = "This item no longer exists. It may have been deleted.";

    // Only these keys are fields of the forms. Others ("request", "$.number") come from a body the API could not
    // read; no field can show them, so they get the general message.
    private static readonly HashSet<string> FormFields = new(
        ["type", "name", "currency", "number", "country", "bankName", "provider", "last4", "accountId", "color",
         "amount", "date", "categoryId", "paymentMethod", "cardId", "merchant", "description", "note", "version", "expectedDate", "itemIds",
         "from", "to", "period", "expenseIds"],
        StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Sends a request that changes something and reports how it went. A 401 has already been handled by
    /// <see cref="Auth.UnauthorizedHandler"/> (the user is sent to the sign-in page).
    /// <paramref name="notFoundMessage"/> is what a 404 says; each kind of item can name itself.
    /// </summary>
    public static async Task<SaveResult> ChangeAsync(
        Func<Task<HttpResponseMessage>> send, string notFoundMessage = NotFoundMessage)
    {
        try
        {
            using var response = await send();

            if (response.IsSuccessStatusCode)
            {
                return SaveResult.Success;
            }

            return response.StatusCode == HttpStatusCode.NotFound
                ? SaveResult.Failure(notFoundMessage)
                : await ReadFailureAsync(response);
        }
        catch (Exception ex) when (IsCommunicationFailure(ex))
        {
            return SaveResult.Failure(ServerUnreachableMessage);
        }
    }

    /// <summary>
    /// Failures of the exchange with the server, as the browser reports them: no connection
    /// (<see cref="HttpRequestException"/>), no answer in time (<see cref="TaskCanceledException"/>; nothing here is
    /// cancelled by the user, so this is the timeout), an answer that is not JSON (<see cref="JsonException"/>, for
    /// example the HTML page of a proxy in front of the API), or one with an encoding that does not exist
    /// (<see cref="InvalidOperationException"/>). The last type is a wide one, so use this only around sending a
    /// request and reading its answer: an error in the code of a page must stay visible. All API clients share this
    /// rule, so that no kind of failure is handled in one of them and missed in another.
    /// </summary>
    public static bool IsCommunicationFailure(Exception ex) =>
        ex is HttpRequestException or TaskCanceledException or JsonException or InvalidOperationException;

    // The API answers errors as ProblemDetails: field errors under "errors", a general message in "detail".
    private static async Task<SaveResult> ReadFailureAsync(HttpResponseMessage response)
    {
        try
        {
            using var json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
            var root = json.RootElement;

            // Valid JSON is not necessarily an object: "[1,2]" has no properties to read.
            if (root.ValueKind != JsonValueKind.Object)
            {
                return SaveResult.Failure(UnexpectedErrorMessage);
            }

            var fieldErrors = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
            {
                foreach (var field in errors.EnumerateObject())
                {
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

            var archivedId = root.TryGetProperty("archivedCategoryId", out var a)
                && a.ValueKind == JsonValueKind.String && a.TryGetGuid(out var guid) ? guid : (Guid?)null;

            // The expenses that cannot be added to a group (US-GRP-02/AC12).
            List<Guid>? rejectedIds = null;
            if (root.TryGetProperty("rejectedExpenseIds", out var r) && r.ValueKind == JsonValueKind.Array)
            {
                rejectedIds = [];
                foreach (var item in r.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.String && item.TryGetGuid(out var rejected))
                    {
                        rejectedIds.Add(rejected);
                    }
                }
            }

            return fieldErrors.Count > 0
                ? new SaveResult(false, fieldErrors, null, archivedId, rejectedIds)
                : SaveResult.Failure(detail ?? UnexpectedErrorMessage);
        }
        catch (JsonException)
        {
            return SaveResult.Failure(UnexpectedErrorMessage);
        }
    }
}
