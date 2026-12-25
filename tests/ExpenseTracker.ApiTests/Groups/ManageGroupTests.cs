using Dapper;

namespace ExpenseTracker.ApiTests.Groups;

/// <summary>Creating, changing, listing and deleting groups (US-GRP-01).</summary>
[TestFixture]
[Parallelizable(ParallelScope.All)]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class ManageGroupTests : GroupApiTestBase
{
    // TC-GRP-001.
    [Test]
    public async Task A_group_is_created_without_expenses_with_or_without_note_and_period()
    {
        var expense = await SpendAsync(Me, 10m, date: November(2));

        var basket = await AddGroupOkAsync(Me, "Basket");
        var trip = await IdAsync(await AddGroupAsync(Me, Group("Trip to Mostar", "Weekend", "2026-11-01", "2026-11-03")));

        var first = await GroupAsync(Me, basket);
        Assert.That((first.Note, first.From, first.To, first.Expenses.Count), Is.EqualTo(("", (string?)null, (string?)null, 0)));
        var second = await GroupAsync(Me, trip);
        Assert.That((second.Note, second.From, second.To), Is.EqualTo(("Weekend", "2026-11-01", "2026-11-03")));
        Assert.That(second.Expenses, Is.Empty, "the period adds no expense");
        Assert.That(await CountMembershipsAsync(expense), Is.Zero);
    }

    // TC-GRP-002, boundary value analysis and equivalence partitioning, on create and on change.
    [TestCase("", NameRequiredMessage)]
    [TestCase("   ", NameRequiredMessage)]
    [TestCase("123456789012345678901234567890123456789012345678901", NameTooLongMessage)]
    [TestCase("A\tB", LineBreakMessage)]
    [TestCase("A\nB", LineBreakMessage)]
    [TestCase("A\u200BB", InvisibleMessage)]
    public async Task A_name_that_breaks_a_rule_is_rejected_and_nothing_is_saved(string name, string message)
    {
        var id = await AddGroupOkAsync(Me, "Basket");

        await AssertRejectedAsync(await AddGroupAsync(Me, Group(name)), "name", message);
        await AssertRejectedAsync(await ChangeGroupAsync(Me, id, Group(name)), "name", message);

        Assert.That((await GroupsAsync(Me)).Select(g => g.Name), Is.EqualTo(new[] { "Basket" }));
    }

    // TC-GRP-002, control: 50 characters, saved without the spaces around them.
    [Test]
    public async Task A_name_of_50_characters_is_saved_without_the_spaces_around_it()
    {
        const string Fifty = "12345678901234567890123456789012345678901234567890";

        var response = await AddGroupAsync(Me, Group($"  {Fifty}  "));

        Assert.That(response.Status, Is.EqualTo(201), await response.TextAsync());
        Assert.That((await GroupAsync(Me, await IdAsync(response))).Name, Is.EqualTo(Fifty));
    }

    // TC-GRP-003.
    [Test]
    public async Task Names_of_groups_are_unique_for_a_user()
    {
        var other = await NewUserAsync();
        var basket = await AddGroupOkAsync(Me, "Basket");
        var cleaning = await AddGroupOkAsync(Me, "Čišćenje");

        foreach (var response in new[]
        {
            await AddGroupAsync(Me, Group(" basket ")),
            await AddGroupAsync(Me, Group("ciscenje")),
            await ChangeGroupAsync(Me, cleaning, Group("BASKET")),
        })
        {
            Assert.That(response.Status, Is.EqualTo(409), await response.TextAsync());
            Assert.That(await FieldErrorAsync(response, "name"), Is.EqualTo(DuplicateNameMessage));
        }

        Assert.That((await ChangeGroupAsync(Me, basket, Group("basket"))).Status, Is.EqualTo(200), "its own name");
        await AddGroupOkAsync(other, "Basket");
        Assert.That((await DeleteGroupAsync(Me, basket)).Status, Is.EqualTo(204));
        await AddGroupOkAsync(Me, "Basket");
    }

    // TC-GRP-004, boundary value analysis: one day, two days, one open side, 1000 characters.
    [TestCase("2026-11-01", "2026-11-01")]
    [TestCase("2026-11-01", "2026-11-02")]
    [TestCase("2026-11-01", null)]
    [TestCase(null, "2026-11-02")]
    public async Task A_note_of_1000_characters_and_a_period_within_the_rules_are_saved(string? from, string? to)
    {
        var note = new string('a', 1000);

        var response = await AddGroupAsync(Me, Group("Trip", note, from, to));

        Assert.That(response.Status, Is.EqualTo(201), await response.TextAsync());
        var group = await GroupAsync(Me, await IdAsync(response));
        Assert.That((group.Note, group.From, group.To), Is.EqualTo((note, from, to)));
    }

    // TC-GRP-004.
    [TestCase("2026-11-02", "2026-11-01", "period", PeriodMessage)]
    [TestCase("2026-02-30", null, "from", DateNotValidMessage)]
    [TestCase(null, "abc", "to", DateNotValidMessage)]
    public async Task A_period_that_breaks_a_rule_is_rejected(string? from, string? to, string field, string message)
    {
        await AssertRejectedAsync(await AddGroupAsync(Me, Group("Trip", from: from, to: to)), field, message);

        Assert.That(await GroupsAsync(Me), Is.Empty);
    }

    // TC-GRP-004.
    [Test]
    public async Task A_note_of_1001_characters_is_rejected()
    {
        await AssertRejectedAsync(
            await AddGroupAsync(Me, Group("Trip", new string('a', 1001))), "note", NoteTooLongMessage);
    }

    // TC-GRP-005.
    [Test]
    public async Task A_changed_group_keeps_its_expenses_and_the_period_decides_nothing()
    {
        var id = await IdAsync(await AddGroupAsync(Me, Group("Basket", "Weekly", "2026-11-01", "2026-11-02")));
        var bingo = await BingoAsync();
        var pharmacy = await PharmacyAsync();
        await PutInOkAsync(Me, id, bingo, pharmacy);

        var changed = await ChangeGroupAsync(Me, id, Group("Big basket", "Monthly", "2026-11-20", "2026-11-21"));

        Assert.That(changed.Status, Is.EqualTo(200), await changed.TextAsync());
        var group = await GroupAsync(Me, id);
        Assert.That((group.Name, group.Note, group.From, group.To),
            Is.EqualTo(("Big basket", "Monthly", "2026-11-20", "2026-11-21")));
        Assert.That(group.Totals, Is.EqualTo(new[] { new Sum("BAM", 60.58m) }));
        Assert.That(await CountMembershipsAsync(bingo, pharmacy), Is.EqualTo(2), "both are outside the new period");

        await PutInOkAsync(Me, id, await SpendAsync(Me, 10m, date: November(5)));
        Assert.That((await ChangeGroupAsync(Me, id, Group("Big basket"))).Status, Is.EqualTo(200));

        group = await GroupAsync(Me, id);
        Assert.That((group.Note, group.From, group.To, group.Expenses.Count),
            Is.EqualTo(("", (string?)null, (string?)null, 3)));
        Assert.That(group.Totals, Is.EqualTo(new[] { new Sum("BAM", 70.58m) }));
    }

    // TC-GRP-006.
    [Test]
    public async Task Deleting_a_group_keeps_its_expenses_which_can_join_another_group()
    {
        var bingo = await BingoAsync();
        var pharmacy = await PharmacyAsync();
        var other = await SpendAsync(Me, 5m);
        var basket = await AddGroupOkAsync(Me, "Basket");
        var trip = await AddGroupOkAsync(Me, "Trip");
        await PutInOkAsync(Me, basket, bingo, pharmacy);
        await PutInOkAsync(Me, trip, other);
        var before = await (await GetExpenseAsync(Me, bingo)).TextAsync();

        Assert.That((await DeleteGroupAsync(Me, basket)).Status, Is.EqualTo(204));

        Assert.That((await GetGroupAsync(Me, basket)).Status, Is.EqualTo(404));
        Assert.That(await CountExpensesAsync(Me), Is.EqualTo(3));
        Assert.That(await CountMembershipsAsync(bingo, pharmacy), Is.Zero);
        Assert.That(await GroupOfAsync(Me, bingo), Is.Null);
        var after = await (await GetExpenseAsync(Me, bingo)).TextAsync();
        Assert.That(after, Is.EqualTo(before.Replace($$"""{"id":"{{basket}}","name":"Basket"}""", "null")));
        Assert.That((await GroupAsync(Me, trip)).Expenses.Select(e => e.Id), Is.EqualTo(new[] { other }));
        await PutInOkAsync(Me, trip, bingo, pharmacy);
    }

    // TC-GRP-009.
    [Test]
    public async Task Groups_are_sorted_by_name_with_their_number_of_expenses_and_totals()
    {
        var zoo = await AddGroupOkAsync(Me, "zoo");
        await AddGroupOkAsync(Me, "Čaj");
        await AddGroupOkAsync(Me, "Other");
        var banana = await AddGroupOkAsync(Me, "Banana");
        await PutInOkAsync(Me, zoo, await SpendAsync(Me, 10m), await SpendAsync(Me, 5m, "EUR"));
        await PutInOkAsync(Me, banana, await SpendAsync(Me, 1234.50m));

        var groups = await GroupsAsync(Me);

        Assert.That(groups.Select(g => g.Name), Is.EqualTo(new[] { "Banana", "Čaj", "Other", "zoo" }));
        Assert.That(groups.Select(g => g.ExpenseCount), Is.EqualTo(new[] { 1, 0, 0, 2 }));
        Assert.That(groups[0].Totals, Is.EqualTo(new[] { new Sum("BAM", 1234.50m) }));
        Assert.That(groups[1].Totals, Is.Empty);
        Assert.That(groups[3].Totals, Is.EqualTo(new[] { new Sum("BAM", 10m), new Sum("EUR", 5m) }));
    }

    // TC-GRP-011.
    [Test]
    public async Task A_deleted_group_answers_404_to_every_change()
    {
        var expense = await SpendAsync(Me, 10m);
        var deleted = await AddGroupOkAsync(Me, "Basket");
        var existing = await AddGroupOkAsync(Me, "Trip");
        Assert.That((await DeleteGroupAsync(Me, deleted)).Status, Is.EqualTo(204));

        Assert.That((await ChangeGroupAsync(Me, deleted, Group("Basket 2"))).Status, Is.EqualTo(404));
        Assert.That((await DeleteGroupAsync(Me, deleted)).Status, Is.EqualTo(404));
        Assert.That((await PutInAsync(Me, deleted, expense)).Status, Is.EqualTo(404));
        Assert.That(await CountMembershipsAsync(expense), Is.Zero);
        Assert.That((await TakeOutAsync(Me, deleted, expense)).Status, Is.EqualTo(404));

        Assert.That((await ChangeGroupAsync(Me, existing, Group("Trip 2"))).Status, Is.EqualTo(200));
        await PutInOkAsync(Me, existing, expense);
        Assert.That((await DeleteGroupAsync(Me, existing)).Status, Is.EqualTo(204));
    }

    // TC-GRP-007, decision table: own group (control) and another user's, for every operation.
    [Test]
    public async Task A_group_of_another_user_cannot_be_read_or_changed()
    {
        var other = await NewUserAsync();
        var theirExpense = await SpendAsync(other, 7m);
        var theirs = await AddGroupOkAsync(other, "Theirs");
        await PutInOkAsync(other, theirs, theirExpense);
        var mine = await AddGroupOkAsync(Me, "Mine");
        var expense = await SpendAsync(Me, 10m);

        Assert.That((await GroupsAsync(Me)).Select(g => g.Name), Is.EqualTo(new[] { "Mine" }));

        Assert.That((await GetGroupAsync(Me, mine)).Status, Is.EqualTo(200));
        Assert.That((await ChangeGroupAsync(Me, mine, Group("Mine 2"))).Status, Is.EqualTo(200));
        await PutInOkAsync(Me, mine, expense);
        Assert.That((await TakeOutAsync(Me, mine, expense)).Status, Is.EqualTo(204));
        Assert.That((await DeleteGroupAsync(Me, mine)).Status, Is.EqualTo(204));

        Assert.That((await GetGroupAsync(Me, theirs)).Status, Is.EqualTo(404));
        Assert.That((await ChangeGroupAsync(Me, theirs, Group("Taken"))).Status, Is.EqualTo(404));
        Assert.That((await ChangeGroupAsync(Me, theirs, Group(""))).Status, Is.EqualTo(404), "before validation");
        Assert.That((await PutInAsync(Me, theirs, expense)).Status, Is.EqualTo(404));
        Assert.That((await TakeOutAsync(Me, theirs, theirExpense)).Status, Is.EqualTo(404));
        Assert.That((await DeleteGroupAsync(Me, theirs)).Status, Is.EqualTo(404));

        await using var db = await OpenDatabaseAsync();
        Assert.That(
            await db.QuerySingleAsync<string>("SELECT Name FROM [Groups] WHERE Id = @Id", new { Id = Guid.Parse(theirs) }),
            Is.EqualTo("Theirs"));
        Assert.That(await CountMembershipsAsync(theirExpense), Is.EqualTo(1));
        Assert.That(await CountMembershipsAsync(expense), Is.Zero);
    }
}
