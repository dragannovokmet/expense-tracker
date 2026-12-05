using System.Net.Http.Json;

using Microsoft.AspNetCore.Hosting;

namespace ExpenseTracker.IntegrationTests.Auth;

/// <summary>
/// The web app depends on the session cookie being HttpOnly: the page cannot read or delete it, so only the server
/// can end a session (US-AUTH-03/AC4). Secure keeps it off unencrypted connections in production (US-AUTH-02/AC10).
/// The Secure rule depends on the environment, so it can only be checked in-process.
/// </summary>
public sealed class SessionCookieTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    // Copied from the requirements, not taken from the production code.
    private const string CookieName = "expense_tracker_session";

    // TC-AUTH-038, equivalence partitioning of the environment and of the request that signs the user in.
    // Production is the control for Secure; Development on http://localhost is the one exception.
    [Theory]
    [InlineData("Production", "login", true)]
    [InlineData("Production", "register", true)]
    [InlineData("Development", "login", false)]
    [InlineData("Development", "register", false)]
    public async Task Session_cookie_is_HttpOnly_and_SameSite_Lax_and_Secure_in_production(
        string environment, string request, bool expectSecure)
    {
        await using var app = factory.WithWebHostBuilder(builder => builder.UseEnvironment(environment));
        using var client = app.CreateClient();
        var user = await factory.CreateUserAsync();
        var email = request == "register" ? ApiFactory.UniqueEmail() : user.Email!;

        using var response = request == "register"
            ? await client.PostAsJsonAsync("/api/auth/register", new { email, password = "Lozinka123" }, TestContext.Current.CancellationToken)
            : await ApiFactory.SignInAsync(client, email, "Lozinka123");

        Assert.True(response.IsSuccessStatusCode, $"Setup: the {request} must succeed, was {(int)response.StatusCode}.");
        var attributes = SessionCookieAttributes(response);
        Assert.Contains("httponly", attributes);
        Assert.Contains("samesite=lax", attributes);
        Assert.Equal(expectSecure, attributes.Contains("secure"));
    }

    /// <summary>The attributes of the session cookie in <c>Set-Cookie</c>, lower-case, without the value.</summary>
    private static HashSet<string> SessionCookieAttributes(HttpResponseMessage response)
    {
        var header = Assert.Single(
            response.Headers.GetValues("Set-Cookie"),
            value => value.StartsWith(CookieName + "=", StringComparison.Ordinal));

        return header.Split(';').Skip(1).Select(part => part.Trim().ToLowerInvariant()).ToHashSet();
    }
}
