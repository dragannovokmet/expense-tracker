using ExpenseTracker.Core.Expenses;
using ExpenseTracker.Core.Planned;

namespace ExpenseTracker.Infrastructure.Planned;

/// <summary>
/// Money the user expects to spend in a month (US-PLN-01). It is not an expense: reports and budgets do not count it.
/// When it is paid, it is linked to the real expense.
/// </summary>
public sealed class PlannedExpense
{
    // A random ID, so another record cannot be guessed from a known one.
    public Guid Id { get; init; } = Guid.NewGuid();

    public required string UserId { get; init; }

    /// <summary>The first day of the planned month. It cannot be changed.</summary>
    public required DateOnly Month { get; init; }

    /// <summary>A day of <see cref="Month"/>, or <c>null</c>. A date without a time of day.</summary>
    public DateOnly? ExpectedDate { get; set; }

    /// <summary>The planned amount. Paying does not change it.</summary>
    public required decimal Amount { get; set; }

    /// <summary>ISO 4217 code.</summary>
    public required string Currency { get; set; }

    public required Guid CategoryId { get; set; }

    /// <summary>Optional here, unlike on an expense. Without it there is no account and no card.</summary>
    public PaymentMethod? PaymentMethod { get; set; }

    public Guid? AccountId { get; set; }

    public Guid? CardId { get; set; }

    public required string Description { get; set; }

    /// <summary>Empty when there is none.</summary>
    public string Note { get; set; } = string.Empty;

    public PlannedState State { get; set; } = PlannedState.Planned;

    /// <summary>The expense that paid the item. It is set exactly when the state is paid.</summary>
    public Guid? ExpenseId { get; set; }

    /// <summary>Changes with every save, made by the database (US-PLN-05/AC11).</summary>
    public byte[] Version { get; set; } = [];

    /// <summary>The order in which items were added, made by the database (US-PLN-03/AC16).</summary>
    public long Sequence { get; private set; }
}
