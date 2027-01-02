using System.Text.Json;

namespace ExpenseTracker.Tests.Shared;

/// <summary>
/// The API and UI tests write data into the database of whatever API answers at the address. This check, done once
/// before the first test, stops the run when that is not the API started with the e2e profile, for example the one
/// started for using the app by hand. This file is linked into both test projects.
/// </summary>
internal static class RunningApi
{
    private const string HowToStart =
        "Start it with: dotnet run --project src/ExpenseTracker.Api --launch-profile e2e (see README, step 3).";

    /// <summary>
    /// Reads the API description, so it needs no user and writes nothing. The test-only endpoints are in it only in
    /// the Test environment, and in that environment the API starts only on a database made for tests.
    /// </summary>
    public static async Task EnsureStartedForTestsAsync(string apiBaseUrl)
    {
        using var client = new HttpClient { BaseAddress = new Uri(apiBaseUrl), Timeout = TimeSpan.FromSeconds(60) };

        bool isForTests;
        try
        {
            using var response = await client.GetAsync("/openapi/v1.json");
            isForTests = response.IsSuccessStatusCode
                && HasTestOnlyEndpoints(await response.Content.ReadAsStringAsync());
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        {
            throw new InvalidOperationException($"No API answers at {apiBaseUrl}. {HowToStart}", e);
        }

        if (!isForTests)
        {
            throw new InvalidOperationException(
                $"The API at {apiBaseUrl} was not started with the e2e profile, so the tests would write into its database. "
                + $"Stop it first. {HowToStart}");
        }
    }

    private static bool HasTestOnlyEndpoints(string description)
    {
        try
        {
            using var json = JsonDocument.Parse(description);
            return json.RootElement.ValueKind == JsonValueKind.Object
                && json.RootElement.TryGetProperty("paths", out var paths)
                && paths.ValueKind == JsonValueKind.Object
                && paths.TryGetProperty("/api/test/throw", out _);
        }
        catch (JsonException)
        {
            // Another program answers at this address.
            return false;
        }
    }
}
