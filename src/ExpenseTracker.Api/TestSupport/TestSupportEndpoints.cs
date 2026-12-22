using System.Security.Claims;

using ExpenseTracker.Core.Expenses;
using ExpenseTracker.Core.Months;
using ExpenseTracker.Infrastructure.Persistence;
using ExpenseTracker.Infrastructure.Planned;

using Microsoft.EntityFrameworkCore;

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
    public const string PlannedPath = "/api/test/planned-expenses";

    public static IEndpointRouteBuilder MapTestSupportEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/test").WithTags("TestSupport");

        // Always fails, so a test can check that an unhandled exception becomes a ProblemDetails 500
        // without a stack trace or the exception message.
        group.MapGet("/throw", Throw);

        // Adds a planned item to any month, also a past one, which the real API refuses (US-PLN-05/AC3).
        group.MapPost("/planned-expenses", AddPlannedAsync);

        return app;
    }

    /// <summary>A planned item of the signed-in user. Only the month, the category and the amounts are checked.</summary>
    private sealed record SeedPlannedRequest(
        string? Month,
        DateOnly? ExpectedDate,
        decimal? Amount,
        string? Currency,
        Guid? CategoryId,
        string? PaymentMethod,
        Guid? AccountId,
        Guid? CardId,
        string? Description,
        string? Note);

    private static async Task<IResult> AddPlannedAsync(SeedPlannedRequest request, ClaimsPrincipal user, AppDbContext db)
    {
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var month = MonthRules.Parse(request.Month).Month;
        if (month is null || request.Amount is not { } amount
            || !await db.Categories.AnyAsync(c => c.Id == request.CategoryId && c.UserId == userId))
        {
            return Results.BadRequest();
        }

        var item = new PlannedExpense
        {
            UserId = userId,
            Month = month.Value,
            ExpectedDate = request.ExpectedDate,
            Amount = amount,
            Currency = request.Currency ?? "BAM",
            CategoryId = request.CategoryId!.Value,
            PaymentMethod = PaymentRules.TryParse(request.PaymentMethod, out var method) ? method : null,
            AccountId = request.AccountId,
            CardId = request.CardId,
            Description = request.Description ?? "Seeded item",
            Note = request.Note ?? string.Empty,
        };
        db.PlannedExpenses.Add(item);
        await db.SaveChangesAsync();

        return Results.Created((string?)null, new { id = item.Id });
    }

    private static IResult Throw() =>
        throw new InvalidOperationException("Deliberate failure from the test-only endpoint (secret-detail).");
}
