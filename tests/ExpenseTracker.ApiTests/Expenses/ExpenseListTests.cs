namespace ExpenseTracker.ApiTests.Expenses;

/// <summary>US-EXP-04: order, paging and totals of the expense list.</summary>
public sealed class ExpenseListTests : ExpenseApiTestBase
{
    private string _food = null!;

    [SetUp]
    public async Task FindCategory()
    {
        _food = await CategoryIdAsync(Me, "Food");
    }

    // TC-EXP-040 (API part): the newest date first, whatever the order of creation; 20 per page.
    [Test]
    public async Task List_is_sorted_by_date_newest_first_with_20_per_page_by_default()
    {
        var middle = await AddExpenseOkAsync(Me, Body(_food, date: November(10)));
        var newest = await AddExpenseOkAsync(Me, Body(_food, date: November(20)));
        var oldest = await AddExpenseOkAsync(Me, Body(_food, date: November(1)));

        var list = await ReadListAsync(await ListAsync(Me));

        Assert.That(list.Items.Select(i => i.Id), Is.EqualTo(new[] { newest, middle, oldest }));
        Assert.That(list, Has.Property(nameof(ExpenseList.PageSize)).EqualTo(20)
            .And.Property(nameof(ExpenseList.Page)).EqualTo(1)
            .And.Property(nameof(ExpenseList.TotalCount)).EqualTo(3));
    }

    // TC-EXP-041 (API part), boundary values: 20 expenses are one page, a 21st makes a second page with the oldest.
    [Test]
    public async Task Twenty_expenses_are_one_page_and_a_21st_goes_to_page_two()
    {
        var ids = new List<string>();
        for (var day = 1; day <= 20; day++)
        {
            ids.Add(await AddExpenseOkAsync(Me, Body(_food, date: November(day))));
        }

        var one = await ReadListAsync(await ListAsync(Me));
        var none = await ReadListAsync(await ListAsync(Me, "page=2"));
        Assert.That(one.Items, Has.Count.EqualTo(20));
        Assert.That(none.Items, Is.Empty);
        Assert.That(none.TotalCount, Is.EqualTo(20));

        var oldest = await AddExpenseOkAsync(Me, Body(_food, date: "2026-10-01T12:00"));
        var first = await ReadListAsync(await ListAsync(Me));
        var second = await ReadListAsync(await ListAsync(Me, "page=2"));

        Assert.That(first.Items, Has.Count.EqualTo(20));
        Assert.That(first.TotalCount, Is.EqualTo(21));
        Assert.That(second.Items.Select(i => i.Id), Is.EqualTo(new[] { oldest }));
    }

    // TC-EXP-042 (API part): page sizes 50 and 100, and a page after the last is empty.
    [Test]
    public async Task Page_sizes_50_and_100_give_that_many_and_a_page_after_the_last_is_empty()
    {
        for (var i = 0; i < 51; i++)
        {
            await AddExpenseOkAsync(Me, Body(_food, date: November(1 + (i % 28))));
        }

        var fifty = await ReadListAsync(await ListAsync(Me, "pageSize=50"));
        var second = await ReadListAsync(await ListAsync(Me, "pageSize=50&page=2"));
        var hundred = await ReadListAsync(await ListAsync(Me, "pageSize=100"));
        var beyond = await ReadListAsync(await ListAsync(Me, "pageSize=50&page=9"));

        Assert.That(fifty.Items, Has.Count.EqualTo(50));
        Assert.That(fifty.PageSize, Is.EqualTo(50));
        Assert.That(second.Items, Has.Count.EqualTo(1));
        Assert.That(hundred.Items, Has.Count.EqualTo(51));
        Assert.That(beyond.Items, Is.Empty);
        Assert.That(beyond.TotalCount, Is.EqualTo(51));
    }

    // TC-EXP-042 (API part), extreme value: the biggest page number is a page after the last, not a crash.
    [Test]
    public async Task The_biggest_page_number_gives_an_empty_page_with_the_right_total()
    {
        await AddExpenseOkAsync(Me, Body(_food));

        var list = await ReadListAsync(await ListAsync(Me, "page=2147483647&pageSize=100"));

        Assert.That(list.Items, Is.Empty);
        Assert.That(list.TotalCount, Is.EqualTo(1));
        Assert.That(list.Totals, Is.EqualTo(new Dictionary<string, decimal> { ["BAM"] = 10m }));
    }

    // TC-EXP-042: every other size and page is rejected with its message; the controls work.
    [TestCase("pageSize=10", "pageSize", "Page size must be 20, 50 or 100.")]
    [TestCase("pageSize=0", "pageSize", "Page size must be 20, 50 or 100.")]
    [TestCase("pageSize=101", "pageSize", "Page size must be 20, 50 or 100.")]
    [TestCase("pageSize=-1", "pageSize", "Page size must be 20, 50 or 100.")]
    [TestCase("page=0", "page", "Page must be 1 or greater.")]
    [TestCase("page=-1", "page", "Page must be 1 or greater.")]
    public async Task A_page_size_or_page_that_is_not_allowed_is_rejected(string query, string field, string message)
    {
        await AddExpenseOkAsync(Me, Body(_food));
        Assert.That((await ListAsync(Me, "pageSize=20&page=1")).Status, Is.EqualTo(200), "Control");

        await AssertRejectedAsync(await ListAsync(Me, query), field, message);
    }

