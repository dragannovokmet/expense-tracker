using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Reports;

/// <summary>US-REP-01 and US-REP-02 on the page: totals per currency and the split by category and by account.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class ReportContentTests : ReportsUiTestBase
{
    [SetUp]
    public Task SetClock() => SetLocalNowAsync(2026, 11, 18);

    // TC-REP-009 (UI part), equivalence partitions: every currency has its own total, in the order of the code.
    [Test]
    [Property("TestCase", "TC-REP-009")]
    public async Task Every_currency_has_its_own_total_and_there_is_no_mixed_total()
    {
        var food = await CategoryAsync("Food");
        await Expenses.AddAsync(200m, food, date: "2026-11-10T12:00");
        await Expenses.AddAsync(50m, food, date: "2026-11-11T12:00");
        await Expenses.AddAsync(15m, food, "EUR", "2026-11-12T12:00");
        await Expenses.AddAsync(20m, food, "USD", "2026-11-13T12:00");
        await Expenses.AddAsync(10m, food, "CAD", "2026-11-14T12:00");

        await Reports.GotoAsync();

        Assert.That(await Reports.CurrencyCodesAsync(), Is.EqualTo(new[] { "BAM", "CAD", "EUR", "USD" }));
        await Expect(Reports.Total("BAM")).ToHaveTextAsync("KM 250.00");
        await Expect(Reports.Total("CAD")).ToHaveTextAsync("CAD 10.00");
        await Expect(Reports.Total("EUR")).ToHaveTextAsync("EUR 15.00");
        await Expect(Reports.Total("USD")).ToHaveTextAsync("USD 20.00");
        await Expect(Reports.Results).Not.ToContainTextAsync("295.00");
    }

    // TC-REP-018 (UI part): amount, number and share per category; each currency has its own list.
    [Test]
    [Property("TestCase", "TC-REP-018")]
    public async Task Categories_have_amount_number_and_share_in_each_currency()
    {
        var (food, fuel, bills, health, travel) = (await CategoryAsync("Food"), await CategoryAsync("Fuel"),
            await CategoryAsync("Bills"), await CategoryAsync("Health"), await CategoryAsync("Travel"));
        await Expenses.AddAsync(100m, food, date: "2026-11-10T12:00");
        await Expenses.AddAsync(50m, food, date: "2026-11-11T12:00");
        await Expenses.AddAsync(150m, fuel, date: "2026-11-12T12:00");
        await Expenses.AddAsync(100m, health, date: "2026-11-13T12:00");
        await Expenses.AddAsync(25m, bills, date: "2026-11-14T12:00");
        await Expenses.AddAsync(75m, bills, date: "2026-11-15T12:00");
        await Expenses.AddAsync(30m, travel, "EUR", "2026-11-16T12:00");
        await Expenses.AddAsync(10m, food, "EUR", "2026-11-17T12:00");

        await Reports.GotoAsync();

        // Equal amounts follow the order of the category list: Food before Fuel, Bills before Health.
        await Expect(Reports.Total("BAM")).ToHaveTextAsync("KM 500.00");
        Assert.That(await Reports.CategoryRowsAsync("BAM"), Is.EqualTo(new[]
        {
            new ReportRow("Food", "KM 150.00", "2", "30.0%"),
            new ReportRow("Fuel", "KM 150.00", "1", "30.0%"),
            new ReportRow("Bills", "KM 100.00", "2", "20.0%"),
            new ReportRow("Health", "KM 100.00", "1", "20.0%"),
        }));
        Assert.That(await Reports.CategoryRowsAsync("EUR"), Is.EqualTo(new[]
        {
            new ReportRow("Travel", "EUR 30.00", "1", "75.0%"),
            new ReportRow("Food", "EUR 10.00", "1", "25.0%"),
        }));
    }

    // TC-REP-022 (UI part) and TC-ACC-060 (UI part): an archived category and account are counted and marked.
    [Test]
    [Property("TestCase", "TC-REP-022")]
    [Property("TestCase", "TC-ACC-060")]
    public async Task An_archived_category_and_account_are_counted_and_marked_as_archived()
    {
        var (food, travel) = (await CategoryAsync("Food"), await CategoryAsync("Travel"));
        var uc = await Accounts.AddBankAccountAsync("UC", AccountsApi.UniCredit);
        var intesa = await Accounts.AddBankAccountAsync("IN", AccountsApi.Intesa);
        await Expenses.AddAsync(20m, travel, accountId: intesa, date: "2026-11-10T12:00");
        await Expenses.AddAsync(5m, travel, accountId: intesa, date: "2026-11-11T12:00");
        await Expenses.AddAsync(10m, food, accountId: uc, date: "2026-11-12T12:00");

        // Control: nothing is marked before archiving.
        await Reports.GotoAsync();
        Assert.That((await Reports.CategoryRowsAsync("BAM")).Select(r => r.Name), Is.EqualTo(new[] { "Travel", "Food" }));
        Assert.That((await Reports.AccountRowsAsync("BAM")).Select(r => r.Name), Is.EqualTo(new[] { "IN", "UC" }));

        await Categories.ArchiveAsync(travel);
        await Accounts.ArchiveAccountAsync(intesa);
        await Page.ReloadAsync();
        await Expect(Reports.Total("BAM")).ToHaveTextAsync("KM 35.00", new() { Timeout = Timeouts.AppLoad });

        Assert.That(await Reports.CategoryRowsAsync("BAM"), Is.EqualTo(new[]
        {
            new ReportRow("Travel (archived)", "KM 25.00", "2", "71.4%"),
            new ReportRow("Food", "KM 10.00", "1", "28.6%"),
        }));
        Assert.That(await Reports.AccountRowsAsync("BAM"), Is.EqualTo(new[]
        {
            new ReportRow("IN (archived)", "KM 25.00", "2", "71.4%"),
            new ReportRow("UC", "KM 10.00", "1", "28.6%"),
        }));
    }

    // TC-REP-023 (UI part): expenses without an account are "No account", last although it is the largest.
    [Test]
    [Property("TestCase", "TC-REP-023")]
    public async Task Expenses_without_an_account_are_listed_last_as_No_account()
    {
        var food = await CategoryAsync("Food");
        var uc = await Accounts.AddBankAccountAsync("UC", AccountsApi.UniCredit);
        await Expenses.AddAsync(10m, food, accountId: uc, date: "2026-11-10T12:00");
        await Expenses.AddAsync(50m, food, paymentMethod: "Cash", date: "2026-11-10T13:00");
        await Expenses.AddAsync(20m, food, date: "2026-11-10T14:00");
        await Expenses.AddAsync(5m, food, accountId: uc, date: "2026-11-03T12:00");
        await Reports.GotoAsync();
        await Reports.ChooseKindAsync("Day");

        await Reports.ChooseDateAsync("2026-11-10");
        await Expect(Reports.PeriodText).ToHaveTextAsync("10 November 2026");
        Assert.That(await Reports.AccountRowsAsync("BAM"), Is.EqualTo(new[]
        {
            new ReportRow("UC", "KM 10.00", "1", "12.5%"),
            new ReportRow("No account", "KM 70.00", "2", "87.5%"),
        }));

        // Control: a day with only an expense of an account has no "No account" row.
        await Reports.ChooseDateAsync("2026-11-03");
        await Expect(Reports.PeriodText).ToHaveTextAsync("3 November 2026");
        Assert.That((await Reports.AccountRowsAsync("BAM")).Select(r => r.Name), Is.EqualTo(new[] { "UC" }));
    }

    // TC-REP-024 (UI part), boundary values: a small share is "<0.1%", and amounts of 1000 and more have a separator.
    [Test]
    [Property("TestCase", "TC-REP-024")]
    public async Task A_small_share_is_below_a_tenth_and_thousands_have_a_separator()
    {
        var (food, fuel) = (await CategoryAsync("Food"), await CategoryAsync("Fuel"));
        await Expenses.AddAsync(0.01m, fuel, date: "2026-11-10T12:00");
        await Expenses.AddAsync(9999.99m, food, date: "2026-11-11T12:00");
        await Expenses.AddAsync(999.99m, food, date: "2026-10-10T12:00");
        await Expenses.AddAsync(1000m, food, date: "2026-09-10T12:00");
        await Expenses.AddAsync(1234.5m, food, date: "2026-08-10T12:00");
        await Reports.GotoAsync();

        await Expect(Reports.Total("BAM")).ToHaveTextAsync("KM 10,000.00");
        Assert.That(await Reports.CategoryRowsAsync("BAM"), Is.EqualTo(new[]
        {
            new ReportRow("Food", "KM 9,999.99", "1", "100.0%"),
            new ReportRow("Fuel", "KM 0.01", "1", "<0.1%"),
        }));

        // The format of the amounts (US-REP-01/AC21): no separator below 1000, a comma from 1000.
        await Reports.ChooseDateAsync("2026-10-10");
        await Expect(Reports.Total("BAM")).ToHaveTextAsync("KM 999.99");
        await Reports.ChooseDateAsync("2026-09-10");
        await Expect(Reports.Total("BAM")).ToHaveTextAsync("KM 1,000.00");
        await Reports.ChooseDateAsync("2026-08-10");
        await Expect(Reports.Total("BAM")).ToHaveTextAsync("KM 1,234.50");
    }

    // TC-REP-025 (UI part): a renamed category or account shows its new name and color for an earlier period.
    [Test]
    [Property("TestCase", "TC-REP-025")]
    public async Task A_renamed_category_and_account_show_their_new_names_for_an_earlier_period()
    {
        var food = await CategoryAsync("Food");
        var uc = await Accounts.AddBankAccountAsync("UC", AccountsApi.UniCredit);
        await Expenses.AddAsync(20m, food, accountId: uc, date: "2026-10-10T12:00");
        await Categories.RenameAsync(food, "Groceries", "#E65100");
        await Accounts.RenameBankAccountAsync(uc, "UniCredit", AccountsApi.UniCredit);
        await Reports.GotoAsync();

        await Reports.ChooseDateAsync("2026-10-15");

        await Expect(Reports.PeriodText).ToHaveTextAsync("October 2026");
        Assert.That(await Reports.CategoryRowsAsync("BAM"), Is.EqualTo(new[] { new ReportRow("Groceries", "KM 20.00", "1", "100.0%") }));
        Assert.That(await Reports.AccountRowsAsync("BAM"), Is.EqualTo(new[] { new ReportRow("UniCredit", "KM 20.00", "1", "100.0%") }));
        await Expect(Reports.Bars("BAM")).ToHaveAttributeAsync("fill", "#E65100");
        await Expect(Reports.Section("BAM")).Not.ToContainTextAsync("Food");
    }

    // TC-REP-030 (UI part): accounts with amount, number and share, the largest first.
    [Test]
    [Property("TestCase", "TC-REP-030")]
    public async Task Accounts_have_amount_number_and_share_and_the_largest_is_first()
    {
        var food = await CategoryAsync("Food");
        var uc = await Accounts.AddBankAccountAsync("UC", AccountsApi.UniCredit);
        var intesa = await Accounts.AddBankAccountAsync("IN", AccountsApi.Intesa);
        var wallet = await Accounts.AddOnlineAccountAsync("Wallet");
        await Expenses.AddAsync(50m, food, accountId: uc, date: "2026-11-10T12:00");
        await Expenses.AddAsync(10m, food, accountId: uc, date: "2026-11-11T12:00");
        await Expenses.AddAsync(60m, food, accountId: intesa, date: "2026-11-12T12:00");
        await Expenses.AddAsync(30m, food, paymentMethod: "OnlineAccount", accountId: wallet, date: "2026-11-13T12:00");
        await Expenses.AddAsync(20m, food, paymentMethod: "Cash", date: "2026-11-14T12:00");

        await Reports.GotoAsync();

        // IN before UC because of the name; "No account" last.
        Assert.That(await Reports.AccountRowsAsync("BAM"), Is.EqualTo(new[]
        {
            new ReportRow("IN", "KM 60.00", "1", "35.3%"),
            new ReportRow("UC", "KM 60.00", "2", "35.3%"),
            new ReportRow("Wallet", "KM 30.00", "1", "17.6%"),
            new ReportRow("No account", "KM 20.00", "1", "11.8%"),
        }));
    }
}
