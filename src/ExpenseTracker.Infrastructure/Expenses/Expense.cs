using ExpenseTracker.Core.Expenses;

namespace ExpenseTracker.Infrastructure.Expenses;

/// <summary>Where an expense came from. Phase 1 has only manual entry; phase 4 adds the others.</summary>
public enum ExpenseSource
{
    Manual,
}

/// <summary>Phase 1 has only confirmed expenses; phase 4 adds pending ones.</summary>
public enum ExpenseStatus
{
    Confirmed,
}

/// <summary>One expense of one user.</summary>
public sealed class Expense
{
    // A random ID, so another record cannot be guessed from a known one.
    public Guid Id { get; init; } = Guid.NewGuid();

    public required string UserId { get; init; }

    /// <summary>Exactly as entered, never rounded (two decimals at most, see <c>AmountRules</c>).</summary>
    public required decimal Amount { get; set; }

    /// <summary>ISO 4217 code. The amount is never converted to another currency.</summary>
    public required string Currency { get; set; }

    /// <summary>
    /// Local time with its offset, for example <c>2026-11-30 23:59 +01:00</c>: it keeps the exact moment
    /// and the date the user saw. Written only through <c>ExpenseDateRules</c>.
    /// </summary>
    public required DateTimeOffset Date { get; set; }

    public required Guid CategoryId { get; set; }

    public Guid? AccountId { get; set; }

    public Guid? CardId { get; set; }

    public required PaymentMethod PaymentMethod { get; set; }

    /// <summary>Empty when there is none.</summary>
    public string Merchant { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string Note { get; set; } = string.Empty;

    /// <summary>
    /// Merchant, description and note in the form used by the search, see <see cref="SearchPattern"/>.
    /// Written whenever one of the three changes.
    /// </summary>
    public required string SearchText { get; set; }

    public ExpenseSource Source { get; init; } = ExpenseSource.Manual;

    public ExpenseStatus Status { get; set; } = ExpenseStatus.Confirmed;

    /// <summary>
    /// Changes with every save, made by the database. A save made with an old version is a lost update
    /// and is refused (US-EXP-03/AC6).
    /// </summary>
    public byte[] Version { get; set; } = [];

    /// <summary>
    /// The order in which expenses were created, made by the database. It is the second sort key, so
    /// expenses with the same date or amount always come in the same order (US-EXP-04/AC11).
    /// </summary>
    public long Sequence { get; private set; }

    /// <summary>UTC moment of creation.</summary>
    public required DateTimeOffset CreatedAt { get; init; }
}
