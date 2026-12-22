namespace ExpenseTracker.Web.Planned;

/// <summary>
/// The answer of <c>GET /api/planned-expenses?month=…</c>, as far as the page shows it. The sums, the warnings and the
/// order of the items come from the API; the page does not work them out again.
/// </summary>
public sealed record PlanResponse(
    string Month,
    IReadOnlyList<PlannedItem> Items,
    IReadOnlyList<PlanTotal> Totals,
    IReadOnlyList<PlanWarning> Warnings,
    IReadOnlyList<PlanAmount> NotCompared);

/// <param name="State"><c>Planned</c>, <c>Paid</c> or <c>Skipped</c>.</param>
public sealed record PlannedItem(
    Guid Id,
    DateOnly? ExpectedDate,
    decimal Amount,
    string Currency,
    Guid CategoryId,
    string? PaymentMethod,
    Guid? AccountId,
    string? CardName,
    string? CardLast4,
    string Description,
    string Note,
    string State,
    decimal? PaidAmount,
    string? PaidCurrency,
    decimal? Difference,
    bool CategoryArchived,
    bool AccountArchived,
    bool CardArchived);

public sealed record PlanTotal(string Currency, decimal Planned, decimal Paid, decimal StillToPay);

/// <summary>A plan over a budget; a category of <c>null</c> is the overall budget.</summary>
public sealed record PlanWarning(Guid? CategoryId, string Message);

public sealed record PlanAmount(string Currency, decimal Amount);

/// <summary>The plan of a month, or the message why it could not be loaded.</summary>
public sealed record PlanResult(PlanResponse? Plan, string? Error);
