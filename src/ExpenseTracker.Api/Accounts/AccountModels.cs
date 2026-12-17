namespace ExpenseTracker.Api.Accounts;

/// <summary>
/// Request to add or change an account. Values may be missing; the rules from Core report what is wrong.
/// <c>Type</c> is <c>Bank</c> or <c>Online</c>; <c>Currency</c> is an ISO 4217 code (<c>BAM</c> is shown as KM).
/// </summary>
public sealed record AccountRequest(
    string? Type,
    string? Name,
    string? Currency,
    string? Number,
    string? Country,
    string? BankName,
    string? Provider);

/// <summary>An account in the list. The number is reduced to its last 4 digits (US-ACC-04/AC16).</summary>
public sealed record AccountSummary(
    Guid Id,
    string Type,
    string Name,
    string Currency,
    string? Country,
    string? BankName,
    string? Provider,
    string? NumberLast4,
    bool IsArchived);

/// <summary>
/// One account with its full number. <c>BankCode</c> is set when the bank was recognized. <c>ExpenseCount</c> is how many
/// expenses the account has: the web app asks for a confirmation before the number of such an account is changed.
/// </summary>
public sealed record AccountDetails(
    Guid Id,
    string Type,
    string Name,
    string Currency,
    string? Number,
    string? Country,
    string? BankCode,
    string? BankName,
    string? Provider,
    bool IsArchived,
    IReadOnlyList<CardResponse> Cards,
    int ExpenseCount);

public sealed record BankResponse(string Code, string Name);
