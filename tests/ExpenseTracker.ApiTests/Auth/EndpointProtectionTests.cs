using System.Text.Json;
using System.Text.RegularExpressions;

using Microsoft.Playwright;

namespace ExpenseTracker.ApiTests.Auth;

/// <summary>
/// TC-AUTH-028: every API endpoint requires a session. The list of endpoints is read from the
/// OpenAPI description of the running API, so a new endpoint is checked without changing this test.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed partial class EndpointProtectionTests : ApiTestBase
{
    /// <summary>The only endpoints that may be called without a session (US-AUTH-04/AC2).</summary>
    private static readonly HashSet<string> PublicEndpoints =
    [
        "POST /api/auth/register",
        "POST /api/auth/login",
        // The health check is not in the OpenAPI description today; this keeps the test correct if it is added.
        "GET /health",
    ];

    /// <summary>
    /// Test-only endpoints that fail on purpose. They must still require a session, but with a session they
    /// answer 500 by design, so they are exempt from the "must not fail" check only.
    /// </summary>
    private static readonly HashSet<string> EndpointsThatFailOnPurpose = ["GET /api/test/throw"];

    /// <summary>
    /// The keys of an OpenAPI path item that are HTTP operations. Other keys ("parameters", "summary",
    /// "description", "servers") describe the path and are not endpoints.
    /// </summary>
    private static readonly HashSet<string> HttpMethods =
        ["get", "put", "post", "delete", "options", "head", "patch", "trace"];

    [Test]
    public async Task Every_endpoint_requires_a_session()
    {
        var endpoints = await ReadEndpointsAsync();
        Assert.That(endpoints, Is.Not.Empty, "The OpenAPI description lists no endpoints.");

        var protectedEndpoints = endpoints.Where(e => !PublicEndpoints.Contains($"{e.Method} {e.Path}")).ToList();

        foreach (var (method, template) in protectedEndpoints)
        {
            // A path with parameters ("/api/accounts/{id}") gets an ID that does not exist.
            var path = PathParameter().Replace(template, _ => Guid.NewGuid().ToString());
            var hasParameter = path != template;

            // Positive control: with a valid session the endpoint does not answer 401.
            // Each call gets a fresh signed-in client, because the endpoint may be sign-out itself.
            var signedIn = await NewContextAsync();
            await RegisterUserAsync(signedIn, UniqueEmail());
            var withSession = await SendAsync(signedIn, method, path);

            var withoutSession = await SendAsync(await NewContextAsync(), method, path);

            Assert.Multiple(() =>
            {
                Assert.That(withSession.Status, Is.Not.EqualTo(401), $"{method} {path} with a session");

                // The ID does not exist, so an endpoint that got past authentication answers 404.
                if (hasParameter)
                {
                    Assert.That(withSession.Status, Is.EqualTo(404), $"{method} {path} with a session and an unknown ID");
                }

                // A server error is not a clean control: the request must get past authentication
                // and be answered by the endpoint itself (for example with 200 or 400 for an empty body).
                if (!EndpointsThatFailOnPurpose.Contains($"{method} {path}"))
                {
                    Assert.That(withSession.Status, Is.LessThan(500), $"{method} {path} with a session must not fail");
                }

                Assert.That(withoutSession.Status, Is.EqualTo(401), $"{method} {path} without a session");
            });
        }
    }

    /// <summary>A parameter in an OpenAPI path, for example <c>{id}</c>.</summary>
    [GeneratedRegex(@"\{[^}]+\}")]
    private static partial Regex PathParameter();

    private async Task<List<(string Method, string Path)>> ReadEndpointsAsync()
    {
        var response = await Api.GetAsync("/openapi/v1.json");
        Assert.That(response.Status, Is.EqualTo(200), "The OpenAPI description must be available in the Test environment.");

        using var json = JsonDocument.Parse(await response.TextAsync());
        var endpoints = json.RootElement.GetProperty("paths").EnumerateObject()
            .SelectMany(path => path.Value.EnumerateObject()
                .Where(operation => HttpMethods.Contains(operation.Name))
                .Select(operation => (operation.Name.ToUpperInvariant(), path.Name)))
            .ToList();

        return endpoints;
    }

    private static Task<IAPIResponse> SendAsync(IAPIRequestContext api, string method, string path) =>
        api.FetchAsync(path, new() { Method = method, DataObject = method is "POST" or "PUT" or "PATCH" ? new { } : null });
}
