namespace ExpenseTracker.ApiTests.Planned;

/// <summary>US-PLN-04: copying a month.</summary>
public sealed class CopyPlannedTests : PlannedApiTestBase
{
    private const string HasPlan = "January 2091 already has a plan.";

    [Test] // TC-PLN-038
    public async Task Only_the_chosen_items_are_copied_as_they_were_planned()
    {
        var bills = await CategoryIdAsync(Me, "Bills");
        var uc = await AddOkAsync(Me, Bank("UC", UcDomestic));
        var card = await AddCardOkAsync(Me, uc, Card("Visa", "4821"));
        var rent = await AddItemAsync(Me, PlanBody(
            December, bills, 600m, description: "Rent", expectedDate: "2090-12-05", paymentMethod: "Card", cardId: card,
            note: "note"));
        var kasko = await AddItemAsync(Me, PlanBody(December, bills));
        var gym = await AddItemAsync(Me, PlanBody(December, bills, 50m, description: "Gym"));
        var gift = await AddItemAsync(Me, PlanBody(December, bills, 80m, description: "Gift"));
        await PayAsync(Me, kasko, 124.10m);
        Assert.That((await SkipAsync(Me, gym.Id)).Status, Is.EqualTo(204));
        var before = (await PlanAsync(Me, December)).Items;

        var copies = await CopyAsync(Me, December, [rent.Id, kasko.Id, gym.Id]);

        var january = (await PlanAsync(Me, January)).Items;
        Assert.That(january.Select(i => (i.Description, i.Amount, i.State, i.ExpenseId, i.ExpectedDate)), Is.EquivalentTo(new[]
        {
            ("Rent", 600m, "Planned", (string?)null, "2091-01-05"),
            ("Kasko insurance", 122.54m, "Planned", (string?)null, (string?)null),
            ("Gym", 50m, "Planned", (string?)null, (string?)null),
        }));
        var copy = january.Single(i => i.Description == "Rent");
        Assert.That(
            (copy.CategoryId, copy.PaymentMethod, copy.AccountId, copy.CardId, copy.Note),
            Is.EqualTo((bills, "Card", uc, card, "note")));
        Assert.That(copies, Has.Count.EqualTo(3));
        Assert.That((await PlanAsync(Me, December)).Items, Is.EqualTo(before));
        Assert.That(before.Select(i => i.Id), Does.Contain(gift.Id));
        Assert.That(await CountExpensesAsync(Me), Is.EqualTo(1));
    }

    [Test] // TC-PLN-039 (API part)
    public async Task The_expected_date_moves_by_one_month()
    {
        var bills = await CategoryIdAsync(Me, "Bills");
        var january = await AddItemAsync(Me, PlanBody("2092-01", bills, expectedDate: "2092-01-31"));
        var december = await AddItemAsync(Me, PlanBody(December, bills, expectedDate: "2090-12-25"));

        Assert.That((await CopyAsync(Me, "2092-01", [january.Id])).Single().ExpectedDate, Is.EqualTo("2092-02-29"));
        Assert.That((await CopyAsync(Me, December, [december.Id])).Single().ExpectedDate, Is.EqualTo("2091-01-25"));
    }

    [Test] // TC-PLN-040 (API part)
    public async Task Without_a_chosen_item_nothing_is_copied()
    {
        await AddItemAsync(Me, PlanBody(December, await CategoryIdAsync(Me, "Bills")));

        await AssertRejectedAsync(await CopyRawAsync(Me, December, null), "itemIds", "Choose at least one item.");
        await AssertRejectedAsync(await CopyRawAsync(Me, December, []), "itemIds", "Choose at least one item.");
        Assert.That(await CountItemsAsync(Me), Is.EqualTo(1));
    }

    [Test] // TC-PLN-041, state: planned, skipped and paid
    public async Task A_month_that_has_a_plan_is_not_changed()
    {
        var bills = await CategoryIdAsync(Me, "Bills");
        var source = await AddItemAsync(Me, PlanBody(December, bills));
        var target = await AddItemAsync(Me, PlanBody(January, bills, 10m));

        await AssertConflictAsync(await CopyRawAsync(Me, December, [source.Id]), HasPlan);
        Assert.That((await SkipAsync(Me, target.Id)).Status, Is.EqualTo(204));
        await AssertConflictAsync(await CopyRawAsync(Me, December, [source.Id]), HasPlan);
        Assert.That((await UndoSkipAsync(Me, target.Id)).Status, Is.EqualTo(204));
        await PayAsync(Me, target);
        await AssertConflictAsync(await CopyRawAsync(Me, December, [source.Id]), HasPlan);
        Assert.That(await CountItemsAsync(Me), Is.EqualTo(2));

        Assert.That((await DeleteItemAsync(Me, target.Id)).Status, Is.EqualTo(204));
        await CopyAsync(Me, December, [source.Id]);
    }

