using System.Net.Http.Json;
using System.Text.Json;

namespace ExpenseTracker.SampleData;

/// <summary>
/// Calls the public API as one signed-in user. The session cookie is kept by the <see cref="HttpClient"/>.
/// The data goes through every rule of the app, so it can never be in a state that a user could not reach.
/// </summary>
public sealed class ApiClient(HttpClient http)
{
    public async Task RegisterAsync(string email, string password) =>
        await SendAsync(HttpMethod.Post, "api/auth/register", new { email, password });

    public async Task<IReadOnlyDictionary<string, Guid>> CategoriesAsync() =>
        (await SendAsync(HttpMethod.Get, "api/categories")).EnumerateArray()
            .ToDictionary(c => c.GetProperty("name").GetString()!, c => c.GetProperty("id").GetGuid());

    /// <summary>Adds a record and returns its ID.</summary>
    public async Task<Guid> AddAsync(string path, object body) =>
        (await SendAsync(HttpMethod.Post, path, body)).GetProperty("id").GetGuid();

    public async Task PostAsync(string path, object? body = null) => await SendAsync(HttpMethod.Post, path, body);

    public async Task PutAsync(string path, object body) => await SendAsync(HttpMethod.Put, path, body);

    private async Task<JsonElement> SendAsync(HttpMethod method, string path, object? body = null)
    {
        using var request = new HttpRequestMessage(method, path);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        using var response = await http.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
        {
            throw new SampleDataException($"{method} {path} answered {(int)response.StatusCode}. {text}");
        }

        return text.Length == 0 ? default : JsonDocument.Parse(text).RootElement;
    }
}

/// <summary>The data could not be created; the message is for the person who started the tool.</summary>
public sealed class SampleDataException(string message) : Exception(message);