    [TestCase("sort=price", "sort", "Sort must be date or amount.")]
    [TestCase("direction=up", "direction", "Direction must be asc or desc.")]
    [TestCase("paymentMethod=Crypto", "paymentMethod", "Payment method is not valid.")]
    public async Task An_unknown_sort_direction_or_payment_method_is_rejected(string query, string field, string message)
    {
        await AssertRejectedAsync(await ListAsync(Me, query), field, message);
    }

    // TC-EXP-043 (API part): the period is by local date. 1 Nov 00:30 +01:00 is 31 Oct in UTC and belongs to November.
    [Test]
    public async Task Period_includes_the_first_and_the_last_local_day()
    {
        var before = await AddExpenseOkAsync(Me, Body(_food, date: "2026-10-31T23:59"));
        var first = await AddExpenseOkAsync(Me, Body(_food, date: "2026-11-01T00:30"));
        var last = await AddExpenseOkAsync(Me, Body(_food, date: "2026-11-30T23:59"));
        var after = await AddExpenseOkAsync(Me, Body(_food, date: "2026-12-01T00:00"));

        var november = await ListedIdsAsync(Me, "from=2026-11-01&to=2026-11-30");
        var fromOnly = await ListedIdsAsync(Me, "from=2026-11-01");
        var toOnly = await ListedIdsAsync(Me, "to=2026-11-30");

        Assert.That(november, Is.EqualTo(new[] { last, first }));
        Assert.That(fromOnly, Is.EqualTo(new[] { after, last, first }));
        Assert.That(toOnly, Is.EqualTo(new[] { last, first, before }));
        Assert.That(await ListedIdsAsync(Me, "from=2026-11-30&to=2026-11-30"), Is.EqualTo(new[] { last }));
    }

    [Test]
    public async Task A_period_that_ends_before_it_starts_is_rejected()
    {
        await AssertRejectedAsync(
            await ListAsync(Me, "from=2026-11-30&to=2026-11-01"), "period", "The start of the period cannot be after its end.");
    }

    // TC-EXP-046 (API part), boundary values: both ends of the amount range are included.
    [Test]
    public async Task Amount_range_includes_both_ends()
    {
        await AddExpenseOkAsync(Me, Body(_food, amount: 9.99m));
        var ten = await AddExpenseOkAsync(Me, Body(_food, amount: 10.00m, date: November(2)));
        var fifty = await AddExpenseOkAsync(Me, Body(_food, amount: 50.00m, date: November(3)));
        await AddExpenseOkAsync(Me, Body(_food, amount: 50.01m));

        var inRange = await ListedIdsAsync(Me, "minAmount=10&maxAmount=50&sort=amount&direction=asc");

        Assert.That(inRange, Is.EqualTo(new[] { ten, fifty }));
    }

    [Test]
    public async Task An_amount_range_with_the_minimum_above_the_maximum_is_rejected()
    {
        await AssertRejectedAsync(
            await ListAsync(Me, "minAmount=50&maxAmount=10"), "amount", "The minimum amount cannot be greater than the maximum amount.");
    }

    // TC-EXP-050 (API part): equal dates and amounts never repeat or skip an expense between pages, and the order
    // of equal values is the order of creation (reversed when the sort is descending).
    [Test]
    public async Task Equal_values_are_ordered_by_creation_and_no_expense_repeats_between_pages()
    {
        var created = new List<string>();
        for (var i = 0; i < 25; i++)
        {
            created.Add(await AddExpenseOkAsync(Me, Body(_food, amount: 5m, date: November(15))));
        }

        var byDate = (await ListedIdsAsync(Me, "sort=date&direction=asc"))
            .Concat(await ListedIdsAsync(Me, "sort=date&direction=asc&page=2")).ToList();
        var byAmountDescending = (await ListedIdsAsync(Me, "sort=amount&direction=desc"))
            .Concat(await ListedIdsAsync(Me, "sort=amount&direction=desc&page=2")).ToList();

        Assert.That(byDate, Is.EqualTo(created));
        Assert.That(byAmountDescending, Is.EqualTo(Enumerable.Reverse(created)));
    }

    // TC-EXP-001, TC-EXP-050: the form saves the date to the minute, so two expenses added in the same minute have the
    // same date. In the default list (newest first) the one added last is on top.
    [Test]
    public async Task In_the_default_list_an_expense_added_later_with_the_same_date_is_above_the_earlier_one()
    {
        var first = await AddExpenseOkAsync(Me, Body(_food, date: November(15)));
        var second = await AddExpenseOkAsync(Me, Body(_food, date: November(15)));

        Assert.That(await ListedIdsAsync(Me, string.Empty), Is.EqualTo(new[] { second, first }));
    }

