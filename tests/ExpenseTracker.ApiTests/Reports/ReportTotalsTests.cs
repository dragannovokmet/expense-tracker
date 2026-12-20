namespace ExpenseTracker.ApiTests.Reports;

/// <summary>US-REP-01 and US-REP-02: totals per currency, split by category and account, and how they follow the data.</summary>
public sealed class ReportTotalsTests : ReportApiTestBase
{
    private string _food = null!;
    private string _fuel = null!;
    private string _bills = null!;

    [SetUp]
    public async Task FindCategories()
    {
        _food = await CategoryIdAsync(Me, "Food");
        _fuel = await CategoryIdAsync(Me, "Fuel");
        _bills = await CategoryIdAsync(Me, "Bills");
    }

    private Task<string> CashAsync(string category, decimal amount, string date, string currency = "BAM") =>
        AddExpenseOkAsync(Me, Body(category, amount, currency, date, "Cash"));

    private Task<string> OnAccountAsync(string category, decimal amount, string date, string account) =>
        AddExpenseOkAsync(Me, Body(category, amount, "BAM", date, "Card", accountId: account));

    // TC-REP-009 (API part, AC8), equivalence partitions: every currency has its own total, in the order of the code.
    [Test]
    public async Task Every_currency_has_its_own_total_and_none_are_added_together()
    {
        await CashAsync(_food, 200m, November(10));
        await CashAsync(_food, 50m, November(11));
        await CashAsync(_food, 15m, November(12), "EUR");
        await CashAsync(_food, 20m, November(13), "USD");
        await CashAsync(_food, 10m, November(14), "CAD");

        var report = await ReportAsync(Me, "month", "2026-11-15");

        Assert.That(report.CurrencyCodes, Is.EqualTo(new[] { "BAM", "CAD", "EUR", "USD" }));
        Assert.That(report["BAM"].Total, Is.EqualTo(250m));
        Assert.That(report["CAD"].Total, Is.EqualTo(10m));
        Assert.That(report["EUR"].Total, Is.EqualTo(15m));
        Assert.That(report["USD"].Total, Is.EqualTo(20m));
        Assert.That(report.Currencies, Has.Count.EqualTo(4), "four totals, never one mixed total of 295");
        Assert.That(report["BAM"].Count, Is.EqualTo(2));
    }

    // TC-REP-010 (AC8, AC12): the report equals the expense list for the same period, and the sums made by the test.
    [Test]
    public async Task The_report_equals_the_list_filtered_by_the_same_period_and_the_sums_of_the_test()
    {
        string[] dates =
        [
            "2026-10-31T23:59", "2026-11-01T00:00", "2026-11-15T23:59", "2026-11-16T00:00", "2026-11-16T23:59",
            "2026-11-17T00:00", "2026-11-22T23:59", "2026-11-23T00:00", "2026-11-30T23:59", "2026-12-01T00:00",
        ];
        string[] currencies = ["BAM", "EUR", "USD", "CAD"];
        string[] categories = [_food, _fuel, _bills];
        var rows = new List<(string Date, string Currency, decimal Amount)>();
        for (var i = 0; i < 45; i++)
        {
            var row = (Date: dates[i % 10], Currency: currencies[(i / 3) % 4], Amount: 1m + (i * 1.37m));
            rows.Add(row);
            await AddExpenseOkAsync(Me, Body(categories[i % 3], row.Amount, row.Currency, row.Date, "Cash"));
        }

        foreach (var (period, date, from, to) in new[]
        {
            ("day", "2026-11-16", "2026-11-16", "2026-11-16"),
            ("week", "2026-11-19", "2026-11-16", "2026-11-22"),
            ("month", "2026-11-05", "2026-11-01", "2026-11-30"),
        })
        {
            // The oracle: sums made by the test from its own data. A local date is the first 10 characters.
            var expected = rows
                .Where(r => string.CompareOrdinal(r.Date[..10], from) >= 0 && string.CompareOrdinal(r.Date[..10], to) <= 0)
                .GroupBy(r => r.Currency)
                .OrderBy(g => g.Key, StringComparer.Ordinal)
                .Select(g => (Currency: g.Key, Total: g.Sum(r => r.Amount), Count: g.Count()))
                .ToList();

            var report = await ReportAsync(Me, period, date);
            var list = await ReadListAsync(await ListAsync(Me, $"from={from}&to={to}&pageSize=100"));

            Assert.That(report.Currencies.Select(c => (c.Currency, c.Total, c.Count)), Is.EqualTo(expected), period);
            Assert.That(report.Currencies.ToDictionary(c => c.Currency, c => c.Total), Is.EqualTo(list.Totals), period);
            Assert.That(report.Currencies.Sum(c => c.Count), Is.EqualTo(list.TotalCount), period);
        }
    }

