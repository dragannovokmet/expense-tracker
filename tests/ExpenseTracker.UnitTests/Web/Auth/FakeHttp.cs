using System.Net;
using System.Text;

namespace ExpenseTracker.UnitTests.Web.Auth;

/// <summary>A server that answers with whatever the test says, so failures that are hard to cause for real can be tested.</summary>
internal sealed class FakeHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> respond) : HttpMessageHandler
{
    public List<HttpRequestMessage> Requests { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add(request);
        return respond(request);
    }

    /// <summary>Builds a new response for every request, because the code under test disposes each response it reads.</summary>
    public static FakeHandler Always(Func<HttpResponseMessage> response) => new(_ => Task.FromResult(response()));

    public static FakeHandler Throwing(Exception exception) => new(_ => throw exception);

    public static HttpResponseMessage Json(HttpStatusCode status, string body, string mediaType = "application/json") =>
        new(status) { Content = new StringContent(body, Encoding.UTF8, mediaType) };

    /// <summary>An answer with an encoding that does not exist. Reading it throws an InvalidOperationException, not a JsonException.</summary>
    public static HttpResponseMessage UnknownCharset(HttpStatusCode status, string body)
    {
        var response = Json(status, body);
        response.Content.Headers.ContentType!.CharSet = "bogus";
        return response;
    }

    public static HttpResponseMessage Empty(HttpStatusCode status) => new(status);

    public static HttpClient Client(HttpMessageHandler handler) =>
        new(handler) { BaseAddress = new Uri("http://localhost:5180") };

    /// <summary>What HttpClient throws when the server does not answer in time.</summary>
    public static TaskCanceledException Timeout() =>
        new("The request was canceled due to the configured HttpClient.Timeout.", new TimeoutException());

    public static HttpRequestException Unreachable() => new("Failed to fetch");
}
