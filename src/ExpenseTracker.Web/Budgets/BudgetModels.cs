namespace ExpenseTracker.Web.Budgets;

/// <summary>
/// The answer of <c>GET /api/budgets</c>. Spent amounts are in KM only; other currencies are listed in
/// <c>NotIncluded</c>. The page works out what to show with the rules in Core, from the amount and what was spent.
/// </summary>
public sealed record BudgetResponse(
    string Month,
    BudgetSummary Overall,
    IReadOnlyList<BudgetCategoryLine> Categories,
    IReadOnlyList<NotIncludedLine> NotIncluded,
    IReadOnlyList<BudgetChangeLine> Changes);

/// <param name="Amount"><c>null</c> without a budget.</param>
public sealed record BudgetSummary(decimal? Amount, decimal Spent);

public sealed record BudgetCategoryLine(
    Guid Id, string Name, string Color, bool IsArchived, decimal? Amount, decimal Spent);

public sealed record NotIncludedLine(string Currency, decimal Amount);

/// <summary>A stored change: from <c>Month</c> (<c>2026-10</c>) on; <c>null</c> amount means removed.</summary>
public sealed record BudgetChangeLine(Guid? CategoryId, string Month, decimal? Amount);

public sealed record BudgetRequest(string Month, Guid? CategoryId, decimal Amount);

/// <summary>The budget of a month, or the message why it could not be loaded.</summary>
public sealed record BudgetResult(BudgetResponse? Budget, string? Error);