    // TC-REP-012 (AC11): only the user's own expenses are counted.
    [Test]
    public async Task Only_the_expenses_of_the_user_are_counted()
    {
        var other = await NewUserAsync();
        await CashAsync(_food, 10m, November(10));
        var otherFood = await CategoryIdAsync(other, "Food");
        await AddExpenseOkAsync(other, Body(otherFood, 99m, "BAM", November(10), "Cash"));

        var mine = await ReportAsync(Me, "month", "2026-11-15");
        var theirs = await ReportAsync(other, "month", "2026-11-15");

        Assert.That(mine["BAM"].Total, Is.EqualTo(10m));
        Assert.That(mine["BAM"].Categories.Select(c => c.Id), Is.EqualTo(new[] { _food }));
        Assert.That(theirs["BAM"].Total, Is.EqualTo(99m));
        Assert.That(theirs["BAM"].Categories.Select(c => c.Id), Is.EqualTo(new[] { otherFood }));
    }

    // TC-REP-013 (AC12), state transitions: the report follows a changed or deleted expense.
    [Test]
    public async Task The_report_follows_a_changed_or_deleted_expense()
    {
        var uc = await BankAccountAsync(Me, "UC", UcDomestic);
        var inb = await BankAccountAsync(Me, "IN", InDomestic);
        var first = await OnAccountAsync(_food, 10m, November(10), uc);
        var second = await OnAccountAsync(_food, 20m, November(11), uc);
        Assert.That((await ReportAsync(Me, "month", "2026-11-15"))["BAM"].Total, Is.EqualTo(30m));

        // 1. the amount
        await ChangeAsync(first, ChangeBody(_food, await CurrentVersionAsync(Me, first), 15m, November(10), "Card", uc));
        var amountChanged = await ReportAsync(Me, "month", "2026-11-15");
        Assert.That(amountChanged["BAM"].Total, Is.EqualTo(35m));

        // 2. the category and the account
        await ChangeAsync(first, ChangeBody(_fuel, await CurrentVersionAsync(Me, first), 15m, November(10), "Card", inb));
        var moved = (await ReportAsync(Me, "month", "2026-11-15"))["BAM"];
        Assert.That(moved.Total, Is.EqualTo(35m));
        Assert.That(moved.Categories.ToDictionary(c => c.Name!, c => c.Amount), Is.EqualTo(new Dictionary<string, decimal> { ["Food"] = 20m, ["Fuel"] = 15m }));
        Assert.That(moved.Accounts.ToDictionary(a => a.Name!, a => a.Amount), Is.EqualTo(new Dictionary<string, decimal> { ["UC"] = 20m, ["IN"] = 15m }));

        // 3. the date, into October
        await ChangeAsync(first, ChangeBody(_fuel, await CurrentVersionAsync(Me, first), 15m, "2026-10-12T12:00", "Card", inb));
        Assert.That((await ReportAsync(Me, "month", "2026-11-15"))["BAM"].Total, Is.EqualTo(20m));
        Assert.That((await ReportAsync(Me, "month", "2026-10-15"))["BAM"].Total, Is.EqualTo(15m));

        // 4. deleting the other expense empties November
        Assert.That((await DeleteExpenseAsync(Me, second)).Status, Is.EqualTo(204));
        Assert.That((await ReportAsync(Me, "month", "2026-11-15")).Currencies, Is.Empty);
    }

