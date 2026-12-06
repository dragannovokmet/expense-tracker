namespace ExpenseTracker.UiTests.Support;

/// <summary>Where the running web app and API are. Override with WEB_BASE_URL and API_BASE_URL.</summary>
public static class TestSettings
{
    public static string WebBaseUrl { get; } =
        Environment.GetEnvironmentVariable("WEB_BASE_URL") ?? "http://localhost:5190";

    /// <summary>The API the web app talks to. The tests use it only to set up users (the behavior under test is checked in the UI).</summary>
    public static string ApiBaseUrl { get; } =
        Environment.GetEnvironmentVariable("API_BASE_URL") ?? "http://localhost:5180";
}
