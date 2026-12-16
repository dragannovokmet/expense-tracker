namespace ExpenseTracker.Api.Expenses;

/// <summary>
/// Request to add an expense. The API has no defaults: amount, currency, date, category and payment method
/// must be sent (the defaults of the form are a form feature). <c>Amount</c> is a JSON number with at most two
/// decimals. <c>Currency</c> is an ISO code: <c>BAM</c> (shown as KM), <c>EUR</c>, <c>USD</c> or <c>CAD</c>.
/// <c>Date</c> is local time without an offset, for example <c>2026-03-29T03:00</c>; the server reads it in the
/// user's time zone. <c>PaymentMethod</c> is <c>Cash</c>, <c>Card</c>, <c>MobileWallet</c>, <c>OnlineAccount</c>,
/// <c>BankTransfer</c> or <c>Other</c>. Account, card, merchant, description and note are optional.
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
    string? Note);

/// <param name="Date">With its offset, for example <c>2026-03-29T03:00:00+02:00</c>.</param>
/// <param name="Version">Changes with every save; it is sent back when the expense is changed.</param>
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
    byte[] Version);
