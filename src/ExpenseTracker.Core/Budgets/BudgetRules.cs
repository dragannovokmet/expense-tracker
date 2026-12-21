using System.Globalization;

namespace ExpenseTracker.Core.Budgets;

public enum BudgetState
{
    WithinLimit,
    CloseToLimit,
    UsedUp,
    Over,
}

/// <summary>
/// Spending compared with a budget (US-BUD-02, US-BUD-03). A budget is at least 0.01, the smallest amount.
/// </summary>
public static class BudgetRules
{
    public const string CloseToLimitMessage = "Close to the limit: 80% or more is used.";
    public const string UsedUpMessage = "The budget is used up.";
    public const string OverMessage = "Over the budget.";

    private const decimal WarningShare = 0.8m;

    /// <summary>What is left of the budget. A negative value is the amount the budget is over by.</summary>
    public static decimal Remaining(decimal budget, decimal spent) => budget - spent;

    /// <summary>
    /// The used part in percent, cut to one decimal and never rounded up (US-BUD-02/AC9): 799.99 of 1000.00 is
    /// 79.9, so it never looks like 80% without the warning.
    /// </summary>
    public static decimal UsedPercent(decimal budget, decimal spent) => Math.Truncate(spent * 1000m / budget) / 10m;

    /// <summary>The text of the used part, with a comma between thousands and no upper limit (AC18).</summary>
    public static string FormatUsed(decimal budget, decimal spent) =>
        UsedPercent(budget, spent).ToString("N1", CultureInfo.InvariantCulture) + "%";

    /// <summary>
    /// The state is decided with the exact amounts, never with the displayed percentage and never with a rounded
    /// threshold (US-BUD-03/AC6): 80% of 999999.99 has three decimals.
    /// </summary>
    public static BudgetState State(decimal budget, decimal spent)
    {
        if (spent > budget)
        {
            return BudgetState.Over;
        }

        if (spent == budget)
        {
            return BudgetState.UsedUp;
        }

        return spent >= budget * WarningShare ? BudgetState.CloseToLimit : BudgetState.WithinLimit;
    }

    /// <summary>The warning of the state, or <c>null</c> when there is none.</summary>
    public static string? Warning(BudgetState state) => state switch
    {
        BudgetState.CloseToLimit => CloseToLimitMessage,
        BudgetState.UsedUp => UsedUpMessage,
        BudgetState.Over => OverMessage,
        _ => null,
    };
}
