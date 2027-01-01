namespace ExpenseTracker.Web.Planned;

/// <summary>
/// The answer of <c>GET /api/planned-expenses?month=…</c>, as far as the page shows it. The sums, the warnings and the
/// order of the items come from the API; the page does not work them out again.
/// </summary>
public sealed record PlanResponse(
    string Month,
    string Kind,
    IReadOnlyList<PlannedItem> Items,
    IReadOnlyList<PlanTotal> Totals,
    IReadOnlyList<PlanWarning> Warnings,
    IReadOnlyList<PlanAmount> NotCompared,
    string? NextMonthKind = null);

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
    bool CardArchived,
    Guid? CardId = null,
    string Month = "",
    byte[]? Version = null);

/// <summary>The answer of <c>GET /api/planned-expenses/{id}</c>.</summary>
/// <param name="Kind"><c>past</c>, <c>current</c> or <c>future</c>: the month of the item.</param>
public sealed record PlannedItemDetails(string Kind, PlannedItem Item);

/// <summary>An item as the form sends it, both new and changed; only a change has a version.</summary>
public sealed record PlannedRequest(
    string Month,
    string? ExpectedDate,
    decimal Amount,
    string Currency,
    Guid CategoryId,
    string? PaymentMethod,
    Guid? AccountId,
    Guid? CardId,
    string Description,
    string Note,
    byte[]? Version = null);

/// <summary>One item, or the message why it could not be loaded. <c>NotFound</c> means it does not exist.</summary>
public sealed record PlannedItemResult(PlannedItemDetails? Details, string? Error, bool NotFound = false);

/// <summary>What is copied to the month after <paramref name="Month"/> (US-PLN-04).</summary>
/// <param name="Replace">The items of that month may be deleted first.</param>
public sealed record CopyPlanRequest(
    string Month, IReadOnlyList<Guid> ItemIds, bool Replace, IReadOnlyList<Guid> ReplaceIds);

/// <summary>The items the user was asked about; the API deletes nothing when the month has any other.</summary>
public sealed record DeleteMonthRequest(IReadOnlyList<Guid> ItemIds);

public sealed record PlanTotal(string Currency, decimal Planned, decimal Paid, decimal StillToPay);

/// <summary>A plan over a budget; a category of <c>null</c> is the overall budget.</summary>
public sealed record PlanWarning(Guid? CategoryId, string Message);

public sealed record PlanAmount(string Currency, decimal Amount);

/// <summary>The plan of a month, or the message why it could not be loaded.</summary>
public sealed record PlanResult(PlanResponse? Plan, string? Error);
