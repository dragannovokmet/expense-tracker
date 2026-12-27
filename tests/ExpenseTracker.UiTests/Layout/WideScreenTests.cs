using System.Globalization;

using ExpenseTracker.UiTests.Components;
using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

namespace ExpenseTracker.UiTests.Layout;

/// <summary>The width of the pages on a wide screen, and the app name as a link.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class WideScreenTests : UiTestBase
{
    public override BrowserNewContextOptions ContextOptions()
    {
        var options = base.ContextOptions();
        options.ViewportSize = new() { Width = 1600, Height = 900 };
        return options;
    }

    // 1200 px is the whole content with 12 px of space on each side. The title of the page is as wide as its content.
    // The chart keeps its own size (650 px), or its text would grow with the page.
    [Test]
    public async Task Pages_with_lists_are_wide_and_the_chart_of_the_reports_keeps_its_size()
    {
        await CreateSignedInUserAsync();
        var food = await new CategoriesApi(Context.APIRequest).FindAsync("Food");
        var today = LocalNow().ToString("yyyy-MM-dd'T'00:00", CultureInfo.InvariantCulture);
        await new ExpensesApi(Context.APIRequest).AddAsync(10m, food.Id, date: today);

        await Page.GotoAsync("/reports");

        var chart = new ReportsPage(Page).Chart("BAM");
        await Expect(chart).ToBeVisibleAsync(new() { Timeout = Timeouts.AppLoad });
        await ExpectWidthAsync(Page.GetByTestId("reports-title"), 1176);
        await ExpectWidthAsync(chart, 650);
    }

    [TestCase("/login")]
    [TestCase("/register")]
    public async Task Sign_in_and_registration_are_narrow(string path)
    {
        await Page.GotoAsync(path);

        await ExpectWidthAsync(NarrowContent, 640);
    }

    // Every page that is one form: a page that loses its narrow layout fails here.
    [Test]
    public async Task Pages_with_a_form_are_narrow()
    {
        await CreateSignedInUserAsync();
        var api = Context.APIRequest;
        var month = LocalNow().AddMonths(1).ToString("yyyy-MM", CultureInfo.InvariantCulture);
        var food = (await new CategoriesApi(api).FindAsync("Food")).Id;
        var account = await new AccountsApi(api).AddBankAccountAsync("UC", AccountsApi.UniCredit);
        var expense = await new ExpensesApi(api).AddAsync(10m, food);
        var group = await new GroupsApi(api).AddAsync("Trip");
        var item = await new PlannedApi(api).AddAsync(month, "Rent", 10m, food);

        foreach (var path in new[]
        {
            "/accounts/new", $"/accounts/{account}", "/categories/new", $"/categories/{food}", "/expenses/new", $"/expenses/{expense}",
            "/groups/new", $"/groups/{group}/edit", "/planned/new", $"/planned/{item}", $"/planned/{item}/pay",
        })
        {
            // The last address in the output of a failed test is the page that failed.
            TestContext.Out.WriteLine(path);
            await Page.GotoAsync(path);
            await ExpectWidthAsync(NarrowContent, 640);
        }
    }

    // The months of the app follow the time zone of the user. By UTC, the first hour or two of a month would still be
    // the month before, and the report of the current month would be empty.
    private static DateTimeOffset LocalNow() =>
        TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("Europe/Sarajevo"));

    private ILocator NarrowContent => Page.GetByTestId("narrow-content");

    private async Task ExpectWidthAsync(ILocator element, int width)
    {
        await Expect(element).ToBeVisibleAsync(new() { Timeout = Timeouts.AppLoad });
        var box = (await element.BoundingBoxAsync())!;
        Assert.That(box.Width, Is.EqualTo(width).Within(1));
    }

    [Test]
    public async Task The_app_name_opens_the_start_page()
    {
        await CreateSignedInUserAsync();
        await Page.GotoAsync("/accounts/new");

        await new NavBar(Page).AppName.ClickAsync(new() { Timeout = Timeouts.AppLoad });

        await Expect(new ExpensesPage(Page).Title).ToBeVisibleAsync();
    }
}
