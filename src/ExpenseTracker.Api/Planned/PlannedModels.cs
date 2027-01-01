namespace ExpenseTracker.Api.Planned;

/// <summary>
/// A planned item as it is added or changed (US-PLN-01). <c>Month</c> is written as <c>2026-12</c> and
/// <c>ExpectedDate</c> as <c>2026-12-25</c>. Description, amount, currency and category are required; there are no
/// defaults. An account or a card needs a payment method.
/// <para>When changing an item (<c>PUT</c>) every field is sent again, with the <c>Month</c> of the item and the
/// <c>Version</c> that was read with it. <c>Version</c> is ignored when adding.</para>
/// </summary>
public sealed record PlannedRequest(
    string? Month,
    string? ExpectedDate,
    decimal? Amount,
    string? Currency,
    Guid? CategoryId,
    string? PaymentMethod,
    Guid? AccountId,
    Guid? CardId,
    string? Description,
    string? Note,
    byte[]? Version = null);

/// <summary>Copy chosen items of <c>Month</c> to the month after it (US-PLN-04).</summary>
/// <param name="Month">The month that is copied, for example <c>2026-12</c>.</param>
/// <param name="ItemIds">The chosen items. An ID sent twice is copied once.</param>
/// <param name="Replace">The items of the next month may be deleted first; only in a future month.</param>
/// <param name="ReplaceIds">With <c>Replace</c>, the items of the next month the user agreed to delete. When the month
/// has any other item, nothing is deleted or copied.</param>
public sealed record CopyRequest(
    string? Month, List<Guid>? ItemIds, bool Replace = false, List<Guid>? ReplaceIds = null);

/// <summary>Delete all items of a month (US-PLN-05/AC8).</summary>
/// <param name="ItemIds">The items the user agreed to delete. When the month has any other item, nothing is deleted.</param>
public sealed record DeleteMonthRequest(List<Guid>? ItemIds);

/// <summary>A planned item with what it was paid with and what is archived.</summary>
/// <param name="State"><c>Planned</c>, <c>Paid</c> or <c>Skipped</c>.</param>
/// <param name="CardName">With <c>CardLast4</c>, what the card of <c>CardId</c> is called; <c>null</c> without a card.</param>
/// <param name="ExpenseId">The expense that paid the item, with its amount and currency.</param>
/// <param name="Difference">Paid minus planned; <c>null</c> when not paid or paid in another currency.</param>
public sealed record PlannedItemResponse(
    Guid Id,
    string Month,
    DateOnly? ExpectedDate,
    decimal Amount,
    string Currency,
    Guid CategoryId,
    string? PaymentMethod,
    Guid? AccountId,
    Guid? CardId,
    string? CardName,
    string? CardLast4,
    string Description,
    string Note,
    string State,
    byte[] Version,
    Guid? ExpenseId,
    decimal? PaidAmount,
    string? PaidCurrency,
    decimal? Difference,
    bool CategoryArchived,
    bool AccountArchived,
    bool CardArchived);

/// <summary>One item of the plan.</summary>
/// <param name="Kind"><c>past</c>, <c>current</c> or <c>future</c>: the month of the item.</param>
public sealed record PlannedItemDetailsResponse(string Kind, PlannedItemResponse Item);

public sealed record PlanTotalResponse(string Currency, decimal Planned, decimal Paid, decimal StillToPay);

/// <summary>A plan over a budget; a category of <c>null</c> is the overall budget.</summary>
public sealed record PlanWarningResponse(Guid? CategoryId, decimal Planned, decimal Budget, string Message);

public sealed record PlanAmountResponse(string Currency, decimal Amount);

/// <summary>The plan of a month (US-PLN-03).</summary>
/// <param name="Kind"><c>past</c>, <c>current</c> or <c>future</c>, decided by the server.</param>
/// <param name="NextMonthKind">The same for the month after it, where a copy would go; <c>null</c> in December 2100.</param>
/// <param name="Items">By expected date, items without a date last, then in the order they were added.</param>
/// <param name="Totals">Per currency; skipped items are not counted.</param>
/// <param name="NotCompared">Planned money in other currencies that a budget does not see.</param>
public sealed record PlanResponse(
    string Month,
    string Kind,
    string? NextMonthKind,
    IReadOnlyList<PlannedItemResponse> Items,
    IReadOnlyList<PlanTotalResponse> Totals,
    IReadOnlyList<PlanWarningResponse> Warnings,
    IReadOnlyList<PlanAmountResponse> NotCompared);
