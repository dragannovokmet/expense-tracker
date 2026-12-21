using System.Globalization;

using ExpenseTracker.Core.Planned;

namespace ExpenseTracker.UnitTests.Planned;

public sealed class PlanSumsTests
{
    private static readonly Guid Bills = Guid.NewGuid();

    private static decimal M(string text) => decimal.Parse(text, CultureInfo.InvariantCulture);

    private static PlanLine Planned(decimal amount, string currency = "BAM") =>
        new(Bills, amount, currency, PlannedState.Planned);

    private static PlanLine Skipped(decimal amount, string currency = "BAM") =>
        new(Bills, amount, currency, PlannedState.Skipped);

    private static PlanLine Paid(decimal amount, decimal paid, string currency = "BAM", string? paidIn = null) =>
        new(Bills, amount, currency, PlannedState.Paid, paid, paidIn ?? currency);

    // TC-PLN-025, boundary values around no difference.
    [Theory]
    [InlineData("122.54", "124.10", "+1.56")]
    [InlineData("122.54", "122.55", "+0.01")]
    [InlineData("122.54", "122.54", "0.00")]
    [InlineData("122.54", "122.53", "-0.01")]
    [InlineData("122.54", "120.98", "-1.56")]
    [InlineData("1000.00", "2234.50", "+1,234.50")]
    public void The_difference_is_paid_minus_planned_with_a_sign(string planned, string paid, string text)
    {
        var difference = PlanSums.Difference(Paid(M(planned), M(paid)));

        Assert.Equal(text, PlanSums.FormatDifference(difference!.Value));
    }

    [Fact]
    public void There_is_no_difference_without_a_payment_or_between_currencies()
    {
        Assert.Null(PlanSums.Difference(Planned(122.54m)));
        Assert.Null(PlanSums.Difference(Skipped(122.54m)));
        Assert.Null(PlanSums.Difference(Paid(300m, 590m, "EUR", paidIn: "BAM")));
    }

    // TC-PLN-026, the three steps: skipped, then not skipped, then paid.
    [Fact]
    public void Still_to_pay_is_the_sum_of_the_planned_items_and_not_planned_minus_paid()
    {
        var kasko = Paid(122.54m, 124.10m);

        Assert.Equal(
            [new PlanTotal("BAM", 422.54m, 124.10m, 300.00m)],
            PlanSums.Of([kasko, Planned(300m), Skipped(50m)]));
        Assert.Equal(
            [new PlanTotal("BAM", 472.54m, 124.10m, 350.00m)],
            PlanSums.Of([kasko, Planned(300m), Planned(50m)]));
        Assert.Equal(
            [new PlanTotal("BAM", 472.54m, 424.10m, 50.00m)],
            PlanSums.Of([kasko, Paid(300m, 300m), Planned(50m)]));
    }

    // TC-PLN-027, equivalence partitioning: an item paid in another currency than planned.
    [Fact]
    public void Sums_are_per_currency_and_the_paid_amount_is_in_the_currency_of_the_expense()
    {
        var totals = PlanSums.Of([Paid(100m, 90m), Planned(50m, "EUR"), Paid(300m, 590m, "EUR", paidIn: "BAM")]);

        Assert.Equal(
            [new PlanTotal("BAM", 100m, 680m, 0m), new PlanTotal("EUR", 350m, 0m, 50m)],
            totals);
    }

    // A currency that only the expense has still gets its row; a currency with only skipped items gets none.
    [Fact]
    public void A_currency_appears_when_money_was_planned_or_paid_in_it()
    {
        var totals = PlanSums.Of([Paid(20m, 39.12m, "EUR", paidIn: "BAM"), Skipped(10m, "USD")]);

        Assert.Equal([new PlanTotal("BAM", 0m, 39.12m, 0m), new PlanTotal("EUR", 20m, 0m, 0m)], totals);
    }

    [Fact]
    public void A_month_without_items_has_no_sums() => Assert.Empty(PlanSums.Of([]));
}
