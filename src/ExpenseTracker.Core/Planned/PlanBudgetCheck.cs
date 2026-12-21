using ExpenseTracker.Core.Categories;
using ExpenseTracker.Core.Expenses;

namespace ExpenseTracker.Core.Planned;

/// <summary>A category of the user, with the budget valid in the month (<c>null</c> when it has none).</summary>
public sealed record PlanCategory(Guid Id, string Name, decimal? Budget);

/// <summary>A plan that is over a budget. A category of <c>null</c> is the overall budget.</summary>
public sealed record PlanWarning(Guid? CategoryId, string? CategoryName, decimal Planned, decimal Budget)
{
    /// <summary>For example "Food: planned KM 400.00, budget KM 300.00.".</summary>
    public string Message => CategoryName is null
        ? $"Planned {Km(Planned)}, budget {Km(Budget)}."
        : $"{CategoryName}: planned {Km(Planned)}, budget {Km(Budget)}.";

    private static string Km(decimal amount) => MoneyText.Format(amount, PlanBudgetCheck.BudgetCurrency);
}

/// <summary>An amount in one currency.</summary>
public sealed record PlanAmount(string Currency, decimal Amount);

/// <summary>The warnings, and the planned money in other currencies that a budget does not see.</summary>
public sealed record PlanBudgetResult(
    IReadOnlyList<PlanWarning> Warnings,
    IReadOnlyList<PlanAmount> NotCompared)
{
    /// <summary>For example "Not compared with the budget: EUR 300.00", or <c>null</c>.</summary>
    public string? NotComparedMessage => NotCompared.Count == 0
        ? null
        : "Not compared with the budget: "
            + string.Join(", ", NotCompared.Select(a => MoneyText.Format(a.Amount, a.Currency)));
}

/// <summary>
/// The plan compared with the budget (US-PLN-03/AC6, AC7, AC11, AC12). The planned amounts of planned and paid items
/// are compared, not what was spent. A budget is in KM, and nothing is converted.
/// </summary>
public static class PlanBudgetCheck
{
    public const string BudgetCurrency = "BAM";

    public static PlanBudgetResult Check(
        IReadOnlyCollection<PlanLine> lines, decimal? overallBudget, IReadOnlyCollection<PlanCategory> categories)
    {
        var counted = lines.Where(line => line.State != PlannedState.Skipped).ToList();
        var inKm = counted.Where(line => line.Currency == BudgetCurrency).ToList();
        var warnings = new List<PlanWarning>();

        // Exactly the budget is not a warning: only more than it.
        var total = inKm.Sum(line => line.Amount);
        if (overallBudget is { } overall && total > overall)
        {
            warnings.Add(new PlanWarning(null, null, total, overall));
        }

        // Each category budget is checked on its own, in the order of the category list.
        foreach (var category in CategoryOrder.Sort(categories, c => c.Name))
        {
            var planned = inKm.Where(line => line.CategoryId == category.Id).Sum(line => line.Amount);
            if (category.Budget is { } budget && planned > budget)
            {
                warnings.Add(new PlanWarning(category.Id, category.Name, planned, budget));
            }
        }

        // Other currencies are mentioned only when a budget should have seen them: the overall one, or the one of
        // their category.
        var budgeted = categories.Where(c => c.Budget is not null).Select(c => c.Id).ToHashSet();
        var notCompared = counted
            .Where(line => line.Currency != BudgetCurrency
                && (overallBudget is not null || budgeted.Contains(line.CategoryId)))
            .GroupBy(line => line.Currency)
            .OrderBy(group => group.Key, StringComparer.Ordinal)
            .Select(group => new PlanAmount(group.Key, group.Sum(line => line.Amount)))
            .ToList();

        return new PlanBudgetResult(warnings, notCompared);
    }
}
