using System.Text.Json;

using Microsoft.Data.SqlClient;
using Microsoft.Playwright;

namespace ExpenseTracker.ApiTests;

/// <summary>
/// Base class for black-box API tests: each test gets its own Playwright request context
/// pointed at the running API. A request context keeps its own cookies, like one browser.
/// </summary>
public abstract class ApiTestBase : PlaywrightTest
{
    protected const string Password = "Lozinka123";

    private readonly List<IAPIRequestContext> _extraContexts = [];

    /// <summary>The test's main client. It is not signed in until the test signs in.</summary>
    protected IAPIRequestContext Api { get; private set; } = null!;

    [SetUp]
    public async Task CreateApiContext()
    {
        Api = await NewContextAsync();
    }

    /// <summary>
    /// Closes every client of the test. It also runs when SetUp failed before <see cref="Api"/> was
    /// created, and one client that fails to close does not stop the others from closing.
    /// </summary>
    [TearDown]
    public async Task DisposeApiContexts()
    {
        var errors = new List<Exception>();

        try
        {
            if (Api is not null)
            {
                await DisposeAsync(Api, errors);
            }

            foreach (var context in _extraContexts)
            {
                await DisposeAsync(context, errors);
            }
        }
        finally
        {
            // Not needed while each test has its own instance (InstancePerTestCase), but it keeps
            // a context from being closed twice if the life cycle is ever changed.
            _extraContexts.Clear();
        }

        if (errors.Count > 0)
        {
            throw new AggregateException("Some API clients could not be closed.", errors);
        }
    }

    private static async Task DisposeAsync(IAPIRequestContext context, List<Exception> errors)
    {
        try
        {
            await context.DisposeAsync();
        }
        catch (Exception ex)
        {
            errors.Add(ex);
        }
    }

    /// <summary>A further client with its own cookies, for example a second user or a second browser.</summary>
    protected async Task<IAPIRequestContext> NewContextAsync(string? storageState = null)
    {
        var context = await Playwright.APIRequest.NewContextAsync(new APIRequestNewContextOptions
        {
            BaseURL = TestSettings.ApiBaseUrl,
            StorageState = storageState,
        });

        if (Api is not null)
        {
            _extraContexts.Add(context);
        }

        return context;
    }

    /// <summary>A unique email for one test, so tests never share data and can run in parallel.</summary>
    protected static string UniqueEmail() => $"ana+{Guid.NewGuid():N}@example.com";

    protected static Task<IAPIResponse> RegisterAsync(IAPIRequestContext api, string email, string password = Password) =>
        api.PostAsync("/api/auth/register", new() { DataObject = new { email, password } });

    /// <summary>
    /// Registers a user as the setup of a test and checks that it worked. Used where a failed setup would
    /// otherwise show up later as a misleading failure of the step under test.
    /// </summary>
    protected static async Task RegisterUserAsync(IAPIRequestContext api, string email, string password = Password)
    {
        var response = await RegisterAsync(api, email, password);
        Assert.That(response.Status, Is.EqualTo(201), "Setup: the registration must succeed.");
    }

    protected static Task<IAPIResponse> SignInAsync(IAPIRequestContext api, string email, string password = Password) =>
        api.PostAsync("/api/auth/login", new() { DataObject = new { email, password } });

    /// <summary>The first validation message for a field from a ProblemDetails response.</summary>
    protected static async Task<string?> FieldErrorAsync(IAPIResponse response, string field)
    {
        using var json = JsonDocument.Parse(await response.TextAsync());
        return json.RootElement.TryGetProperty("errors", out var errors)
            && errors.TryGetProperty(field, out var messages)
            && messages.GetArrayLength() > 0
                ? messages[0].GetString()
                : null;
    }

    /// <summary>The "detail" of a ProblemDetails response.</summary>
    protected static async Task<string?> DetailAsync(IAPIResponse response)
    {
        using var json = JsonDocument.Parse(await response.TextAsync());
        return json.RootElement.TryGetProperty("detail", out var detail) ? detail.GetString() : null;
    }

    /// <summary>An open connection to the e2e database, for independent checks with Dapper.</summary>
    protected static async Task<SqlConnection> OpenDatabaseAsync()
    {
        var connection = new SqlConnection(TestSettings.DatabaseConnectionString);
        try
        {
            await connection.OpenAsync();
            return connection;
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }
}
