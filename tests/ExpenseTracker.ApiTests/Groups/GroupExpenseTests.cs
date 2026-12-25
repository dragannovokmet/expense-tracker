namespace ExpenseTracker.ApiTests.Groups;

/// <summary>Expenses in a group (US-GRP-02).</summary>
[TestFixture]
[Parallelizable(ParallelScope.All)]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class GroupExpenseTests : GroupApiTestBase
{
    // TC-GRP-012.
    [Test]
    public async Task The_group_lists_the_added_expenses_and_their_total()
    {
        var bingo = await BingoAsync();
        var pharmacy = await PharmacyAsync();
        var notAdded = await SpendAsync(Me, 100m);
        var basket = await AddGroupOkAsync(Me, "Basket");
        var before = await StoredExpenseAsync(bingo);

        await PutInOkAsync(Me, basket, bingo, pharmacy);

        var group = await GroupAsync(Me, basket);
        Assert.That(group.Expenses.Select(e => (e.Id, e.Merchant, e.Amount, e.Date[..10])), Is.EqualTo(new[]
        {
            (pharmacy, "Pharmacy", 25.00m, "2026-11-12"),
            (bingo, "Bingo", 35.58m, "2026-11-11"),
        }));
        Assert.That(group.Totals, Is.EqualTo(new[] { new Sum("BAM", 60.58m) }));
        Assert.That(await CountMembershipsAsync(notAdded), Is.Zero);
        Assert.That(await StoredExpenseAsync(bingo), Is.EqualTo(before));
    }

    // TC-GRP-013, state transitions: after each step the total is the sum of the listed expenses.
    [Test]
    public async Task The_total_follows_every_change_of_the_expenses()
    {
        var food = await CategoryIdAsync(Me, "Food");
        var bingo = await BingoAsync();
        var pharmacy = await PharmacyAsync();
        var basket = await AddGroupOkAsync(Me, "Basket");

        async Task Expect(params Sum[] totals)
        {
            var group = await GroupAsync(Me, basket);
            Assert.That(group.Totals, Is.EqualTo(totals));
            Assert.That(
                group.Expenses.GroupBy(e => e.Currency).OrderBy(g => g.Key, StringComparer.Ordinal)
                    .Select(g => new Sum(g.Key, g.Sum(e => e.Amount))),
                Is.EqualTo(totals));
        }

        async Task ChangeBingo(decimal amount, string currency)
        {
            var body = ChangeBody(food, await CurrentVersionAsync(Me, bingo), amount, November(11), "Cash");
            body["currency"] = currency;
            Assert.That((await ChangeExpenseAsync(Me, bingo, body)).Status, Is.EqualTo(200));
        }

        await PutInOkAsync(Me, basket, bingo);
        await Expect(new Sum("BAM", 35.58m));
        await PutInOkAsync(Me, basket, pharmacy);
        await Expect(new Sum("BAM", 60.58m));
        await ChangeBingo(40m, "BAM");
        await Expect(new Sum("BAM", 65m));
        await ChangeBingo(40m, "EUR");
        await Expect(new Sum("BAM", 25m), new Sum("EUR", 40m));
        await ChangeBingo(40m, "BAM");
        await Expect(new Sum("BAM", 65m));
        Assert.That((await TakeOutAsync(Me, basket, pharmacy)).Status, Is.EqualTo(204));
        await Expect(new Sum("BAM", 40m));
        await PutInOkAsync(Me, basket, pharmacy);
        await Expect(new Sum("BAM", 65m));
        var deleted = await DeleteExpenseAsync(Me, bingo);
        Assert.That(deleted.Status, Is.EqualTo(204), await deleted.TextAsync());
        await Expect(new Sum("BAM", 25m));
        Assert.That(await CountMembershipsAsync(bingo), Is.Zero);
    }

    // TC-GRP-014.
    [Test]
    public async Task Each_currency_has_its_own_total()
    {
        var trip = await AddGroupOkAsync(Me, "Trip");
        var control = await AddGroupOkAsync(Me, "Control");
        await PutInOkAsync(Me, trip,
            await SpendAsync(Me, 10m), await SpendAsync(Me, 5.50m),
            await SpendAsync(Me, 10m, "EUR"), await SpendAsync(Me, 3m, "USD"));
        await PutInOkAsync(Me, control, await SpendAsync(Me, 2m));

        Assert.That((await GroupAsync(Me, trip)).Totals,
            Is.EqualTo(new[] { new Sum("BAM", 15.50m), new Sum("EUR", 10m), new Sum("USD", 3m) }));
        Assert.That((await GroupAsync(Me, control)).Totals, Is.EqualTo(new[] { new Sum("BAM", 2m) }));
    }

    // TC-GRP-015.
    [Test]
    public async Task An_expense_is_in_one_group_only()
    {
        var bingo = await BingoAsync();
        var pharmacy = await PharmacyAsync();
        var basket = await AddGroupOkAsync(Me, "Basket");
        var trip = await AddGroupOkAsync(Me, "Trip");
        await PutInOkAsync(Me, basket, bingo);

        await AssertNotAddedAsync(await PutInAsync(Me, trip, bingo), 409, AlreadyGroupedMessage, bingo);
        await AssertNotAddedAsync(await PutInAsync(Me, basket, bingo), 409, AlreadyGroupedMessage, bingo);

        Assert.That(await GroupOfAsync(Me, bingo), Is.EqualTo("Basket"));
        Assert.That((await GroupAsync(Me, basket)).Totals, Is.EqualTo(new[] { new Sum("BAM", 35.58m) }));
        Assert.That((await GroupAsync(Me, trip)).Totals, Is.Empty);
        await PutInOkAsync(Me, trip, pharmacy);
    }

    // TC-GRP-016.
    [Test]
    public async Task A_removed_expense_is_unchanged_and_can_join_another_group()
    {
        var bingo = await BingoAsync();
        var free = await PharmacyAsync();
        var basket = await AddGroupOkAsync(Me, "Basket");
        var trip = await AddGroupOkAsync(Me, "Trip");
        await PutInOkAsync(Me, basket, bingo);
        var before = await StoredExpenseAsync(bingo);

        Assert.That((await TakeOutAsync(Me, basket, bingo)).Status, Is.EqualTo(204));
        await PutInOkAsync(Me, trip, bingo);

        Assert.That(await StoredExpenseAsync(bingo), Is.EqualTo(before));
        foreach (var id in new[] { bingo, free, Guid.NewGuid().ToString() })
        {
            Assert.That((await TakeOutAsync(Me, basket, id)).Status, Is.EqualTo(404));
        }

        Assert.That(await GroupOfAsync(Me, bingo), Is.EqualTo("Trip"));
    }

    // TC-GRP-017: compared before and after, and with literal amounts.
    [Test]
    public async Task A_group_changes_nothing_in_reports_and_the_budget()
    {
        var budget = await Me.Api.PutAsync(
            "/api/budgets", new() { DataObject = new { month = "2026-11", amount = 1000m } });
        Assert.That(budget.Status, Is.EqualTo(200), await budget.TextAsync());
        var bingo = await BingoAsync();
        var pharmacy = await PharmacyAsync();
        var euro = await SpendAsync(Me, 5m, "EUR");

        string[] queries =
        [
            "/api/reports?period=month&date=2026-11-15",
            "/api/reports?period=day&date=2026-11-11",
            "/api/reports?period=month&date=2026-12-15",
            "/api/budgets?month=2026-11",
        ];

        async Task<List<string>> ReadAllAsync()
        {
            var answers = new List<string>();
            foreach (var query in queries)
            {
                var response = await Me.Api.GetAsync(query);
                Assert.That(response.Status, Is.EqualTo(200), await response.TextAsync());
                answers.Add(await response.TextAsync());
            }

            return answers;
        }

        var before = await ReadAllAsync();
        var id = await IdAsync(await AddGroupAsync(Me, Group("Basket", from: "2026-12-01", to: "2026-12-31")));
        await PutInOkAsync(Me, id, bingo, pharmacy, euro);
        var after = await ReadAllAsync();

        Assert.That(after, Is.EqualTo(before));
        var month = await ReadOkAsync<Report>(await Me.Api.GetAsync(queries[0]));
        Assert.That(month.Currencies.Select(c => (c.Currency, c.Total)), Is.EqualTo(new[] { ("BAM", 60.58m), ("EUR", 5m) }));
        Assert.That(month.Currencies[0].Categories.Select(c => (c.Name, c.Amount)),
            Is.EqualTo(new[] { ("Food", 35.58m), ("Health", 25m) }));
        var day = await ReadOkAsync<Report>(await Me.Api.GetAsync(queries[1]));
        Assert.That(day.Currencies.Select(c => (c.Currency, c.Total)), Is.EqualTo(new[] { ("BAM", 35.58m) }));
        Assert.That((await ReadOkAsync<Report>(await Me.Api.GetAsync(queries[2]))).Currencies, Is.Empty);
        var spent = await ReadOkAsync<Budget>(await Me.Api.GetAsync(queries[3]));
        Assert.That(spent.Overall.Spent, Is.EqualTo(60.58m));
    }

    // TC-GRP-018, equivalence partitioning.
    [Test]
    public async Task An_expense_that_cannot_be_added_stops_the_whole_request()
    {
        var other = await NewUserAsync();
        var foreign = await SpendAsync(other, 7m);
        var missing = Guid.NewGuid().ToString();
        var bingo = await BingoAsync();
        var pharmacy = await PharmacyAsync();
        var basket = await AddGroupOkAsync(Me, "Basket");
        await PutInOkAsync(Me, await AddGroupOkAsync(Me, "Trip"), bingo);

        await AssertNotAddedAsync(await PutInAsync(Me, basket, foreign), 400, ExpenseNotValidMessage, foreign);
        await AssertNotAddedAsync(await PutInAsync(Me, basket, missing), 400, ExpenseNotValidMessage, missing);
        await AssertNotAddedAsync(await PutInAsync(Me, basket, pharmacy, foreign), 400, ExpenseNotValidMessage, foreign);
        await AssertNotAddedAsync(await PutInAsync(Me, basket, pharmacy, bingo), 409, AlreadyGroupedMessage, bingo);
        await AssertNotAddedAsync(await PutInAsync(Me, basket, foreign, bingo), 400, ExpenseNotValidMessage, foreign, bingo);
        Assert.That(await CountMembershipsAsync(foreign, pharmacy), Is.Zero);

        await PutInOkAsync(Me, basket, pharmacy, pharmacy);
        Assert.That(await CountMembershipsAsync(pharmacy), Is.EqualTo(1));
    }

    // TC-GRP-018: more IDs than one SQL command takes as parameters.
    [Test]
    public async Task A_very_long_list_of_unknown_expenses_is_rejected_and_not_a_server_error()
    {
        var basket = await AddGroupOkAsync(Me, "Basket");
        var ids = Enumerable.Range(0, 2500).Select(_ => Guid.NewGuid().ToString()).ToArray();

        var response = await PutInAsync(Me, basket, ids);

        Assert.That(response.Status, Is.EqualTo(400));
        Assert.That(await FieldErrorAsync(response, "expenseIds"), Is.EqualTo(ExpenseNotValidMessage));
    }

    // TC-GRP-020, the API part.
    [Test]
    public async Task A_request_without_expenses_is_rejected()
    {
        var basket = await AddGroupOkAsync(Me, "Basket");

        await AssertRejectedAsync(await PutInAsync(Me, basket), "expenseIds", NothingChosenMessage);
        await AssertRejectedAsync(
            await Me.Api.PostAsync($"/api/groups/{basket}/expenses", new() { DataObject = new { } }),
            "expenseIds",
            NothingChosenMessage);
    }

    // TC-GRP-020, the API part: the list of expenses without a group.
    [Test]
    public async Task The_expense_list_can_show_only_expenses_without_a_group()
    {
        var grouped = await BingoAsync();
        var free = await PharmacyAsync();
        await PutInOkAsync(Me, await AddGroupOkAsync(Me, "Basket"), grouped);

        var list = await ReadListAsync(await ListAsync(Me, "noGroup=true"));

        Assert.That(list.Items.Select(i => i.Id), Is.EqualTo(new[] { free }));
        Assert.That((list.TotalCount, list.Totals["BAM"]), Is.EqualTo((1, 25m)));
        Assert.That(await ListedIdsAsync(Me, ""), Is.EqualTo(new[] { free, grouped }), "control: the whole list");
        await AssertRejectedAsync(
            await ListAsync(Me, "noGroup=true&search=" + new string('a', 101)),
            "search",
            "Search can have at most 100 characters.");
    }

    // TC-GRP-021.
    [Test]
    public async Task An_edited_expense_stays_in_its_group()
    {
        var bingo = await BingoAsync();
        var free = await PharmacyAsync();
        var basket = await AddGroupOkAsync(Me, "Basket");
        await PutInOkAsync(Me, basket, bingo);
        var fuel = await CategoryIdAsync(Me, "Fuel");

        foreach (var id in new[] { bingo, free })
        {
            var body = ChangeBody(
                fuel, await CurrentVersionAsync(Me, id), 40m, November(20), "Other",
                merchant: "New", description: "New", note: "New");
            Assert.That((await ChangeExpenseAsync(Me, id, body)).Status, Is.EqualTo(200));
        }

        Assert.That(await GroupOfAsync(Me, bingo), Is.EqualTo("Basket"));
        Assert.That((await GroupAsync(Me, basket)).Totals, Is.EqualTo(new[] { new Sum("BAM", 40m) }));
        Assert.That(await GroupOfAsync(Me, free), Is.Null);
    }

    // TC-GRP-022.
    [Test]
    public async Task Adding_and_removing_do_not_change_the_version_of_the_expense()
    {
        var food = await CategoryIdAsync(Me, "Food");
        var bingo = await BingoAsync();
        var basket = await AddGroupOkAsync(Me, "Basket");

        var version = await CurrentVersionAsync(Me, bingo);
        await PutInOkAsync(Me, basket, bingo);
        var added = await ChangeExpenseAsync(Me, bingo, ChangeBody(food, version, 40m, paymentMethod: "Cash"));
        Assert.That(added.Status, Is.EqualTo(200), await added.TextAsync());
        Assert.That(await GroupOfAsync(Me, bingo), Is.EqualTo("Basket"));

        version = await CurrentVersionAsync(Me, bingo);
        Assert.That((await TakeOutAsync(Me, basket, bingo)).Status, Is.EqualTo(204));
        var removed = await ChangeExpenseAsync(Me, bingo, ChangeBody(food, version, 41m, paymentMethod: "Cash"));
        Assert.That(removed.Status, Is.EqualTo(200), await removed.TextAsync());

        // Control: a real change of the expense makes the old version stale.
        var stale = await ChangeExpenseAsync(Me, bingo, ChangeBody(food, version, 42m, paymentMethod: "Cash"));
        Assert.That(stale.Status, Is.EqualTo(409));
        Assert.That(await DetailAsync(stale), Is.EqualTo("This expense was changed in the meantime. Reload it."));
    }

    // TC-GRP-023.
    [Test]
    public async Task All_expenses_are_listed_newest_first_and_the_later_entered_one_on_top()
    {
        var basket = await AddGroupOkAsync(Me, "Basket");
        var empty = await AddGroupOkAsync(Me, "Empty");
        var ids = new Dictionary<int, string>();
        foreach (var day in Enumerable.Range(1, 20).Where(d => d != 5))
        {
            ids[day] = await SpendAsync(Me, 1m, date: November(day));
        }

        var first = await SpendAsync(Me, 1m, date: November(5), merchant: "Prvi");
        var second = await SpendAsync(Me, 1m, date: November(5), merchant: "Drugi");
        foreach (var id in ids.Values.Reverse().Append(second).Append(first))
        {
            await PutInOkAsync(Me, basket, id);
        }

        var group = await GroupAsync(Me, basket);

        var expected = Enumerable.Range(1, 20).Reverse()
            .SelectMany(day => day == 5 ? new[] { second, first } : [ids[day]]);
        Assert.That(group.Expenses.Select(e => e.Id), Is.EqualTo(expected));
        Assert.That(group.Totals, Is.EqualTo(new[] { new Sum("BAM", 21m) }));
        var none = await GroupAsync(Me, empty);
        Assert.That((none.Expenses.Count, none.Totals.Count), Is.EqualTo((0, 0)));
    }

    // TC-GRP-024.
    [Test]
    public async Task An_expense_shows_its_group()
    {
        var bingo = await BingoAsync();
        var pharmacy = await PharmacyAsync();
        var basket = await AddGroupOkAsync(Me, "Basket");
        await PutInOkAsync(Me, basket, bingo);

        Assert.That(await GroupOfAsync(Me, bingo), Is.EqualTo("Basket"));
        Assert.That(await GroupOfAsync(Me, pharmacy), Is.Null);
        var listed = await (await ListAsync(Me)).TextAsync();
        Assert.That(listed, Does.Contain($$""""group":{"id":"{{basket}}","name":"Basket"}""""));
    }

    // TC-GRP-028.
    [Test]
    public async Task The_answer_names_the_chosen_expenses_that_can_no_longer_be_added()
    {
        var bingo = await BingoAsync();
        var pharmacy = await PharmacyAsync();
        var taxi = await SpendAsync(Me, 8m, category: "Fuel", merchant: "Taxi");
        var basket = await AddGroupOkAsync(Me, "Basket");
        Assert.That((await DeleteExpenseAsync(Me, bingo)).Status, Is.EqualTo(204));
        await PutInOkAsync(Me, await AddGroupOkAsync(Me, "Trip"), pharmacy);

        await AssertNotAddedAsync(
            await PutInAsync(Me, basket, bingo, pharmacy, taxi), 400, ExpenseNotValidMessage, bingo, pharmacy);
        await AssertNotAddedAsync(await PutInAsync(Me, basket, pharmacy), 409, AlreadyGroupedMessage, pharmacy);
        await PutInOkAsync(Me, basket, taxi);
    }

    private sealed record Report(List<ReportCurrency> Currencies);

    private sealed record ReportCurrency(string Currency, decimal Total, List<ReportLine> Categories);

    private sealed record ReportLine(string Name, decimal Amount);

    private sealed record Budget(BudgetOverall Overall);

    private sealed record BudgetOverall(decimal Spent);
}