    private async Task ChangeAsync(string id, Dictionary<string, object?> body) =>
        Assert.That((await ChangeExpenseAsync(Me, id, body)).Status, Is.EqualTo(200), "Setup: the change must succeed.");

    // TC-REP-018 (API part, AC1, AC2, AC4): categories with amount, number and share, per currency.
    [Test]
    public async Task Categories_have_amount_number_and_share_and_each_currency_has_its_own_list()
    {
        var health = await CategoryIdAsync(Me, "Health");
        var travel = await CategoryIdAsync(Me, "Travel");
        await CashAsync(_food, 100m, November(10));
        await CashAsync(_food, 50m, November(11));
        await CashAsync(_fuel, 150m, November(12));
        await CashAsync(health, 100m, November(13));
        await CashAsync(_bills, 25m, November(14));
        await CashAsync(_bills, 75m, November(15));
        await CashAsync(travel, 30m, November(16), "EUR");
        await CashAsync(_food, 10m, November(17), "EUR");

        var report = await ReportAsync(Me, "month", "2026-11-15");

        // Equal amounts follow the order of the category list: Food before Fuel, Bills before Health.
        Assert.That(report["BAM"].Categories.Select(c => (c.Name, c.Amount, c.Count, c.Share)), Is.EqualTo(new[]
        {
            ("Food", 150m, 2, 30.0m), ("Fuel", 150m, 1, 30.0m), ("Bills", 100m, 2, 20.0m), ("Health", 100m, 1, 20.0m),
        }));
        Assert.That(report["EUR"].Categories.Select(c => (c.Name, c.Amount, c.Count, c.Share)), Is.EqualTo(new[]
        {
            ("Travel", 30m, 1, 75.0m), ("Food", 10m, 1, 25.0m),
        }));
        Assert.That(report["BAM"].Categories.Select(c => c.Color), Has.All.Matches<string?>(color => color is { Length: 7 }));
    }

    // TC-REP-020 (API part, AC4), equivalence partitions: equal amounts follow the order of the category list (by name
    // without diacritics, "Other" last); a larger amount comes first even when its name would sort later.
    [Test]
    public async Task Equal_amounts_follow_the_order_of_the_category_list()
    {
        var other = await CategoryIdAsync(Me, "Other");
        var travel = await CategoryIdAsync(Me, "Travel");
        var response = await Me.Api.PostAsync("/api/categories", new() { DataObject = new { name = "Čišćenje", color = "#00796B" } });
        Assert.That(response.Status, Is.EqualTo(201), "Setup: adding the category must succeed.");
        var cleaning = System.Text.Json.JsonDocument.Parse(await response.TextAsync()).RootElement.GetProperty("id").GetString()!;
        foreach (var category in new[] { other, travel, _bills, cleaning })
        {
            await CashAsync(category, 10m, November(10));
        }

        var equal = (await ReportAsync(Me, "month", "2026-11-15"))["BAM"].Categories.Select(c => c.Name);
        await CashAsync(other, 0.01m, November(11));
        var larger = (await ReportAsync(Me, "month", "2026-11-15"))["BAM"].Categories.Select(c => c.Name);

        Assert.That(equal, Is.EqualTo(new[] { "Bills", "Čišćenje", "Travel", "Other" }));
        Assert.That(larger, Is.EqualTo(new[] { "Other", "Bills", "Čišćenje", "Travel" }));
    }

