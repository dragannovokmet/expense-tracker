namespace ExpenseTracker.Api.Accounts;

/// <summary>
/// Request to add or change a card. <c>Type</c> is <c>Debit</c> (when missing), <c>Credit</c>, <c>Charge</c> or
/// <c>Prepaid</c>. <c>Last4</c> is exactly 4 digits: a full card number is never accepted.
/// <c>AccountId</c> is only checked when changing a card: it must be the card's own account.
/// </summary>
public sealed record CardRequest(string? Name, string? Last4, string? Type, bool IsVirtual, Guid? AccountId);

public sealed record CardResponse(
    Guid Id,
    Guid AccountId,
    string Name,
    string Type,
    string Last4,
    bool IsVirtual,
    bool IsArchived);
