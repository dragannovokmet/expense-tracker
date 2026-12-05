using System.Net;
using System.Net.Http.Json;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace ExpenseTracker.IntegrationTests.TestSupport;

/// <summary>
/// The test-only endpoints (/api/test/*) must exist in the Test environment and nowhere else.
/// A test-only endpoint that reached production would be an open door, so this is checked for every other environment.
/// </summary>
public sealed class TestEndpointsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string ThrowPath = "/api/test/throw";

    // Equivalence partitions of the environment: Production, Development (the two real ones) and Test.
    [Theory]
    [InlineData("Production")]
    [InlineData("Development")]
    public async Task Test_endpoints_do_not_exist_outside_the_Test_environment(string environment)
    {
        await using var app = factory.WithWebHostBuilder(builder => builder.UseEnvironment(environment));
        using var client = CreateHttpsClient(app);
        await SignInNewUserAsync(client);

        // Signed in, so a 401 cannot explain the answer: the path itself must be missing.
        using var response = await client.GetAsync(ThrowPath, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // Positive control for the test above: in Test the same request reaches the endpoint.
    // ApiTests/TestSupport/ErrorHandlingTests checks the same answer on the running API over HTTP. The overlap is
    // intended: this one proves the 404 tests above fail for the right reason, that one proves the real hosting.
    [Fact]
    public async Task Test_endpoint_failure_returns_a_500_problem_details_without_internal_details()
    {
        await using var app = factory.WithWebHostBuilder(builder => builder.UseEnvironment("Test"));
        using var client = CreateHttpsClient(app);
        await SignInNewUserAsync(client);

        using var response = await client.GetAsync(ThrowPath, TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("\"status\":500", body);
        Assert.DoesNotContain("secret-detail", body);
        Assert.DoesNotContain("InvalidOperationException", body);
        Assert.DoesNotContain(" at ExpenseTracker", body);
    }

    [Fact]
    public async Task Test_endpoint_requires_a_session()
    {
        await using var app = factory.WithWebHostBuilder(builder => builder.UseEnvironment("Test"));
        using var client = CreateHttpsClient(app);

        using var response = await client.GetAsync(ThrowPath, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // Production sets the session cookie as Secure, so the browser-like client sends it only over HTTPS.
    // Without this the "signed in" client in Production would be anonymous and the 404 check would prove nothing.
    private static HttpClient CreateHttpsClient(WebApplicationFactory<Program> app) =>
        app.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    private static async Task SignInNewUserAsync(HttpClient client)
    {
        using var response = await client.PostAsJsonAsync(
            "/api/auth/register", new { email = ApiFactory.UniqueEmail(), password = "Lozinka123" },
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }
}
