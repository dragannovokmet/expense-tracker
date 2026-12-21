using System.Globalization;

namespace ExpenseTracker.Core.Planned;

/// <summary>A planned item, reduced to what the sums and the comparison with the budget need.</summary>
/// <param name="CategoryId">The category of the item.</param>
/// <param name="Amount">The planned amount.</param>
/// <param name="Currency">The currency of the planned amount.</param>
/// <param name="State">The state of the item.</param>
/// <param name="PaidAmount">The amount of the linked expense; <c>null</c> when the item is not paid.</param>
/// <param name="PaidCurrency">The currency of the linked expense.</param>
public sealed record PlanLine(
    Guid CategoryId,
    decimal Amount,
    string Currency,
    PlannedState State,
    decimal? PaidAmount = null,
    string? PaidCurrency = null);

/// <summary>The sums of one currency (US-PLN-03/AC2, AC3).</summary>
public sealed record PlanTotal(string Currency, decimal Planned, decimal Paid, decimal StillToPay);

/// <summary>The sums of a month, never mixing currencies. Skipped items are not counted.</summary>
public static class PlanSums
{
    /// <summary>
    /// Planned is the planned amount of planned and paid items. Paid is the amount of the linked expenses, in the
    /// currency of the expense. Still to pay is the sum of the items that are not paid yet, not planned minus paid:
    /// paying more than planned must not make the rest look smaller. Currencies come in the order of their ISO codes.
    /// </summary>
    public static IReadOnlyList<PlanTotal> Of(IReadOnlyCollection<PlanLine> lines)
    {
        var counted = lines.Where(line => line.State != PlannedState.Skipped).ToList();
        var paid = counted.Where(line => line.State == PlannedState.Paid && line.PaidCurrency is not null).ToList();

        return counted.Select(line => line.Currency)
            .Concat(paid.Select(line => line.PaidCurrency!))
            .Distinct()
            .Order(StringComparer.Ordinal)
            .Select(currency => new PlanTotal(
                currency,
                counted.Where(line => line.Currency == currency).Sum(line => line.Amount),
                paid.Where(line => line.PaidCurrency == currency).Sum(line => line.PaidAmount ?? 0m),
                counted.Where(line => line.Currency == currency && line.State == PlannedState.Planned)
                    .Sum(line => line.Amount)))
            .ToList();
    }

    /// <summary>
    /// Paid minus planned: positive when more was paid than planned. <c>null</c> when the item is not paid, or was
    /// paid in another currency (US-PLN-03/AC4).
    /// </summary>
    public static decimal? Difference(PlanLine line) =>
        line.State == PlannedState.Paid && line.PaidAmount is { } paid && line.PaidCurrency == line.Currency
            ? paid - line.Amount
            : null;

    /// <summary>For example <c>+1.56</c>, <c>-1.56</c>, <c>0.00</c> and <c>+1,234.50</c>.</summary>
    public static string FormatDifference(decimal difference) =>
        (difference > 0 ? "+" : string.Empty) + difference.ToString("N2", CultureInfo.InvariantCulture);
}