    // TC-EXP-050: different amounts and dates are in the right order, both ways.
    [Test]
    public async Task Sorting_by_amount_and_by_date_orders_correctly_in_both_directions()
    {
        var a = await AddExpenseOkAsync(Me, Body(_food, amount: 30m, date: November(3)));
        var b = await AddExpenseOkAsync(Me, Body(_food, amount: 10m, date: November(9)));
        var c = await AddExpenseOkAsync(Me, Body(_food, amount: 20m, date: November(6)));

        Assert.That(await ListedIdsAsync(Me, "sort=amount&direction=asc"), Is.EqualTo(new[] { b, c, a }));
        Assert.That(await ListedIdsAsync(Me, "sort=amount&direction=desc"), Is.EqualTo(new[] { a, c, b }));
        Assert.That(await ListedIdsAsync(Me, "sort=date&direction=asc"), Is.EqualTo(new[] { a, c, b }));
        Assert.That(await ListedIdsAsync(Me, "sort=date&direction=desc"), Is.EqualTo(new[] { b, c, a }));
    }

    // TC-EXP-053 (API part): totals are per currency, over all filtered expenses, also on page 1 of 2.
    [Test]
    public async Task Totals_are_per_currency_over_all_filtered_expenses()
    {
        for (var i = 0; i < 20; i++)
        {
            await AddExpenseOkAsync(Me, Body(_food, amount: 12m, date: November(1 + i)));
        }

        await AddExpenseOkAsync(Me, Body(_food, amount: 10m));
        await AddExpenseOkAsync(Me, Body(_food, amount: 15m, currency: "EUR"));

        var page1 = await ReadListAsync(await ListAsync(Me));

        Assert.That(page1.Items, Has.Count.EqualTo(20));
        Assert.That(page1.TotalCount, Is.EqualTo(22));
        Assert.That(page1.Totals, Is.EqualTo(new Dictionary<string, decimal> { ["BAM"] = 250.00m, ["EUR"] = 15.00m }));
        // The total follows the filter and never mixes the two currencies.
        var euroOnly = await ReadListAsync(await ListAsync(Me, "minAmount=15"));
        Assert.That(euroOnly.Totals, Is.EqualTo(new Dictionary<string, decimal> { ["EUR"] = 15.00m }));
    }

    // TC-EXP-057 and TC-AUTH-030 (expenses): only the user's own expenses and totals.
    [Test]
    public async Task List_and_totals_contain_only_the_users_own_expenses()
    {
        var other = await NewUserAsync();
        var otherFood = await CategoryIdAsync(other, "Food");
        var mine = await AddExpenseOkAsync(Me, Body(_food, amount: 10m, merchant: "Bingo"));
        var theirs = await AddExpenseOkAsync(other, Body(otherFood, amount: 99m, merchant: "Bingo"));

        var mineList = await ReadListAsync(await ListAsync(Me, "search=bingo"));
        var theirList = await ReadListAsync(await ListAsync(other, "search=bingo"));

        Assert.That(mineList.Items.Select(i => i.Id), Is.EqualTo(new[] { mine }));
        Assert.That(mineList.Totals, Is.EqualTo(new Dictionary<string, decimal> { ["BAM"] = 10m }));
        Assert.That(theirList.Items.Select(i => i.Id), Is.EqualTo(new[] { theirs }));
        Assert.That(theirList.Totals, Is.EqualTo(new Dictionary<string, decimal> { ["BAM"] = 99m }));
    }

    // TC-EXP-057, TC-AUTH-030: a filter by another user's account or category gives an empty list, 200, like a filter
    // by one that does not exist; the answer never tells that it exists.
    [Test]
    public async Task A_filter_by_another_users_account_or_category_returns_nothing_and_is_not_an_error()
    {
        var other = await NewUserAsync();
        var otherAccount = await AddOkAsync(other, Bank(UniqueName(), UcDomestic));
        var otherFood = await CategoryIdAsync(other, "Food");
        await AddExpenseOkAsync(other, Body(otherFood, accountId: otherAccount));
        await AddExpenseOkAsync(Me, Body(_food));

        var byAccount = await ReadListAsync(await ListAsync(Me, $"accountId={otherAccount}"));
        var byCategory = await ReadListAsync(await ListAsync(Me, $"categoryId={otherFood}"));
        var unknown = await ReadListAsync(await ListAsync(Me, $"accountId={Guid.NewGuid()}"));

        Assert.That(byAccount.Items, Is.Empty);
        Assert.That(byAccount.Totals, Is.Empty);
        Assert.That(byCategory.Items, Is.Empty);
        Assert.That(unknown.Items, Is.Empty);
        Assert.That(byAccount.TotalCount, Is.Zero);
    }

    // US-EXP-04/AC23 (API side): a user without expenses gets an empty list, not an error.
    [Test]
    public async Task A_user_without_expenses_gets_an_empty_list()
    {
        var list = await ReadListAsync(await ListAsync(Me));

        Assert.That(list.Items, Is.Empty);
        Assert.That(list.TotalCount, Is.Zero);
        Assert.That(list.Totals, Is.Empty);
    }
}