    // TC-REP-019 (AC3): the categories and the accounts both add up to the total, in amounts and in numbers.
    [Test]
    public async Task Categories_and_accounts_both_add_up_to_the_total()
    {
        var uc = await BankAccountAsync(Me, "UC", UcDomestic);
        var inb = await BankAccountAsync(Me, "IN", InDomestic);
        var card = await AddCardOkAsync(Me, uc, Card("Visa", "1234"));
        string[] categories = [_food, _fuel, _bills];
        for (var i = 0; i < 24; i++)
        {
            var currency = i % 3 == 0 ? "EUR" : "BAM";
            var amount = 3m + (i * 2.31m);
            var date = November(1 + (i % 28));
            switch (i % 4)
            {
                case 0:
                    await AddExpenseOkAsync(Me, Body(categories[i % 3], amount, currency, date, "Card", accountId: uc));
                    break;
                case 1:
                    await AddExpenseOkAsync(Me, Body(categories[i % 3], amount, currency, date, "Card", accountId: inb));
                    break;
                case 2:
                    await AddExpenseOkAsync(Me, Body(categories[i % 3], amount, currency, date, "Card", cardId: card));
                    break;
                default:
                    await AddExpenseOkAsync(Me, Body(categories[i % 3], amount, currency, date, "Cash"));
                    break;
            }
        }

        var report = await ReportAsync(Me, "month", "2026-11-15");

        Assert.That(report.Currencies, Has.Count.EqualTo(2));
        foreach (var currency in report.Currencies)
        {
            Assert.That(currency.Categories.Sum(c => c.Amount), Is.EqualTo(currency.Total), currency.Currency);
            Assert.That(currency.Accounts.Sum(a => a.Amount), Is.EqualTo(currency.Total), currency.Currency);
            Assert.That(currency.Categories.Sum(c => c.Count), Is.EqualTo(currency.Count), currency.Currency);
            Assert.That(currency.Accounts.Sum(a => a.Count), Is.EqualTo(currency.Count), currency.Currency);
        }
    }

    // TC-REP-021 (AC5): categories and accounts without expenses in the period are not listed.
    [Test]
    public async Task Categories_and_accounts_without_expenses_in_the_period_are_not_listed()
    {
        var uc = await BankAccountAsync(Me, "UC", UcDomestic);
        var inb = await BankAccountAsync(Me, "IN", InDomestic);
        await OnAccountAsync(_food, 10m, November(10), uc);
        await OnAccountAsync(_fuel, 20m, "2026-10-10T12:00", inb);

        var november = (await ReportAsync(Me, "month", "2026-11-15"))["BAM"];
        var october = (await ReportAsync(Me, "month", "2026-10-15"))["BAM"];

        Assert.That(november.Categories.Select(c => c.Name), Is.EqualTo(new[] { "Food" }));
        Assert.That(november.Accounts.Select(a => a.Name), Is.EqualTo(new[] { "UC" }));
        Assert.That(october.Categories.Select(c => c.Name), Is.EqualTo(new[] { "Fuel" }));
        Assert.That(october.Accounts.Select(a => a.Name), Is.EqualTo(new[] { "IN" }));
    }

    // TC-REP-022 (AC6) and TC-ACC-060 (API part): an archived category and account are counted and marked.
    [Test]
    public async Task An_archived_category_and_account_are_counted_and_marked_as_archived()
    {
        var travel = await CategoryIdAsync(Me, "Travel");
        var uc = await BankAccountAsync(Me, "UC", UcDomestic);
        var inb = await BankAccountAsync(Me, "IN", InDomestic);
        await OnAccountAsync(travel, 20m, November(10), inb);
        await OnAccountAsync(_food, 10m, November(11), uc);

        var before = (await ReportAsync(Me, "month", "2026-11-15"))["BAM"];
        Assert.That(before.Categories.Concat(before.Accounts).Select(l => l.IsArchived), Has.All.False);

        await ArchiveCategoryAsync(Me, travel);
        await ArchiveAccountAsync(Me, inb);
        var after = (await ReportAsync(Me, "month", "2026-11-15"))["BAM"];

        Assert.That(after.Total, Is.EqualTo(30m));
        Assert.That(after.Categories.Single(c => c.Name == "Travel"), Has.Property(nameof(Line.Amount)).EqualTo(20m)
            .And.Property(nameof(Line.IsArchived)).True);
        Assert.That(after.Categories.Single(c => c.Name == "Food").IsArchived, Is.False);
        Assert.That(after.Accounts.Single(a => a.Name == "IN"), Has.Property(nameof(Line.Amount)).EqualTo(20m)
            .And.Property(nameof(Line.IsArchived)).True);
        Assert.That(after.Accounts.Single(a => a.Name == "UC").IsArchived, Is.False);
    }

