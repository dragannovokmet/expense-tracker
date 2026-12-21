using System.Globalization;

using ExpenseTracker.Core.Budgets;

namespace ExpenseTracker.UnitTests.Budgets;

public sealed class BudgetTimelineTests
{
    private static readonly Guid Food = Guid.NewGuid();

    private static DateOnly Month(string text) => DateOnly.ParseExact(text, "yyyy-MM", CultureInfo.InvariantCulture);

    private static decimal? Amount(string text) =>
        text == "-" ? null : decimal.Parse(text, CultureInfo.InvariantCulture);

    // "2026-10:1700 2026-12:-" is: 1700 from October, removed from December.
    private static List<BudgetChange> Changes(string entries, Guid? categoryId) =>
        entries.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(entry => entry.Split(':'))
            .Select(parts => new BudgetChange(categoryId, Month(parts[0]), Amount(parts[1])))
            .ToList();

    // TC-BUD-002, state transitions: the timeline table of the test cases, for September 2026 to January 2027.
    [Theory]
    [InlineData("", "- - - - -")]
    [InlineData("2026-10:1700", "- 1700 1700 1700 1700")]
    [InlineData("2026-10:1700 2026-12:1850", "- 1700 1700 1850 1850")]
    [InlineData("2026-10:1700 2027-01:2000 2026-12:1850", "- 1700 1700 1850 2000")]
    [InlineData("2026-10:1700 2026-12:-", "- 1700 1700 - -")]
    [InlineData("2026-10:1700 2026-11:- 2027-01:1800", "- 1700 - - 1800")]
    [InlineData("2026-10:-", "- - - - -")] // 1700 in October, then removed in October
    [InlineData("2026-09:1700 2026-12:2000 2026-10:-", "1700 - - 2000 2000")] // US-BUD-01/AC19
    [InlineData("2026-12:1850 2026-09:1500", "1500 1500 1500 1850 1850")]
    public void The_amount_of_a_month_is_the_last_change_up_to_it(string entries, string expected)
    {
        string[] months = ["2026-09", "2026-10", "2026-11", "2026-12", "2027-01"];

        foreach (var categoryId in new Guid?[] { null, Food })
        {
            var changes = Changes(entries, categoryId);

            Assert.Equal(
                expected.Split(' ').Select(Amount),
                months.Select(month => BudgetTimeline.AmountFor(changes, categoryId, Month(month))));
        }
    }

    // TC-BUD-002 (US-BUD-01/AC3): the overall budget and a category never see each other's changes.
    [Fact]
    public void A_category_budget_does_not_change_the_overall_budget()
    {
        BudgetChange[] changes =
        [
            new(null, Month("2026-10"), 1700m),
            new(Food, Month("2026-11"), 300m),
        ];

        Assert.Equal(1700m, BudgetTimeline.AmountFor(changes, null, Month("2026-11")));
        Assert.Equal(300m, BudgetTimeline.AmountFor(changes, Food, Month("2026-11")));
        Assert.Null(BudgetTimeline.AmountFor(changes, Food, Month("2026-10")));
        Assert.Null(BudgetTimeline.AmountFor(changes, Guid.NewGuid(), Month("2026-11")));
    }

    // TC-BUD-005, decision table: the question table of the test cases. Today is 17 December 2026.
    [Theory]
    [InlineData("", "2026-12", "1500", null)] // the current month
    [InlineData("", "2027-01", "1500", null)] // a later month
    [InlineData("2026-12:1850", "2026-11", "1500", "November 2026")]
    [InlineData("2026-12:1850", "2026-09", "1500", "September 2026 to November 2026")]
    [InlineData("2026-11:1850", "2026-09", "1500", "September 2026 to October 2026")]
    [InlineData("2027-01:1900", "2026-09", "1500", "September 2026 to December 2026")]
    // The range is every month that changes, so it can include the current month and future ones.
    [InlineData("2027-01:1900", "2026-10", "1500", "October 2026 to December 2026")]
    [InlineData("2027-03:1900", "2026-10", "1500", "October 2026 to February 2027")]
    [InlineData("", "2026-09", "1500", "September 2026 and all later months")]
    [InlineData("2026-09:1700 2026-12:1850", "2026-10", "-", "October 2026 to November 2026")]
    [InlineData("2026-09:1700", "2026-10", "-", "October 2026 and all later months")]
    [InlineData("2026-10:1700", "2026-11", "1700", null)] // the amount that is already valid
    [InlineData("2026-10:1700", "2026-09", "-", null)] // a past month without a budget, removed
    // TC-BUD-029: the same amount asks nothing; a month with another amount, or without one, does.
    [InlineData("2026-10:1700", "2026-09", "1700", "September 2026")]
    [InlineData("2026-10:1700 2026-11:1700", "2026-10", "1800", "October 2026")]
    public void A_change_of_past_months_asks_first_and_names_them(
        string entries, string month, string amount, string? months)
    {
        var question = BudgetTimeline.PastMonthsQuestion(
            Changes(entries, null), null, Month(month), Amount(amount), new DateOnly(2026, 12, 17));

        Assert.Equal(months is null ? null : $"This changes past months: {months}. Save it?", question);
    }

    // TC-BUD-004: until when the amount of a month is valid.
    [Theory]
    [InlineData("2026-10", "2026-10")]
    [InlineData("2026-09", "2026-10")]
    [InlineData("2026-11", null)]
    public void An_amount_is_valid_until_the_month_before_the_next_change(string month, string? until)
    {
        var changes = Changes("2026-08:1700 2026-11:2000", null);

        Assert.Equal(
            until is null ? null : Month(until),
            BudgetTimeline.ValidUntil(changes, null, Month(month)));
    }

    // TC-BUD-006 (US-BUD-01/AC15): removing a month without a budget stores nothing.
    [Theory]
    [InlineData("2026-08", false)] // before the first budget
    [InlineData("2026-09", true)]
    [InlineData("2026-10", true)]
    [InlineData("2026-11", false)] // already removed
    [InlineData("2026-12", false)]
    public void Only_a_month_with_a_budget_can_be_removed(string month, bool changesSomething)
    {
        var changes = Changes("2026-09:1700 2026-11:-", null);

        Assert.Equal(changesSomething, BudgetTimeline.RemovalChangesSomething(changes, null, Month(month)));
    }
}