    [Test] // TC-PLN-042
    public async Task Delete_all_and_copy_replaces_the_plan()
    {
        var bills = await CategoryIdAsync(Me, "Bills");
        var first = await AddItemAsync(Me, PlanBody(December, bills, 1m));
        var second = await AddItemAsync(Me, PlanBody(December, bills, 2m));
        await AddItemAsync(Me, PlanBody(December, bills, 3m));
        var paid = await AddItemAsync(Me, PlanBody(January, bills, 4m));
        var five = await AddItemAsync(Me, PlanBody(January, bills, 5m));
        var six = await AddItemAsync(Me, PlanBody(January, bills, 6m));
        await AddItemAsync(Me, PlanBody("2091-02", bills, 7m));
        var expenseId = await PayAsync(Me, paid);

        await CopyAsync(Me, December, [first.Id, second.Id], replace: true, paid.Id, five.Id, six.Id);

        Assert.That((await PlanAsync(Me, January)).Items.Select(i => i.Amount), Is.EqualTo(new[] { 1m, 2m }));
        Assert.That((await PlanAsync(Me, December)).Items, Has.Count.EqualTo(3));
        Assert.That((await PlanAsync(Me, "2091-02")).Items, Has.Count.EqualTo(1));
        Assert.That((await GetExpenseAsync(Me, expenseId)).Status, Is.EqualTo(200));
    }

    [Test] // TC-PLN-043
    public async Task A_replacement_that_fails_keeps_the_old_plan()
    {
        var bills = await CategoryIdAsync(Me, "Bills");
        var source = await AddItemAsync(Me, PlanBody(December, bills, 1m));
        var old = await AddItemAsync(Me, PlanBody(January, bills, 2m));

        await AssertRejectedAsync(
            await CopyRawAsync(Me, December, [source.Id, Guid.NewGuid().ToString()], replace: true, old.Id),
            "itemIds", "Item is not valid.");

        Assert.That((await PlanAsync(Me, January)).Items.Select(i => i.Id), Is.EqualTo(new[] { old.Id }));
        await CopyAsync(Me, December, [source.Id], replace: true, old.Id);
    }

    // TC-PLN-068, error guessing: an item the user was not asked about stops the replacement.
    [Test]
    public async Task A_replacement_changes_nothing_when_an_item_was_added_in_the_meantime()
    {
        const string added = "An item was added to January 2091 in the meantime. Nothing was deleted.";
        var bills = await CategoryIdAsync(Me, "Bills");
        var source = await AddItemAsync(Me, PlanBody(December, bills, 1m));
        var old = await AddItemAsync(Me, PlanBody(January, bills, 2m));
        var late = await AddItemAsync(Me, PlanBody(January, bills, 3m));

        await AssertConflictAsync(await CopyRawAsync(Me, December, [source.Id], replace: true, old.Id), added);
        await AssertConflictAsync(await CopyRawAsync(Me, December, [source.Id], replace: true), added);
        Assert.That((await PlanAsync(Me, January)).Items.Select(i => i.Amount), Is.EqualTo(new[] { 2m, 3m }));

        // Control.
        await CopyAsync(Me, December, [source.Id], replace: true, old.Id, late.Id);
        Assert.That((await PlanAsync(Me, January)).Items.Select(i => i.Amount), Is.EqualTo(new[] { 1m }));
    }

    [Test] // TC-PLN-046
    public async Task Items_that_cannot_be_copied()
    {
        var bills = await CategoryIdAsync(Me, "Bills");
        var other = await NewUserAsync();
        var mine = await AddItemAsync(Me, PlanBody(December, bills));
        var november = await AddItemAsync(Me, PlanBody("2090-11", bills));
        var theirs = await AddItemAsync(other, PlanBody(December, await CategoryIdAsync(other, "Bills")));

        foreach (var wrong in new[] { Guid.NewGuid().ToString(), november.Id, theirs.Id })
        {
            await AssertRejectedAsync(await CopyRawAsync(Me, December, [mine.Id, wrong]), "itemIds", "Item is not valid.");
        }

        Assert.That((await PlanAsync(Me, January)).Items, Is.Empty);
        Assert.That(await CopyAsync(Me, December, [mine.Id, mine.Id]), Has.Count.EqualTo(1));
    }

    [Test] // TC-PLN-047
    public async Task The_last_month_has_no_month_to_copy_to()
    {
        var bills = await CategoryIdAsync(Me, "Bills");
        var last = await AddItemAsync(Me, PlanBody("2100-12", bills));
        var november = await AddItemAsync(Me, PlanBody("2100-11", bills, 1m));

        await AssertRejectedAsync(await CopyRawAsync(Me, "2100-12", [last.Id]), "month", "Month is not valid.");
        await CopyAsync(Me, "2100-11", [november.Id], replace: true, last.Id);
        Assert.That((await PlanAsync(Me, "2100-12")).Items.Select(i => i.Amount), Is.EqualTo(new[] { 1m }));
    }

    [Test] // TC-PLN-048
    public async Task An_item_with_archived_records_is_copied_and_marked()
    {
        var travel = await NewCategoryAsync(Me, "Trips");
        var inAccount = await AddOkAsync(Me, Bank("IN", InDomestic));
        var card = await AddCardOkAsync(Me, inAccount, Card("IN card", "1234"));
        var archived = await AddItemAsync(Me, PlanBody(December, travel, paymentMethod: "Card", cardId: card));
        var active = await AddItemAsync(Me, PlanBody(December, await CategoryIdAsync(Me, "Bills")));
        await ArchiveCategoryAsync(Me, travel);
        Assert.That((await PostActionAsync(Me, inAccount, "archive")).Status, Is.EqualTo(204));

        var copies = await CopyAsync(Me, December, [archived.Id, active.Id]);

        Assert.That(
            (copies[0].CategoryId, copies[0].AccountId, copies[0].CardId, copies[0].CategoryArchived, copies[0].AccountArchived),
            Is.EqualTo((travel, inAccount, card, true, true)));
        Assert.That((copies[1].CategoryArchived, copies[1].AccountArchived, copies[1].CardArchived), Is.EqualTo((false, false, false)));
    }
}
