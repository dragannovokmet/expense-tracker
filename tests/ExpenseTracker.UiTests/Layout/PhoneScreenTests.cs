using ExpenseTracker.UiTests.Components;
using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

namespace ExpenseTracker.UiTests.Layout;

/// <summary>
/// The pages without a phone test in their own area, on the mobile viewport of the test plan (390×844): nothing is off
/// the side of the screen and axe finds nothing.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class PhoneScreenTests : UiTestBase
{
    // The longest names the app accepts, without a space to break the line at.
    private static readonly string LongAccount = new('W', 50);
    private static readonly string LongCategory = new('W', 30);

    public override BrowserNewContextOptions ContextOptions()
    {
        var options = base.ContextOptions();
        options.ViewportSize = new() { Width = 390, Height = 844 };
        return options;
    }

    [SetUp]
    public async Task SignInNewUser() => await CreateSignedInUserAsync();

    [Test]
    public async Task Accounts_fit_a_phone_screen()
    {
        var api = new AccountsApi(Context.APIRequest);
        var account = await api.AddBankAccountAsync(LongAccount, AccountsApi.UniCredit);
        await api.AddCardAsync(account, LongAccount, "1234");
        var otherBank = await api.AddBankAccountAsync("Other bank", AccountsApi.UnknownBank, bankName: new string('W', 100));
        var online = await api.AddOnlineAccountAsync("Online", provider: new string('W', 50));

        await CheckAsync("/accounts", Page.GetByTestId("account-row").Nth(2));
        await CheckAsync($"/accounts/{otherBank}", Page.GetByTestId("account-bank"));
        await CheckAsync($"/accounts/{online}", Page.GetByTestId("account-provider"));
        await CheckAsync($"/accounts/{account}", Page.GetByText("1234").First);
        await CheckAsync("/accounts/new", Page.GetByRole(AriaRole.Heading).First);
    }

    [Test]
    public async Task Categories_fit_a_phone_screen()
    {
        var category = await new CategoriesApi(Context.APIRequest).AddAsync(LongCategory);

        await CheckAsync("/categories", Page.GetByText(LongCategory));
        await CheckAsync($"/categories/{category}", Page.GetByLabel("Name"));
        await CheckAsync("/categories/new", Page.GetByLabel("Name"));
    }

    [Test]
    public async Task Forms_of_expenses_and_of_the_plan_fit_a_phone_screen()
    {
        var api = Context.APIRequest;
        var category = await new CategoriesApi(api).AddAsync(LongCategory);
        var account = await new AccountsApi(api).AddBankAccountAsync(LongAccount, AccountsApi.UniCredit);
        var expense = await new ExpensesApi(api).AddAsync(999_999.99m, category, accountId: account, merchant: LongAccount);
        var item = await new PlannedApi(api).AddAsync("2090-12", LongAccount, 999_999.99m, category);

        await CheckAsync("/expenses/new", new ExpenseFormPage(Page).SaveButton);
        await CheckAsync($"/expenses/{expense}", new ExpenseFormPage(Page).SaveButton);
        await CheckAsync("/planned/new?month=2090-12", new PlannedFormPage(Page).SaveButton);
        await CheckAsync($"/planned/{item}", new PlannedFormPage(Page).SaveButton);
        await CheckAsync($"/planned/{item}/pay", Page.GetByRole(AriaRole.Heading).First);
    }

    [Test]
    public async Task Reports_fit_a_phone_screen()
    {
        var api = Context.APIRequest;
        var category = await new CategoriesApi(api).AddAsync(LongCategory);
        var account = await new AccountsApi(api).AddBankAccountAsync(LongAccount, AccountsApi.UniCredit);
        await new ExpensesApi(api).AddAsync(999_999.99m, category, date: "2026-10-05T12:00", accountId: account);
        await Page.Clock.InstallAsync(new() { TimeDate = new DateTime(2026, 10, 17, 10, 0, 0, DateTimeKind.Utc) });

        await CheckAsync("/reports", new ReportsPage(Page).Chart("BAM"));
    }

    // The paid item is the only way an expense shows the name of its item, and the group the name of the group.
    [Test]
    public async Task Links_of_an_expense_and_the_pages_of_its_group_fit_a_phone_screen()
    {
        var api = Context.APIRequest;
        var (expenses, groups, planned) = (new ExpensesApi(api), new GroupsApi(api), new PlannedApi(api));
        var category = await new CategoriesApi(api).AddAsync(LongCategory);
        var item = await planned.AddAsync("2090-12", new string('W', 100), 10m, category);
        await planned.PayAsync(item, 10m, category);
        var paid = (await expenses.ListAsync()).Single().Id;
        var group = await groups.AddAsync(new string('W', 50), note: new string('W', 100));
        await groups.PutInAsync(group, paid);
        await expenses.AddAsync(999_999.99m, category, merchant: new string('W', 100));

        await CheckAsync($"/expenses/{paid}", Page.GetByTestId("expense-planned-link"));
        await CheckAsync("/groups", Page.GetByTestId("group-row"));
        await CheckAsync($"/groups/{group}", Page.GetByTestId("group-expense"));
        await CheckAsync($"/groups/{group}/add", Page.GetByTestId("choose-row"));
        await CheckAsync($"/groups/{group}/edit", Page.GetByLabel("Name"));
    }

    // The page used to have no title of its own. The header is the way back into the app.
    [Test]
    public async Task A_page_that_does_not_exist_has_the_header_and_its_title_and_fits_a_phone_screen()
    {
        await CheckAsync("/no-such-page", Page.GetByRole(AriaRole.Heading, new() { Name = "Not Found" }));

        await Expect(Page).ToHaveTitleAsync("Not found - Expense Tracker");
        await Expect(new NavBar(Page).SignOutButton).ToBeVisibleAsync();
    }

    private async Task CheckAsync(string path, ILocator content)
    {
        await Page.GotoAsync(path);
        await Expect(content).ToBeVisibleAsync(new() { Timeout = Timeouts.AppLoad });
        await Page.AssertNothingWiderThanTheScreenAsync();
        await Page.AssertNoAccessibilityViolationsAsync($"{path} on a phone");
    }
}
