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
    byte[] Version);

/// <summary>The outcome of loading one expense: the expense, or a message. <c>NotFound</c> means it does not exist.</summary>
public sealed record ExpenseResult(ExpenseDetails? Expense, string? Error, bool NotFound = false);
