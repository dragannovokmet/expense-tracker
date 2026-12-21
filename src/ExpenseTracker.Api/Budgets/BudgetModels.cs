using ExpenseTracker.Api.Expenses;

namespace ExpenseTracker.Api.Budgets;

/// <summary>
/// Request to set a budget from a month on (US-BUD-01). <c>Month</c> is written as <c>2026-12</c>;
/// <c>CategoryId</c> is <c>null</c> or empty for the overall budget (text, so that a value
/// that is not an ID gets the same answer as in <c>DELETE</c>); <c>Amount</c> is in KM, a JSON number with at most two
/// decimals. A budget has no currency of its own.
/// </summary>
public sealed record BudgetRequest(string? Month, string? CategoryId, decimal? Amount);

/// <summary>
/// The budget of a month compared with its spending (US-BUD-02, US-BUD-03).
/// <para><b>Only KM counts.</b> Every <c>Spent</c>, <c>Remaining</c>, <c>UsedPercent</c> and <c>State</c> is made
/// from expenses in KM (<c>BAM</c>) alone. Expenses in other currencies are never converted or added; they are only
/// listed in <c>NotIncluded</c>.</para>
/// </summary>
/// <param name="Month">The month, for example <c>2026-10</c>.</param>
/// <param name="Overall">The overall budget: every KM expense of the month counts towards it.</param>
/// <param name="Categories">The categories with a budget in the month or with an expense in any currency, in the order of the category list.</param>
/// <param name="NotIncluded">The sum per foreign currency of the month, by ISO code; empty when there is none.</param>
/// <param name="Changes">Every stored change of the user's budgets, so the page can tell until when an amount is valid
/// and which past months a change affects (see <c>BudgetTimeline</c>).</param>
public sealed record BudgetResponse(
    string Month,
    BudgetSummary Overall,
    IReadOnlyList<BudgetCategoryLine> Categories,
    IReadOnlyList<CurrencyTotal> NotIncluded,
    IReadOnlyList<BudgetChangeLine> Changes);

/// <param name="Amount"><c>null</c> without a budget; then <c>Remaining</c>, <c>UsedPercent</c> and <c>State</c> are <c>null</c> too.</param>
/// <param name="Spent">KM only.</param>
/// <param name="Remaining">Negative by the amount the budget is over.</param>
/// <param name="UsedPercent">Cut to one decimal, never rounded up.</param>
/// <param name="State"><c>withinLimit</c>, <c>closeToLimit</c>, <c>usedUp</c> or <c>over</c>.</param>
public sealed record BudgetSummary(decimal? Amount, decimal Spent, decimal? Remaining, decimal? UsedPercent, string? State);

/// <summary>One category of the month; the numbers are as in <see cref="BudgetSummary"/>, KM only.</summary>
public sealed record BudgetCategoryLine(
    Guid Id,
    string Name,
    string Color,
    bool IsArchived,
    decimal? Amount,
    decimal Spent,
    decimal? Remaining,
    decimal? UsedPercent,
    string? State);

/// <summary>From <c>Month</c> on the amount is <c>Amount</c>; <c>null</c> means removed. <c>CategoryId</c> <c>null</c> is the overall budget.</summary>
public sealed record BudgetChangeLine(Guid? CategoryId, string Month, decimal? Amount);
