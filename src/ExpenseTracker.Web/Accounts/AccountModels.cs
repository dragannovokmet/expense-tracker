namespace ExpenseTracker.Web.Accounts;

/// <summary>An account in the list. The number is reduced to its last 4 digits by the API (US-ACC-04/AC16).</summary>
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
/// One account with its full number and its cards. <c>BankCode</c> is set when the bank was recognized.
/// <c>ExpenseCount</c> is how many expenses it has (the form asks before the number of such an account is changed).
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
    IReadOnlyList<CardDetails> Cards,
    int ExpenseCount = 0);

public sealed record CardDetails(
    Guid Id,
    Guid AccountId,
    string Name,
    string Type,
    string Last4,
    bool IsVirtual,
    bool IsArchived);

/// <summary>
/// An account as the form sends it. <c>Type</c> is <c>Bank</c> or <c>Online</c>; <c>Currency</c> is the ISO code.
/// Fields that do not belong to the type are left <c>null</c>, because the API rejects them.
/// </summary>
public sealed record AccountRequest(
    string Type,
    string Name,
    string Currency,
    string? Number,
    string? Country,
    string? BankName,
    string? Provider);

/// <summary>
/// A card as the form sends it. <c>Type</c> is <c>Debit</c>, <c>Credit</c>, <c>Charge</c> or <c>Prepaid</c>.
/// <c>Last4</c> is exactly 4 digits: a full card number is never sent.
/// </summary>
public sealed record CardRequest(string Name, string Last4, string Type, bool IsVirtual);

/// <summary>Which accounts the list asks for. The values are what the API accepts in <c>?status=</c>.</summary>
public enum AccountStatusFilter
{
    Active,
    Archived,
    All,
}

/// <summary>The outcome of loading the account list: the accounts, or a message the page can show.</summary>
public sealed record AccountListResult(IReadOnlyList<AccountSummary> Accounts, string? Error)
{
    public bool Succeeded => Error is null;

    public static AccountListResult Failure(string message) => new([], message);
}

/// <summary>The outcome of loading cards. <c>Succeeded</c> is false when they could not be loaded (an empty list is also a valid answer).</summary>
public sealed record CardListResult(IReadOnlyList<CardDetails> Cards, bool Succeeded);

/// <summary>The outcome of loading one account: the account, or a message. <c>NotFound</c> means it does not exist.</summary>
public sealed record AccountDetailsResult(AccountDetails? Account, string? Error, bool NotFound = false)
{
    public bool Succeeded => Account is not null;
}

/// <summary>
/// The outcome of a change (save, archive, restore, delete): done, or messages for single fields and for the
/// whole form.
/// </summary>
/// <param name="FieldErrors">Messages by field name, as the API names them ("name", "number", "last4"...).</param>
/// <param name="Message">A message for the whole form, for example "This account has expenses. Archive it instead."</param>
/// <param name="ArchivedCategoryId">Set when a new category has the name of an archived one: the one to restore instead.</param>
public sealed record SaveResult(
    bool Succeeded, IReadOnlyDictionary<string, string> FieldErrors, string? Message, Guid? ArchivedCategoryId = null,
    IReadOnlyList<Guid>? RejectedExpenseIds = null)
{
    public static SaveResult Success { get; } = new(true, new Dictionary<string, string>(), null);

    public static SaveResult Failure(string message) => new(false, new Dictionary<string, string>(), message);
}
