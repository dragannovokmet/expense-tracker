using Microsoft.AspNetCore.Components.Authorization;

namespace ExpenseTracker.Web.Expenses;

/// <summary>
/// An expense as the form sends it. <c>Date</c> is local time without an offset (<c>2026-11-30T23:59</c>); the server
/// reads it in the user's time zone. <c>Currency</c> is the ISO code (<c>BAM</c> is shown as KM). <c>Version</c> is the
/// one read with the expense; a new expense has none.
/// </summary>
public sealed record ExpenseRequest(
    decimal Amount,
    string Currency,
    string Date,
    Guid CategoryId,
    string PaymentMethod,
    Guid? AccountId,
    Guid? CardId,
    string? Merchant,
    string? Description,
    string? Note,
    byte[]? Version = null);

/// <summary>An expense as the API sends it. <c>Date</c> has its offset; the form shows the local time.</summary>
public sealed record ExpenseDetails(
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
    LinkedGroup? Group = null);

/// <summary>The group an expense is in.</summary>
public sealed record LinkedGroup(Guid Id, string Name);

/// <summary>The planned item an expense paid. <c>Month</c> is written as <c>2026-12</c>.</summary>
public sealed record LinkedPlanItem(Guid Id, string Description, string Month);

/// <summary>
/// The values the form of a new expense starts with, when it pays a planned item. <c>Hints</c> says, per field name,
/// why a value of the item was left out.
/// </summary>
public sealed record ExpenseDraft(
    decimal Amount,
    string Currency,
    Guid? CategoryId,
    string PaymentMethod,
    Guid? AccountId,
    Guid? CardId,
    string Description,
    string Note,
    IReadOnlyDictionary<string, string> Hints);

/// <summary>The outcome of loading one expense: the expense, or a message. <c>NotFound</c> means it does not exist.</summary>
public sealed record ExpenseResult(ExpenseDetails? Expense, string? Error, bool NotFound = false);

/// <summary>One sum of the filtered expenses in one currency; currencies are never added together.</summary>
public sealed record CurrencyTotal(string Currency, decimal Amount);

/// <summary>One page of the expense list, with the count and the sums of all expenses that match the filters.</summary>
public sealed record ExpenseListResponse(
    IReadOnlyList<ExpenseDetails> Items,
    int TotalCount,
    int Page,
    int PageSize,
    IReadOnlyList<CurrencyTotal> Totals);

/// <summary>The outcome of loading a page of the list: the page, or a message the page can show.</summary>
public sealed record ExpenseListResult(ExpenseListResponse? List, string? Error);

/// <summary>The exported file, or the message why there is none.</summary>
public sealed record ExpenseExportResult(byte[]? Content, string? FileName, string? Error);

/// <summary>
/// What the list asks for: the filters, the order, and the page. <c>Sort</c> is <c>date</c> or <c>amount</c>,
/// <c>Direction</c> is <c>desc</c> or <c>asc</c>, as the API names them.
/// </summary>
public sealed record ExpenseListQuery(
    DateOnly? From,
    DateOnly? To,
    IReadOnlyList<Guid> CategoryIds,
    IReadOnlyList<string> PaymentMethods,
    IReadOnlyList<Guid> AccountIds,
    bool NoAccount,
    decimal? MinAmount,
    decimal? MaxAmount,
    string Search,
    string Sort,
    string Direction,
    int Page,
    int PageSize)
{
    public static ExpenseListQuery Default { get; } =
        new(null, null, [], [], [], false, null, null, string.Empty, "date", "desc", 1, 20);

    /// <summary>Sorting and the page size are not filters: "No expenses yet." depends only on the filters.</summary>
    public bool HasFilters => ActiveFilterCount > 0;

    /// <summary>
    /// How many kinds of filters are in use, not how many values: a period with both days is one, and two categories
    /// are one (US-EXP-04/AC28). "No account" belongs to the accounts.
    /// </summary>
    public int ActiveFilterCount =>
        new[]
        {
            From is not null || To is not null,
            MinAmount is not null || MaxAmount is not null,
            !string.IsNullOrWhiteSpace(Search),
            CategoryIds.Count > 0,
            PaymentMethods.Count > 0,
            AccountIds.Count > 0 || NoAccount,
        }.Count(inUse => inUse);

    /// <summary>The same sorting and page size, without any filter, on page 1.</summary>
    public ExpenseListQuery WithoutFilters() =>
        Default with { Sort = Sort, Direction = Direction, PageSize = PageSize };
}

/// <summary>
/// The list the user last asked for. It lives as long as the page is open, so after changing or deleting an expense
/// the list comes back as it was, on the same page (US-EXP-04/AC21 keeps page 2 open when it still has expenses).
/// </summary>
public sealed class ExpenseListState : IDisposable
{
    private readonly AuthenticationStateProvider _auth;

    // A scoped service lives as long as the open app. Signing out normally reloads the page, but a session that ends
    // by itself (the API answers 401) only changes the sign-in state. Whoever signs in next must not inherit the
    // filters of the previous user, so every change of the sign-in state starts the list from the beginning.
    public ExpenseListState(AuthenticationStateProvider auth)
    {
        _auth = auth;
        _auth.AuthenticationStateChanged += OnAuthenticationStateChanged;
    }

    public ExpenseListQuery Query { get; set; } = ExpenseListQuery.Default;

    public void Dispose() => _auth.AuthenticationStateChanged -= OnAuthenticationStateChanged;

    private void OnAuthenticationStateChanged(Task<AuthenticationState> state) => Query = ExpenseListQuery.Default;
}
