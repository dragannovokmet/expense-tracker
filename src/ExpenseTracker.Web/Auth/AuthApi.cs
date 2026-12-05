using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace ExpenseTracker.Web.Auth;

/// <summary>The outcome of a registration or sign-in request, in a form the pages can show.</summary>
/// <param name="Succeeded">True when the API accepted the request.</param>
/// <param name="FieldErrors">Messages for single fields, by field name ("email", "password").</param>
/// <param name="Message">A message for the whole form, for example "Invalid email or password."</param>
public sealed record AuthResult(bool Succeeded, IReadOnlyDictionary<string, string> FieldErrors, string? Message)
{
    public static AuthResult Success { get; } = new(true, new Dictionary<string, string>(), null);

    public static AuthResult Failure(string message) => new(false, new Dictionary<string, string>(), message);
}

/// <summary>Calls the authentication endpoints of the API (/api/auth/*).</summary>
public sealed class AuthApi(HttpClient http)
{
    public const string ServerUnreachableMessage = "Could not reach the server. Try again.";
    private const string UnexpectedErrorMessage = "Something went wrong. Try again.";

    public async Task<AuthResult> RegisterAsync(string email, string password) =>
        await SendCredentialsAsync("api/auth/register", email, password);

    public async Task<AuthResult> SignInAsync(string email, string password) =>
        await SendCredentialsAsync("api/auth/login", email, password);

    /// <summary>The email of the signed-in user, or <c>null</c> when there is no valid session.</summary>
    public async Task<string?> GetCurrentUserEmailAsync()
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "api/auth/me");
            request.Options.Set(UnauthorizedHandler.HandledByCaller, true);
            using var response = await http.SendAsync(request);

            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            var user = await response.Content.ReadFromJsonAsync<CurrentUser>();
            return user?.Email;
        }
        catch (Exception ex) when (IsCommunicationFailure(ex))
        {
            // No answer, no answer in time, or an answer that is not what the API sends: nobody is signed in as far
            // as this browser can tell. The state provider keeps the answer, so an exception here would be kept too.
            return null;
        }
    }

    /// <summary>
    /// Ends the session. Returns <c>true</c> when the session is gone: the server ended it (204), or it was already
    /// gone (401, for example it was ended in another tab, TC-AUTH-035). Returns <c>false</c> when the server did not
    /// confirm it. The cookie is HttpOnly and stays in the browser, so the user would be signed in again after a
    /// reload, and must not be told they are signed out (TC-AUTH-037).
    /// </summary>
    public async Task<bool> SignOutAsync()
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "api/auth/logout");
            request.Options.Set(UnauthorizedHandler.HandledByCaller, true);
            using var response = await http.SendAsync(request);

            return response.IsSuccessStatusCode || response.StatusCode == HttpStatusCode.Unauthorized;
        }
        catch (Exception ex) when (IsCommunicationFailure(ex))
        {
            return false;
        }
    }

    private async Task<AuthResult> SendCredentialsAsync(string path, string email, string password)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, path)
            {
                Content = JsonContent.Create(new { email, password }),
            };
            // A 401 here is "wrong credentials", shown on the form, not an expired session.
            request.Options.Set(UnauthorizedHandler.HandledByCaller, true);

            using var response = await http.SendAsync(request);

            return response.IsSuccessStatusCode ? AuthResult.Success : await ReadFailureAsync(response);
        }
        catch (Exception ex) when (IsCommunicationFailure(ex))
        {
            return AuthResult.Failure(ServerUnreachableMessage);
        }
    }

    // The API answers errors as ProblemDetails: field errors under "errors", a general message in "detail".
    private static async Task<AuthResult> ReadFailureAsync(HttpResponseMessage response)
    {
        try
        {
            using var json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
            var root = json.RootElement;

            // Valid JSON is not necessarily an object: "[1,2]" or "\"text\"" have no properties to read.
            if (root.ValueKind != JsonValueKind.Object)
            {
                return AuthResult.Failure(UnexpectedErrorMessage);
            }

            // Names are compared without case: ASP.NET reports "Email" for a property and "email" for a rule.
            var fieldErrors = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
            {
                foreach (var field in errors.EnumerateObject())
                {
                    // Only these are fields of the forms. Others ("request", "$.email") come from a body the API
                    // could not read; no field can show them, so they get the general message below.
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

            return fieldErrors.Count > 0
                ? new AuthResult(false, fieldErrors, null)
                : AuthResult.Failure(detail ?? UnexpectedErrorMessage);
        }
        catch (JsonException)
        {
            return AuthResult.Failure(UnexpectedErrorMessage);
        }
    }

    /// <summary>
    /// Failures of the exchange with the server, as the browser reports them: no connection
    /// (<see cref="HttpRequestException"/>), no answer in time (<see cref="TaskCanceledException"/>; nothing here is
    /// cancelled by the user, so this is the timeout), or an answer that is not JSON (<see cref="JsonException"/>,
    /// for example the HTML page of a proxy in front of the API).
    /// </summary>
    private static bool IsCommunicationFailure(Exception ex) =>
        ex is HttpRequestException or TaskCanceledException or JsonException;

    private static readonly HashSet<string> FormFields = new(["email", "password"], StringComparer.OrdinalIgnoreCase);

    private sealed record CurrentUser(string Email);
}
