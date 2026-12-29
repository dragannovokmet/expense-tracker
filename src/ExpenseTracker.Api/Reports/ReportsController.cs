using System.Security.Claims;

using ExpenseTracker.Api.Categories;
using ExpenseTracker.Core.Reports;
using ExpenseTracker.Infrastructure.Persistence;

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ExpenseTracker.Api.Reports;

/// <summary>
/// Reports of the signed-in user (US-REP-01 to US-REP-02). An expense belongs to a period by its local date, the same
/// rule as the period filter of the expense list, so the totals of a report equal the totals of the list for the same
/// period. The sums are made by the database, per currency, category and account. Nothing here depends on the clock:
/// the client sends the date, and a period in the future is an empty report, not an error.
/// </summary>
[ApiController]
[Route("api/reports")]
public sealed class ReportsController(AppDbContext db) : ControllerBase
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    /// <summary>
    /// <c>GET /api/reports?period=day|week|month&amp;date=2026-11-16</c>: the report of the day, the week (Monday to
    /// Sunday) or the month that contains the date. The period is written in lower case.
    /// </summary>
    [HttpGet]
    [ProducesResponseType<ReportResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Get([FromQuery] string? period, [FromQuery] string? date)
    {
        var request = ReportRequestRules.Parse(period, date);
        if (request.Period is not { } shown)
        {
            var field = request.Error == ReportRequestRules.PeriodMessage ? "period" : "date";
            ModelState.AddModelError(field, request.Error!);

            return ValidationProblem(ModelState);
        }

        // By local date: the date part of the stored local time, as in the expense list.
        var start = shown.From.ToDateTime(TimeOnly.MinValue);
        var end = shown.To.ToDateTime(TimeOnly.MinValue);
        var expenses = db.Expenses.Where(e => e.UserId == UserId && e.Date.Date >= start && e.Date.Date <= end);

        // The expenses are read three times (currency, category, account), and then the names. Locked, so that an expense
        // and what it used cannot be deleted in between: a name would be missing, or the sums would not agree. Only
        // reads, so the transaction is never committed: it is there to hold the lock.
        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.LockUserDataAsync(UserId);

        var totals = await expenses
            .GroupBy(e => e.Currency)
            .Select(g => new { Currency = g.Key, Amount = g.Sum(e => e.Amount), Count = g.Count() })
            .ToListAsync();
        var byCategory = await expenses
            .GroupBy(e => new { e.Currency, e.CategoryId })
            .Select(g => new { g.Key.Currency, g.Key.CategoryId, Amount = g.Sum(e => e.Amount), Count = g.Count() })
            .ToListAsync();
        var byAccount = await expenses
            .GroupBy(e => new { e.Currency, e.AccountId })
            .Select(g => new { g.Key.Currency, g.Key.AccountId, Amount = g.Sum(e => e.Amount), Count = g.Count() })
            .ToListAsync();

        // Names, colors and the archived flag are those of today, not of the time of the expense (US-REP-02/AC10).
        var categories = totals.Count == 0
            ? []
            : await db.Categories.Where(c => c.UserId == UserId).ToDictionaryAsync(c => c.Id);
        var accounts = totals.Count == 0
            ? []
            : await db.Accounts.Where(a => a.UserId == UserId).ToDictionaryAsync(a => a.Id);

        var currencies = totals
            .OrderBy(t => t.Currency, StringComparer.Ordinal)
            .Select(t => new CurrencyReport(
                t.Currency,
                t.Amount,
                t.Count,
                [.. ReportOrder.Categories(
                    byCategory.Where(c => c.Currency == t.Currency)
                        .Select(c => new CategoryLine(
                            c.CategoryId,
                            categories[c.CategoryId].Name,
                            categories[c.CategoryId].Color,
                            categories[c.CategoryId].IsArchived,
                            c.Amount,
                            c.Count,
                            ShareRules.Percent(c.Amount, t.Amount))),
                    line => line.Amount,
                    line => line.Name)],
                [.. ReportOrder.Accounts(
                    byAccount.Where(a => a.Currency == t.Currency)
                        .Select(a => new AccountLine(
                            a.AccountId,
                            a.AccountId is { } id ? accounts[id].Name : null,
                            a.AccountId is { } archivedId && accounts[archivedId].IsArchived,
                            a.Amount,
                            a.Count,
                            ShareRules.Percent(a.Amount, t.Amount))),
                    line => line.Amount,
                    line => line.Name)]))
            .ToList();

        return Ok(new ReportResponse(PeriodName(shown.Kind), shown.From, shown.To, currencies));
    }

    private static string PeriodName(ReportPeriodKind kind) => kind switch
    {
        ReportPeriodKind.Day => "day",
        ReportPeriodKind.Week => "week",
        _ => "month",
    };
}
