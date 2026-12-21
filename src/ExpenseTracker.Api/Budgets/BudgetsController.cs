using System.Globalization;
using System.Security.Claims;

using ExpenseTracker.Api.Categories;
using ExpenseTracker.Api.Expenses;
using ExpenseTracker.Core.Budgets;
using ExpenseTracker.Core.Categories;
using ExpenseTracker.Core.Expenses;
using ExpenseTracker.Core.Months;
using ExpenseTracker.Infrastructure.Budgets;
using ExpenseTracker.Infrastructure.Categories;
using ExpenseTracker.Infrastructure.Persistence;

using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ExpenseTracker.Api.Budgets;

/// <summary>
/// Budgets of the signed-in user (US-BUD-01 to US-BUD-03). A category of another user is answered exactly like one
/// that does not exist: 400 "Category is not valid." Nothing here depends on the clock: the client sends the month,
/// and the question about past months is asked by the page only.
/// </summary>
[ApiController]
[Route("api/budgets")]
public sealed class BudgetsController(AppDbContext db) : ControllerBase
{
    private const string Km = "BAM";
    private const string MonthFormat = "yyyy-MM";
    private const string MonthIndex = "IX_Budgets_UserId_CategoryId_Month";

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    /// <summary><c>GET /api/budgets?month=2026-10</c>: the budgets of the month and what was spent.</summary>
    [HttpGet]
    [ProducesResponseType<BudgetResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Get([FromQuery] string? month)
    {
        var parsed = MonthRules.Parse(month);
        AddError("month", parsed.Error);
        if (parsed.Month is not { } shown)
        {
            return ValidationProblem(ModelState);
        }

        var changes = await ChangesAsync();
        var categories = await db.Categories.Where(c => c.UserId == UserId).ToListAsync();

        // By local date, as in the expense list and the reports (US-BUD-02/AC8).
        var start = shown.ToDateTime(TimeOnly.MinValue);
        var end = shown.AddMonths(1).ToDateTime(TimeOnly.MinValue);
        var sums = await db.Expenses
            .Where(e => e.UserId == UserId && e.Date.Date >= start && e.Date.Date < end)
            .GroupBy(e => new { e.Currency, e.CategoryId })
            .Select(g => new { g.Key.Currency, g.Key.CategoryId, Amount = g.Sum(e => e.Amount) })
            .ToListAsync();

        var overall = Summary(
            BudgetTimeline.AmountFor(changes, null, shown),
            sums.Where(s => s.Currency == Km).Sum(s => s.Amount));

        var lines = CategoryOrder.Sort(categories, c => c.Name)
            .Select(c => (Category: c, Amount: BudgetTimeline.AmountFor(changes, c.Id, shown)))
            .Where(c => c.Amount is not null || sums.Any(s => s.CategoryId == c.Category.Id))
            .Select(c =>
            {
                var summary = Summary(
                    c.Amount,
                    sums.Where(s => s.Currency == Km && s.CategoryId == c.Category.Id).Sum(s => s.Amount));

                return new BudgetCategoryLine(
                    c.Category.Id,
                    c.Category.Name,
                    c.Category.Color,
                    c.Category.IsArchived,
                    summary.Amount,
                    summary.Spent,
                    summary.Remaining,
                    summary.UsedPercent,
                    summary.State);
            })
            .ToList();

        var notIncluded = sums
            .Where(s => s.Currency != Km)
            .GroupBy(s => s.Currency)
            .OrderBy(g => g.Key, StringComparer.Ordinal)
            .Select(g => new CurrencyTotal(g.Key, g.Sum(s => s.Amount)))
            .ToList();

        return Ok(new BudgetResponse(
            Text(shown),
            overall,
            lines,
            notIncluded,
            changes.OrderBy(c => c.Month).ThenBy(c => c.CategoryId)
                .Select(c => new BudgetChangeLine(c.CategoryId, Text(c.Month), c.Amount))
                .ToList()));
    }

    /// <summary>
    /// Sets the budget from a month on (US-BUD-01/AC1 to AC4). The same month set again is changed, not doubled.
    /// </summary>
    [HttpPut]
    [ProducesResponseType<BudgetChangeLine>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Set(BudgetRequest request)
    {
        var month = MonthRules.Parse(request.Month);
        AddError("month", month.Error);
        AddError("amount", request.Amount is { } value ? AmountRules.Validate(value) : AmountRules.RequiredMessage);

        // For a category budget that can be saved, the categories stay locked until the save is committed. A
        // request that is already invalid takes no lock, but its category is still checked, so every problem is
        // reported at once.
        var categoryId = CategoryIdOf(request.CategoryId);
        var locked = categoryId is not null && ModelState.IsValid;
        await using var transaction = locked ? await db.Database.BeginTransactionAsync() : null;
        if (categoryId is not null)
        {
            var category = await FindCategoryAsync(categoryId.Value, locked);
            if (category is null)
            {
                AddError("categoryId", ExpensesController.CategoryNotValidMessage);
            }
            else if (category.IsArchived)
            {
                AddError("categoryId", ExpenseTextRules.CategoryArchivedMessage);
            }
        }

        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var amount = decimal.Round(request.Amount!.Value, 2);
        await StoreAsync(categoryId, month.Month!.Value, amount);
        if (transaction is not null)
        {
            await transaction.CommitAsync();
        }

        return Ok(new BudgetChangeLine(categoryId, Text(month.Month.Value), amount));
    }

    /// <summary>
    /// Removes the budget from a month on (US-BUD-01/AC6). A month without a budget stores nothing and is 204 too
    /// (AC15). The budget of an archived category can be removed (AC9).
    /// </summary>
    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Remove([FromQuery] string? month, [FromQuery] string? categoryId)
    {
        var parsed = MonthRules.Parse(month);
        AddError("month", parsed.Error);

        var id = CategoryIdOf(categoryId);
        var locked = id is not null && ModelState.IsValid;
        await using var transaction = locked ? await db.Database.BeginTransactionAsync() : null;
        if (id is not null && await FindCategoryAsync(id.Value, locked) is null)
        {
            AddError("categoryId", ExpensesController.CategoryNotValidMessage);
        }

        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        if (BudgetTimeline.RemovalChangesSomething(await ChangesAsync(), id, parsed.Month!.Value))
        {
            await StoreAsync(id, parsed.Month.Value, amount: null);
        }

        if (transaction is not null)
        {
            await transaction.CommitAsync();
        }

        return NoContent();
    }

    /// <summary>
    /// The category of a request: <c>null</c> (also for an empty value) is the overall budget. A value that is not
    /// an ID becomes an ID no category has, so it is answered "Category is not valid." and never falls back to the
    /// overall budget. It is read as text for that reason.
    /// </summary>
    private static Guid? CategoryIdOf(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        return Guid.TryParse(text, out var id) ? id : Guid.Empty;
    }

    /// <summary>The user's category, or <c>null</c>. With <paramref name="locked"/> it needs a transaction.</summary>
    private async Task<Category?> FindCategoryAsync(Guid id, bool locked) =>
        locked
            ? (await db.LockCategoriesAsync(UserId)).SingleOrDefault(c => c.Id == id)
            : await db.Categories.SingleOrDefaultAsync(c => c.Id == id && c.UserId == UserId);

    private async Task<List<BudgetChange>> ChangesAsync() =>
        await db.Budgets
            .Where(b => b.UserId == UserId)
            .Select(b => new BudgetChange(b.CategoryId, b.Month, b.Amount))
            .ToListAsync();

    /// <summary>
    /// Writes the change of one month. Requests at the same moment can all find no row; the unique index lets one
    /// insert through, and the others are saved again as changes of it (US-BUD-01/AC12). One retry is enough for any
    /// number of requests: a duplicate is reported only after the other row is committed, so the retry finds it.
    /// </summary>
    private async Task StoreAsync(Guid? categoryId, DateOnly month, decimal? amount)
    {
        for (var attempt = 1; ; attempt++)
        {
            var row = await db.Budgets.SingleOrDefaultAsync(
                b => b.UserId == UserId && b.CategoryId == categoryId && b.Month == month);
            if (row is null)
            {
                db.Budgets.Add(new Budget { UserId = UserId, CategoryId = categoryId, Month = month, Amount = amount });
            }
            else
            {
                row.Amount = amount;
            }

            try
            {
                await db.SaveChangesAsync();
                return;
            }
            catch (DbUpdateException ex) when (attempt == 1 && ex.InnerException is SqlException { Number: 2601 or 2627 } sql
                && sql.Message.Contains(MonthIndex, StringComparison.Ordinal))
            {
                db.ChangeTracker.Clear();
            }
        }
    }

    private static BudgetSummary Summary(decimal? budget, decimal spent)
    {
        if (budget is not { } amount)
        {
            return new BudgetSummary(null, spent, null, null, null);
        }

        var state = BudgetRules.State(amount, spent) switch
        {
            BudgetState.CloseToLimit => "closeToLimit",
            BudgetState.UsedUp => "usedUp",
            BudgetState.Over => "over",
            _ => "withinLimit",
        };

        return new BudgetSummary(
            amount, spent, BudgetRules.Remaining(amount, spent), BudgetRules.UsedPercent(amount, spent), state);
    }

    private static string Text(DateOnly month) => month.ToString(MonthFormat, CultureInfo.InvariantCulture);

    private void AddError(string field, string? message)
    {
        if (message is not null)
        {
            ModelState.AddModelError(field, message);
        }
    }
}
