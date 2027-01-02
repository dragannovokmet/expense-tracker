using ExpenseTracker.Tests.Shared;
using ExpenseTracker.UiTests.Support;

namespace ExpenseTracker.UiTests;

/// <summary>Runs once before all tests of this project (NUnit: the fixture is in the root namespace).</summary>
[SetUpFixture]
public sealed class RunningApiCheck
{
    [OneTimeSetUp]
    public Task The_API_was_started_for_tests() =>
        RunningApi.EnsureStartedForTestsAsync(TestSettings.ApiBaseUrl);
}
