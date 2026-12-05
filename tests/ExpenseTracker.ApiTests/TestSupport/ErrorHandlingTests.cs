using System.Text.Json;

namespace ExpenseTracker.ApiTests.TestSupport;

[TestFixture]
[Parallelizable(ParallelScope.Children)]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class ErrorHandlingTests : ApiTestBase
{
    // An unhandled exception becomes a generic ProblemDetails 500: no stack trace, no exception text.
    // IntegrationTests/TestSupport/TestEndpointsTests checks the same answer in-process (as the control of its 404 tests);
    // this is the check on the running API over HTTP.
    [Test]
    public async Task Unhandled_exception_returns_a_500_problem_details_without_internal_details()
    {
        await RegisterUserAsync(Api, UniqueEmail());

        var response = await Api.GetAsync("/api/test/throw");
        var body = await response.TextAsync();
        using var json = JsonDocument.Parse(body);

        Assert.Multiple(() =>
        {
            Assert.That(response.Status, Is.EqualTo(500));
            Assert.That(response.Headers["content-type"], Does.StartWith("application/problem+json"));
            Assert.That(json.RootElement.GetProperty("status").GetInt32(), Is.EqualTo(500));
            Assert.That(body, Does.Not.Contain("secret-detail"));
            Assert.That(body, Does.Not.Contain("InvalidOperationException"));
            Assert.That(body, Does.Not.Contain(" at ExpenseTracker"));
        });
    }
}
