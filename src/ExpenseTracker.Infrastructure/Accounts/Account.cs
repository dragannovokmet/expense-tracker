using ExpenseTracker.Core.Accounts;

namespace ExpenseTracker.Infrastructure.Accounts;

/// <summary>A bank account or an online account of one user.</summary>
public sealed class Account
{
    // A random ID, so another record cannot be guessed from a known one.
    public Guid Id { get; init; } = Guid.NewGuid();

    public required string UserId { get; init; }

    /// <summary>Cannot change after saving (US-ACC-05/AC7).</summary>
    public required AccountType Type { get; init; }

    public required string Name { get; set; }

    /// <summary>The form in which names are compared, see <see cref="AccountRules.NormalizeName"/>.</summary>
    public required string NormalizedName { get; set; }

    /// <summary>ISO 4217 code.</summary>
    public required string Currency { get; set; }

    /// <summary>An IBAN without separators; <c>null</c> for an online account.</summary>
    public string? Number { get; set; }

    public string? Country { get; set; }

    /// <summary>Set only when the bank is in the catalog.</summary>
    public string? BankCode { get; set; }

    /// <summary>From the catalog, or typed by the user.</summary>
    public string? BankName { get; set; }

    /// <summary>Only for an online account.</summary>
    public string? Provider { get; set; }

    public bool IsArchived { get; set; }
}
