using System.Text.RegularExpressions;

using Microsoft.Playwright;

namespace ExpenseTracker.UiTests.Support;

/// <summary>
/// Base class for UI tests. Every test gets its own browser context (no shared state) and creates its own
/// user through the API, so tests can run in parallel. The trace of a test is kept only when the test fails.
/// </summary>
public abstract partial class UiTestBase : PageTest
{
    protected const string Password = "Lozinka123";

    public override BrowserNewContextOptions ContextOptions() => new() { BaseURL = TestSettings.WebBaseUrl };

    [SetUp]
    public async Task StartTrace() =>
        await Context.Tracing.StartAsync(new() { Screenshots = true, Snapshots = true });

    [TearDown]
    public async Task StopTrace()
    {
        var failed = TestContext.CurrentContext.Result.Outcome.Status == NUnit.Framework.Interfaces.TestStatus.Failed;
        if (!failed)
        {
            await Context.Tracing.StopAsync();
            return;
        }

        var name = UnsafeFileChars().Replace(TestContext.CurrentContext.Test.Name, "_");
        // Next to the test binaries, wherever the tests are started from; CI uploads this folder when a run fails.
        var path = Path.Combine(AppContext.BaseDirectory, "traces", $"{name[..Math.Min(name.Length, 120)]}.zip");
        await Context.Tracing.StopAsync(new() { Path = path });
    }

    /// <summary>A unique email for one test, so tests never share data (domain example.com is reserved for tests).</summary>
    protected static string UniqueEmail() => $"ana+{Guid.NewGuid():N}@example.com";

    /// <summary>
    /// Registers a user through the API in a separate client, so the browser stays signed out.
    /// For tests that sign in through the form.
    /// </summary>
    protected async Task<string> CreateUserAsync(string? email = null, string password = Password)
    {
        email ??= UniqueEmail();
        var api = await Playwright.APIRequest.NewContextAsync(new() { BaseURL = TestSettings.ApiBaseUrl });
        try
        {
            await RegisterAsync(api, email, password);
        }
        finally
        {
            await api.DisposeAsync();
        }

        return email;
    }

    /// <summary>
    /// Registers a user through the API with the browser's own request client. The session cookie goes into
    /// the browser context (cookies ignore the port), so the browser is signed in from then on.
    /// </summary>
    protected async Task<string> CreateSignedInUserAsync(string password = Password)
    {
        var email = UniqueEmail();
        await RegisterAsync(Context.APIRequest, email, password, TestSettings.ApiBaseUrl);
        return email;
    }

    private static async Task RegisterAsync(IAPIRequestContext api, string email, string password, string baseUrl = "")
    {
        var response = await api.PostAsync($"{baseUrl}/api/auth/register", new() { DataObject = new { email, password } });
        Assert.That(response.Status, Is.EqualTo(201), "Setup: the registration through the API must succeed.");
    }

    /// <summary>Whether the API accepts this email and password (used as an independent check, not through the UI).</summary>
    protected async Task<int> ApiSignInStatusAsync(string email, string password)
    {
        var api = await Playwright.APIRequest.NewContextAsync(new() { BaseURL = TestSettings.ApiBaseUrl });
        try
        {
            var response = await api.PostAsync("/api/auth/login", new() { DataObject = new { email, password } });
            return response.Status;
        }
        finally
        {
            await api.DisposeAsync();
        }
    }

    [GeneratedRegex(@"[^\w\-.]")]
    private static partial Regex UnsafeFileChars();
}
