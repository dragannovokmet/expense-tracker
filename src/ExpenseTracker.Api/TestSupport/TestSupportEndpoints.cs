namespace ExpenseTracker.Api.TestSupport;

/// <summary>
/// Endpoints that exist only so tests can reach states the real API never produces on purpose.
/// They are mapped only in the Test environment (see <c>Program.cs</c>); everywhere else the paths do not
/// exist and answer 404. They sit under the same authorization policy as the rest of the API:
/// a test needs a session to call them.
/// </summary>
public static class TestSupportEndpoints
{
    public const string ThrowPath = "/api/test/throw";

    public static IEndpointRouteBuilder MapTestSupportEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/test").WithTags("TestSupport");

        // Always fails, so a test can check that an unhandled exception becomes a ProblemDetails 500
        // without a stack trace or the exception message.
        group.MapGet("/throw", Throw);

        return app;
    }

    private static IResult Throw() =>
        throw new InvalidOperationException("Deliberate failure from the test-only endpoint (secret-detail).");
}
