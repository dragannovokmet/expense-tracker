namespace ExpenseTracker.ApiTests;

/// <summary>Where the running API and its database are. Both can be overridden with environment variables.</summary>
public static class TestSettings
{
    /// <summary>The running API. Override with API_BASE_URL.</summary>
    public static string ApiBaseUrl { get; } =
        Environment.GetEnvironmentVariable("API_BASE_URL") ?? "http://localhost:5180";

    /// <summary>
    /// The database of the API started with the e2e profile (test plan, section 6), used for independent
    /// checks with Dapper. Override with E2E_DB_CONNECTION_STRING.
    /// </summary>
    public static string DatabaseConnectionString { get; } =
        Environment.GetEnvironmentVariable("E2E_DB_CONNECTION_STRING")
        ?? "Server=(localdb)\\MSSQLLocalDB;Database=ExpenseTracker_E2E;Trusted_Connection=True;TrustServerCertificate=True";
}
