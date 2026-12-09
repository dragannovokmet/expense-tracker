using ExpenseTracker.Core.Accounts;

namespace ExpenseTracker.Infrastructure.Accounts;

/// <summary>A card of one account. Only the last 4 digits are stored, never the card number.</summary>
public sealed class Card
{
    public Guid Id { get; init; } = Guid.NewGuid();

    /// <summary>A card cannot move to another account (US-ACC-03/AC8).</summary>
    public required Guid AccountId { get; init; }

    public required string Name { get; set; }

    public required string Last4 { get; set; }

    public required CardType Type { get; set; }

    public bool IsVirtual { get; set; }

    public bool IsArchived { get; set; }
}
