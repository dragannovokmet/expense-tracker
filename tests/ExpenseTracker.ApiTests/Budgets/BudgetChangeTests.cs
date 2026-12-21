namespace ExpenseTracker.ApiTests.Budgets;

/// <summary>US-BUD-01: from which month on an amount is valid, what changes and removals do, and whose budgets are read.</summary>
public sealed class BudgetChangeTests : BudgetApiTestBase
{
    // TC-BUD-001 (AC1), boundary values: the month before has no budget, the month itself and later ones have it.
    [Test]
    public async Task A_budget_is_valid_from_its_month_on_and_not_before()
    {
        await SetOkAsync(Me, "2026-10", 1700m);

        Assert.That(
            await OverallAsync(Me, "2026-09", "2026-10", "2026-11", "2027-10"),
            Is.EqualTo(new decimal?[] { null, 1700m, 1700m, 1700m }));
        Assert.That(await StoredAmountsAsync(Me), Is.EqualTo(new decimal?[] { 1700.00m }));
    }

    // TC-BUD-003 (AC2): a change leaves earlier months, and the same month set again is changed, not doubled.
    [Test]
    public async Task A_changed_budget_does_not_change_earlier_months()
    {
        await SetOkAsync(Me, "2026-09", 1700m);
        await SetOkAsync(Me, "2026-11", 1850m);

        Assert.That(
            await OverallAsync(Me, "2026-09", "2026-10", "2026-11", "2026-12"),
            Is.EqualTo(new decimal?[] { 1700m, 1700m, 1850m, 1850m }));

        await SetOkAsync(Me, "2026-11", 1900m);

        Assert.That(await OverallAsync(Me, "2026-10", "2026-11"), Is.EqualTo(new decimal?[] { 1700m, 1900m }));
        Assert.That(await StoredAmountsAsync(Me), Is.EqualTo(new decimal?[] { 1700m, 1900m }));
    }

    // TC-BUD-004 (AC4).
    [Test]
    public async Task A_change_entered_for_a_later_month_stays()
    {
        await SetOkAsync(Me, "2026-08", 1700m);
        await SetOkAsync(Me, "2026-11", 2000m);
        await SetOkAsync(Me, "2026-10", 1850m);

        Assert.That(
            await OverallAsync(Me, "2026-09", "2026-10", "2026-11"),
            Is.EqualTo(new decimal?[] { 1700m, 1850m, 2000m }));
    }

    // TC-BUD-006 (AC6, AC15), state transitions.
    [Test]
    public async Task Removing_a_budget_ends_it_from_that_month_on()
    {
        await SetOkAsync(Me, "2026-09", 1700m);

        await RemoveOkAsync(Me, "2026-11");
        await RemoveOkAsync(Me, "2026-11");

        Assert.That(
            await OverallAsync(Me, "2026-09", "2026-10", "2026-11", "2026-12"),
            Is.EqualTo(new decimal?[] { 1700m, 1700m, null, null }));

        await SetOkAsync(Me, "2026-12", 1800m);

        Assert.That(await OverallAsync(Me, "2026-11", "2026-12"), Is.EqualTo(new decimal?[] { null, 1800m }));
    }

    // TC-BUD-006 (AC15): removing a month before the first budget stores nothing, so an earlier amount reaches it.
    [Test]
    public async Task Removing_a_month_without_a_budget_stores_nothing()
    {
        await SetOkAsync(Me, "2026-09", 1700m);

        await RemoveOkAsync(Me, "2026-08");

        Assert.That(await StoredAmountsAsync(Me), Is.EqualTo(new decimal?[] { 1700m }));
        await SetOkAsync(Me, "2026-07", 1500m);
        Assert.That(await OverallAsync(Me, "2026-08"), Is.EqualTo(new decimal?[] { 1500m }));
    }

    // TC-BUD-029 (AC18): the same amount is stored as a change, so a change of an earlier month ends there.
    [Test]
    public async Task The_amount_that_is_already_valid_can_be_set_again()
    {
        await SetOkAsync(Me, "2026-10", 1700m);

        await SetOkAsync(Me, "2026-11", 1700m);
        await SetOkAsync(Me, "2026-10", 1800m);

        Assert.That(await OverallAsync(Me, "2026-10", "2026-11"), Is.EqualTo(new decimal?[] { 1800m, 1700m }));
    }

    // TC-BUD-030 (AC19), state transitions.
    [Test]
    public async Task Removing_a_budget_keeps_a_later_change()
    {
        await SetOkAsync(Me, "2026-09", 1700m);
        await SetOkAsync(Me, "2026-12", 2000m);

        await RemoveOkAsync(Me, "2026-10");

        Assert.That(
            await OverallAsync(Me, "2026-09", "2026-10", "2026-11", "2026-12", "2027-01"),
            Is.EqualTo(new decimal?[] { 1700m, null, null, 2000m, 2000m }));
    }

    // TC-BUD-008 (AC3, AC8).
    [Test]
    public async Task Overall_and_category_budgets_are_independent()
    {
        var food = await CategoryIdAsync(Me, "Food");
        var fuel = await CategoryIdAsync(Me, "Fuel");
        await SetOkAsync(Me, "2026-10", 1700m);
        await SetOkAsync(Me, "2026-10", 1000m, food);
        await SetOkAsync(Me, "2026-10", 900m, fuel);

        await SetOkAsync(Me, "2026-10", 1100m, food);

        var changed = await BudgetAsync(Me, "2026-10");
        Assert.That(changed.Overall.Amount, Is.EqualTo(1700m));
        Assert.That(changed["Food"].Amount, Is.EqualTo(1100m));
        Assert.That(changed["Fuel"].Amount, Is.EqualTo(900m));

        await RemoveOkAsync(Me, "2026-10", food);

        var removed = await BudgetAsync(Me, "2026-10");
        Assert.That(removed.Overall.Amount, Is.EqualTo(1700m));
        Assert.That(removed.Names, Is.EqualTo(new[] { "Fuel" }));
        Assert.That(removed["Fuel"].Amount, Is.EqualTo(900m));
    }

    // TC-BUD-011 (AC11), two users: the answer, also its list of changes, has only the user's own budgets.
    [Test]
    public async Task A_user_sees_only_their_own_budgets_and_changes()
    {
        var other = await NewUserAsync();
        var otherFood = await CategoryIdAsync(other, "Food");
        var food = await CategoryIdAsync(Me, "Food");
        await SetOkAsync(Me, "2026-10", 1700m);
        await SetOkAsync(other, "2026-10", 900m);
        await SetOkAsync(other, "2026-09", 300m, otherFood);

        var mine = await BudgetAsync(Me, "2026-10");

        Assert.That(mine.Overall.Amount, Is.EqualTo(1700m));
        Assert.That(mine.Categories, Is.Empty);
        Assert.That(mine.Changes, Is.EqualTo(new[] { new Change(null, "2026-10", 1700m) }));
        Assert.That((await BudgetAsync(other, "2026-10")).Overall.Amount, Is.EqualTo(900m));

        // The control: the user's own category is accepted and appears in the changes.
        await SetOkAsync(Me, "2026-10", 200m, food);
        Assert.That((await BudgetAsync(Me, "2026-10")).Changes, Has.Count.EqualTo(2));
    }
}