    // TC-REP-023 (AC7): expenses without an account are their own group, last even when it is the largest.
    [Test]
    public async Task Expenses_without_an_account_are_a_group_that_is_always_last()
    {
        var uc = await BankAccountAsync(Me, "UC", UcDomestic);
        await OnAccountAsync(_food, 10m, November(10), uc);
        await CashAsync(_food, 50m, November(10));
        await AddExpenseOkAsync(Me, Body(_food, 20m, "BAM", November(10), "Card"));
        await OnAccountAsync(_food, 5m, November(3), uc);

        var accounts = (await ReportAsync(Me, "day", "2026-11-10"))["BAM"].Accounts;
        var control = (await ReportAsync(Me, "day", "2026-11-03"))["BAM"].Accounts;

        Assert.That(accounts.Select(a => (a.Name, a.Amount, a.Count)), Is.EqualTo(new (string?, decimal, int)[]
        {
            ("UC", 10m, 1), (null, 70m, 2),
        }));
        Assert.That(accounts.Last().Id, Is.Null);
        Assert.That(control.Select(a => a.Name), Is.EqualTo(new[] { "UC" }));
    }

    // TC-REP-025 (AC10): a renamed category or account shows its new name for an earlier period too.
    [Test]
    public async Task A_renamed_category_or_account_shows_its_new_name_for_an_earlier_period()
    {
        var uc = await BankAccountAsync(Me, "UC", UcDomestic);
        await OnAccountAsync(_food, 20m, "2026-10-10T12:00", uc);

        Assert.That((await Me.Api.PutAsync($"/api/categories/{_food}", new() { DataObject = new { name = "Groceries", color = "#E65100" } })).Status, Is.EqualTo(200));
        Assert.That((await ChangeAsync(Me, uc, Bank("UniCredit", UcDomestic))).Status, Is.EqualTo(200));

        var october = (await ReportAsync(Me, "month", "2026-10-15"))["BAM"];

        Assert.That(october.Categories, Has.Count.EqualTo(1));
        Assert.That(october.Categories[0], Has.Property(nameof(Line.Name)).EqualTo("Groceries")
            .And.Property(nameof(Line.Color)).EqualTo("#E65100").And.Property(nameof(Line.Amount)).EqualTo(20m));
        Assert.That(october.Accounts.Select(a => a.Name), Is.EqualTo(new[] { "UniCredit" }));
    }

    // TC-REP-030 (API part, AC11): accounts with amount, number and share, the largest first.
    [Test]
    public async Task Accounts_have_amount_number_and_share_and_the_largest_is_first()
    {
        var uc = await BankAccountAsync(Me, "UC", UcDomestic);
        var inb = await BankAccountAsync(Me, "IN", InDomestic);
        var wallet = await AddOkAsync(Me, Online("Wallet", currency: "BAM"));
        await OnAccountAsync(_food, 50m, November(10), uc);
        await OnAccountAsync(_food, 10m, November(11), uc);
        await OnAccountAsync(_food, 60m, November(12), inb);
        await AddExpenseOkAsync(Me, Body(_food, 30m, "BAM", November(13), "OnlineAccount", accountId: wallet));
        await CashAsync(_food, 20m, November(14));

        var accounts = (await ReportAsync(Me, "month", "2026-11-15"))["BAM"].Accounts;

        // IN before UC because of the name; "No account" last.
        Assert.That(accounts.Select(a => (a.Name, a.Amount, a.Count, a.Share)), Is.EqualTo(new (string?, decimal, int, decimal)[]
        {
            ("IN", 60m, 1, 35.3m), ("UC", 60m, 2, 35.3m), ("Wallet", 30m, 1, 17.6m), (null, 20m, 1, 11.8m),
        }));
    }
}
