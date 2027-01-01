using System.Globalization;

using ExpenseTracker.Core.Planned;

namespace ExpenseTracker.UnitTests.Planned;

public sealed class PlanOperationRulesTests
{
    // Copied from US-PLN-02 and US-PLN-05.
    private const string Closed = "This month is closed.";
    private const string PaidCurrent = "A paid item of the current month cannot be deleted.";
    private const string FutureOnly = "All items can be deleted only in a future month.";
    private const string AlreadyPaid = "This item is already paid.";
    private const string Skipped = "This item is skipped.";

    // TC-PLN-049, decision table: month × operation × state (the operation table of the test cases).
    [Theory]
    [InlineData(MonthKind.Future, null)]
    [InlineData(MonthKind.Current, null)]
    [InlineData(MonthKind.Past, Closed)]
    public void Items_can_be_added_only_to_an_open_month(MonthKind month, string? error) =>
        Assert.Equal(error, PlanOperationRules.Add(month));

    [Theory]
    [InlineData(MonthKind.Future, false, null)]
    [InlineData(MonthKind.Future, true, null)]
    [InlineData(MonthKind.Current, false, null)]
    [InlineData(MonthKind.Current, true, null)]
    [InlineData(MonthKind.Past, false, Closed)]
    [InlineData(MonthKind.Past, true, null)]
    public void In_a_past_month_only_the_note_can_be_changed(MonthKind month, bool onlyNote, string? error) =>
        Assert.Equal(error, PlanOperationRules.Change(month, onlyNote));

    [Theory]
    [InlineData(MonthKind.Future, PlannedState.Planned, null)]
    [InlineData(MonthKind.Future, PlannedState.Skipped, null)]
    [InlineData(MonthKind.Future, PlannedState.Paid, null)]
    [InlineData(MonthKind.Current, PlannedState.Planned, null)]
    [InlineData(MonthKind.Current, PlannedState.Skipped, null)]
    [InlineData(MonthKind.Current, PlannedState.Paid, PaidCurrent)]
    [InlineData(MonthKind.Past, PlannedState.Planned, Closed)]
    [InlineData(MonthKind.Past, PlannedState.Skipped, Closed)]
    [InlineData(MonthKind.Past, PlannedState.Paid, Closed)]
    public void One_item_can_be_deleted_in_an_open_month(MonthKind month, PlannedState state, string? error) =>
        Assert.Equal(error, PlanOperationRules.Delete(month, state));

    [Theory]
    [InlineData(MonthKind.Future, null)]
    [InlineData(MonthKind.Current, FutureOnly)]
    [InlineData(MonthKind.Past, FutureOnly)]
    public void All_items_can_be_deleted_only_in_a_future_month(MonthKind month, string? error) =>
        Assert.Equal(error, PlanOperationRules.DeleteAll(month));

    // TC-PLN-067, TC-PLN-068 (the rule), decision table: which items exist and which the user was asked about.
    [Theory]
    [InlineData("", "", false)]
    [InlineData("", "1", false)]
    [InlineData("1", "1", false)]
    [InlineData("1", "1,2", false)]
    [InlineData("1,2", "2,1", false)]
    [InlineData("1", "", true)]
    [InlineData("1,2", "1", true)]
    [InlineData("1,3", "1,2", true)]
    public void Only_items_from_the_question_are_deleted_together(string existing, string confirmed, bool refused) =>
        Assert.Equal(
            refused ? "An item was added to January 2027 in the meantime. Nothing was deleted." : null,
            PlanOperationRules.DeleteConfirmed(new(2027, 1, 1), Ids(existing), Ids(confirmed)));

    private static List<Guid> Ids(string numbers) =>
        [.. numbers.Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(n => new Guid(int.Parse(n, CultureInfo.InvariantCulture), 0, 0, new byte[8]))];

    // TC-PLN-016, state transitions. With an error the state does not change.
    [Theory]
    [InlineData(PlannedState.Planned, PlannedState.Paid, null)]
    [InlineData(PlannedState.Skipped, PlannedState.Skipped, Skipped)]
    [InlineData(PlannedState.Paid, PlannedState.Paid, AlreadyPaid)]
    public void Pay(PlannedState from, PlannedState to, string? error) =>
        Assert.Equal(new PlanTransition(to, error), PlanOperationRules.Pay(from));

    [Theory]
    [InlineData(PlannedState.Planned, PlannedState.Skipped, null)]
    [InlineData(PlannedState.Skipped, PlannedState.Skipped, null)]
    [InlineData(PlannedState.Paid, PlannedState.Paid, AlreadyPaid)]
    public void Skip(PlannedState from, PlannedState to, string? error) =>
        Assert.Equal(new PlanTransition(to, error), PlanOperationRules.Skip(from));

    [Theory]
    [InlineData(PlannedState.Planned, PlannedState.Planned, null)]
    [InlineData(PlannedState.Skipped, PlannedState.Planned, null)]
    [InlineData(PlannedState.Paid, PlannedState.Paid, AlreadyPaid)]
    public void Undo_skip(PlannedState from, PlannedState to, string? error) =>
        Assert.Equal(new PlanTransition(to, error), PlanOperationRules.UndoSkip(from));

    // TC-PLN-044 (the rule), decision table: the target table of the test cases.
    [Theory]
    [InlineData(MonthKind.Future, "2027-01-01", false, false, null)]
    [InlineData(MonthKind.Future, "2027-01-01", false, true, null)]
    [InlineData(MonthKind.Future, "2027-01-01", true, false, "January 2027 already has a plan.")]
    [InlineData(MonthKind.Future, "2027-01-01", true, true, null)]
    [InlineData(MonthKind.Current, "2026-12-01", false, false, null)]
    [InlineData(MonthKind.Current, "2026-12-01", false, true, FutureOnly)]
    [InlineData(MonthKind.Current, "2026-12-01", true, false, "December 2026 already has a plan.")]
    [InlineData(MonthKind.Current, "2026-12-01", true, true, FutureOnly)]
    [InlineData(MonthKind.Past, "2026-11-01", false, false, Closed)]
    [InlineData(MonthKind.Past, "2026-11-01", true, false, Closed)]
    [InlineData(MonthKind.Past, "2026-11-01", false, true, Closed)]
    [InlineData(MonthKind.Past, "2026-11-01", true, true, Closed)]
    public void Which_month_can_be_copied_into(
        MonthKind kind, string target, bool hasItems, bool replace, string? error) =>
        Assert.Equal(
            error,
            PlanOperationRules.Copy(kind, DateOnly.Parse(target, CultureInfo.InvariantCulture), hasItems, replace));
}
