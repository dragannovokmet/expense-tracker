using Microsoft.AspNetCore.Mvc;

namespace ExpenseTracker.Api.Expenses;

/// <summary>
/// Request to add an expense. The API has no defaults: amount, currency, date, category and payment method
/// must be sent (the defaults of the form are a form feature). <c>Amount</c> is a JSON number with at most two
/// decimals. <c>Currency</c> is an ISO code: <c>BAM</c> (shown as KM), <c>EUR</c>, <c>USD</c> or <c>CAD</c>.
/// <c>Date</c> is local time without an offset, for example <c>2026-03-29T03:00</c>; the server reads it in the
/// user's time zone. <c>PaymentMethod</c> is <c>Cash</c>, <c>Card</c>, <c>MobileWallet</c>, <c>OnlineAccount</c>,
/// <c>BankTransfer</c> or <c>Other</c>. Account, card, merchant, description and note are optional.
/// <para>When changing an expense (<c>PUT</c>) every field is sent again, with the <c>Version</c> that was read with
/// the expense; a request without it is rejected. <c>Version</c> is ignored when adding an expense.</para>
/// </summary>
public sealed record ExpenseRequest(
    decimal? Amount,
    string? Currency,
    string? Date,
    Guid? CategoryId,
    string? PaymentMethod,
    Guid? AccountId,
    Guid? CardId,
    string? Merchant,
    string? Description,
    string? Note,
    byte[]? Version = null);

/// <summary>The planned item an expense paid (US-PLN-02/AC10, AC19). <c>Month</c> is written as <c>2026-12</c>.</summary>
public sealed record LinkedPlanItem(Guid Id, string Description, string Month);

/// <summary>The group an expense is in (US-GRP-02/AC18).</summary>
public sealed record ExpenseGroup(Guid Id, string Name);

/// <param name="Date">With its offset, for example <c>2026-03-29T03:00:00+02:00</c>.</param>
/// <param name="Version">Changes with every save; it is sent back when the expense is changed.</param>
/// <param name="PlannedItem">The planned item this expense paid, or <c>null</c>.</param>
public sealed record ExpenseResponse(
    Guid Id,
    decimal Amount,
    string Currency,
    DateTimeOffset Date,
    Guid CategoryId,
    string PaymentMethod,
    Guid? AccountId,
    Guid? CardId,
    string Merchant,
    string Description,
    string Note,
    byte[] Version,
    LinkedPlanItem? PlannedItem = null,
    ExpenseGroup? Group = null);

/// <summary>
/// The filters, search and sorting of expenses (US-EXP-04), used by the list and by the export (US-CSV-01/AC2).
/// Every filter is optional; filters are combined with "and". Repeat <c>categoryId</c>, <c>paymentMethod</c> and
/// <c>accountId</c> for several values. <c>noAccount=true</c> adds the expenses without an account to the chosen
/// accounts. <c>from</c> and <c>to</c> are local dates and include both days. <c>sort</c> is <c>date</c> (default) or
/// <c>amount</c>; <c>direction</c> is <c>desc</c> (default) or <c>asc</c>.
/// </summary>
public class ExpenseFilterQuery
{
    [FromQuery(Name = "from")]
    public DateOnly? From { get; init; }

    [FromQuery(Name = "to")]
    public DateOnly? To { get; init; }

    [FromQuery(Name = "categoryId")]
    public Guid[] CategoryIds { get; init; } = [];

    [FromQuery(Name = "paymentMethod")]
    public string[] PaymentMethods { get; init; } = [];

    [FromQuery(Name = "accountId")]
    public Guid[] AccountIds { get; init; } = [];

    [FromQuery(Name = "noAccount")]
    public bool NoAccount { get; init; }

    [FromQuery(Name = "minAmount")]
    public decimal? MinAmount { get; init; }

    [FromQuery(Name = "maxAmount")]
    public decimal? MaxAmount { get; init; }

    [FromQuery(Name = "search")]
    public string? Search { get; init; }

    [FromQuery(Name = "sort")]
    public string Sort { get; init; } = "date";

    [FromQuery(Name = "direction")]
    public string Direction { get; init; } = "desc";
}

/// <summary>
/// Parameters of the expense list: the filters and the page. <c>pageSize</c> is 20 (default), 50 or 100.
/// <c>noGroup=true</c> leaves only the expenses that are in no group; it serves adding expenses to a group and is not
/// a filter of the export.
/// </summary>
public sealed class ExpenseListQuery : ExpenseFilterQuery
{
    [FromQuery(Name = "noGroup")]
    public bool NoGroup { get; init; }

    [FromQuery(Name = "page")]
    public int Page { get; init; } = 1;

    [FromQuery(Name = "pageSize")]
    public int PageSize { get; init; } = 20;
}

/// <param name="TotalCount">All expenses that match the filters, not only this page.</param>
/// <param name="Totals">The sum per currency of all expenses that match the filters; currencies are never added together.</param>
public sealed record ExpenseListResponse(
    IReadOnlyList<ExpenseResponse> Items,
    int TotalCount,
    int Page,
    int PageSize,
    IReadOnlyList<CurrencyTotal> Totals);

public sealed record CurrencyTotal(string Currency, decimal Amount);
