using ExpenseTracker.Core.Groups;

namespace ExpenseTracker.Infrastructure.Groups;

/// <summary>
/// Expenses that belong together, for example a trip (US-GRP-01). It holds no money of its own: the total is
/// always the sum of its expenses.
/// </summary>
public sealed class Group
{
    // A random ID, so another record cannot be guessed from a known one.
    public Guid Id { get; init; } = Guid.NewGuid();

    public required string UserId { get; init; }

    public required string Name { get; set; }

    /// <summary>The form in which names are compared, see <see cref="GroupRules.NormalizeName"/>.</summary>
    public required string NormalizedName { get; set; }

    /// <summary>Empty when there is none.</summary>
    public string Note { get; set; } = string.Empty;

    /// <summary>The period only describes the group; it decides nothing about its expenses.</summary>
    public DateOnly? PeriodFrom { get; set; }

    public DateOnly? PeriodTo { get; set; }
}
