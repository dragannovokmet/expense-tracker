using System.Globalization;

using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Expenses;

/// <summary>The Export button of the expense list (US-CSV-01). The format of the file is checked by the API tests.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class ExportTests : ExpensesUiTestBase
{
    private const string Header =
        "Date;Amount;Currency;Category;Payment method;Account;Card;Merchant;Description;Note;Group";

    private const string Failed = "Could not export the expenses. Try again.";
    private const string ExportRoute = "**/api/expenses/export*";
    private static readonly Regex ListRoute = new(@"/api/expenses\?");

    private async Task<ExpensesPage> OpenListAsync()
    {
        var list = new ExpensesPage(Page);
        await list.GotoAsync();
        await Expect(list.ExportButton).ToBeEnabledAsync();
        return list;
    }

    /// <summary>Clicks Export and returns the downloaded file: its name and its lines (the header row first).</summary>
    private async Task<(string Name, string[] Lines)> ExportAsync(ExpensesPage list, bool withKeyboard = false)
    {
        var download = await Page.RunAndWaitForDownloadAsync(() =>
            withKeyboard ? list.ExportButton.PressAsync("Enter") : list.ExportButton.ClickAsync());
        var text = await File.ReadAllTextAsync(await download.PathAsync());

        return (download.SuggestedFilename, text.Split("\r\n", StringSplitOptions.RemoveEmptyEntries));
    }

    /// <summary>The amounts of the records as written in the file, without the header row.</summary>
    private async Task<string[]> ExportedAmountsAsync(ExpensesPage list) =>
        [.. (await ExportAsync(list)).Lines.Skip(1).Select(line => line.Split(';')[1])];

    private static string Today() =>
        TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("Europe/Sarajevo"))
            .ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    [Test]
    [Property("TestCase", "TC-CSV-001")]
    public async Task Export_downloads_a_file_named_by_today_with_all_columns()
    {
        const string Number = "3380001234567863";
        var account = await Accounts.AddBankAccountAsync("UC", Number);
        var food = await CategoryIdAsync("Food");
        await Expenses.AddAsync(10m, food, date: "2026-11-01T12:00", accountId: account);
        await Expenses.AddAsync(20m, food, date: "2026-11-02T12:00");
        var list = await OpenListAsync();

        var before = Today();
        // With the keyboard, because the focus is checked at the end: in WebKit a mouse click does not focus a button.
        var (name, lines) = await ExportAsync(list, withKeyboard: true);
        var after = Today();

        Assert.That(name, Is.EqualTo($"expenses-{before}.csv").Or.EqualTo($"expenses-{after}.csv"));
        Assert.That(lines[0].TrimStart('\uFEFF'), Is.EqualTo(Header));
        Assert.That(lines.Skip(1).Select(l => l.Split(';').Length), Is.EqualTo(new[] { 11, 11 }));
        Assert.That(string.Join('\n', lines), Does.Not.Contain(Number).And.Not.Contain("BA393380001234567863"));
        await Expect(list.ExportButton).ToBeFocusedAsync();
    }

    [Test]
    [Property("TestCase", "TC-CSV-002")]
    public async Task The_file_has_all_filtered_expenses_of_all_pages_in_the_order_of_the_list()
    {
        var food = await CategoryIdAsync("Food");
        var fuel = await CategoryIdAsync("Fuel");
        for (var i = 1; i <= 21; i++)
        {
            // Amounts in another order than the dates, so the sorting by amount is visible. The newest expense must not have
            // the lowest amount: the wait for the sorted list below would then pass before the list is sorted.
            await Expenses.AddAsync(((i + 1) * 8 % 21) + 1, food, date: $"2026-11-{i:00}T12:00", merchant: "Bingo");
        }

        await Expenses.AddAsync(500m, fuel, date: "2026-11-05T12:00", merchant: "Pump");
        await Expenses.AddAsync(600m, fuel, date: "2026-11-06T12:00", merchant: "Pump");
        await Expenses.AddAsync(700m, food, date: "2026-10-05T12:00", merchant: "Bingo");
        var list = await OpenListAsync();

        await list.OpenFiltersAsync();
        await list.From.FillAsync("2026-11-01");
        await list.To.FillAsync("2026-11-30");
        await list.FilterOption("Food").CheckAsync();
        await list.Search.FillAsync("bingo");
        await list.ApplyFilters.ClickAsync();
        await Expect(list.TotalCount).ToHaveTextAsync("21 expenses");
        await list.SortBy.SelectOptionAsync("amount");
        await list.Order.SelectOptionAsync("asc");
        await Expect(list.Rows.First.GetByTestId("expense-amount")).ToHaveTextAsync("KM 1.00");
        await list.NextPage.ClickAsync();
        await Expect(list.PageInfo).ToHaveTextAsync("Page 2 of 2");
        await Expect(list.Rows).ToHaveCountAsync(1);

        var filtered = await ExportedAmountsAsync(list);

        Assert.That(filtered, Is.EqualTo(Enumerable.Range(1, 21).Select(a => $"{a},00")));

        await list.ClearFilters.ClickAsync();
        await list.SortBy.SelectOptionAsync("date");
        await list.Order.SelectOptionAsync("desc");
        await Expect(list.TotalCount).ToHaveTextAsync("24 expenses");

        var dates = (await ExportAsync(list)).Lines.Skip(1).Select(l => l.Split(';')[0]).ToList();

        Assert.That(dates, Has.Count.EqualTo(24));
        Assert.That(dates, Is.Ordered.Descending);
    }

    [Test]
    [Property("TestCase", "TC-CSV-008")]
    public async Task Without_matching_expenses_the_file_has_only_the_header_row()
    {
        await Expenses.AddAsync(10m, await CategoryIdAsync("Food"), merchant: "Bingo");
        var list = await OpenListAsync();

        await list.OpenFiltersAsync();
        await list.Search.FillAsync("nothing");
        await list.ApplyFilters.ClickAsync();
        await Expect(list.NoResultsMessage).ToBeVisibleAsync();
        Assert.That((await ExportAsync(list)).Lines, Has.Length.EqualTo(1));

        await list.Search.FillAsync("bingo");
        await list.ApplyFilters.ClickAsync();
        await Expect(list.Rows).ToHaveCountAsync(1);
        Assert.That((await ExportAsync(list)).Lines, Has.Length.EqualTo(2));
    }

    // Error guessing: the server answers with an error, then the connection is lost.
    [Test]
    [Property("TestCase", "TC-CSV-010")]
    public async Task A_failed_export_shows_a_message_downloads_nothing_and_keeps_the_list()
    {
        await Expenses.AddAsync(10m, await CategoryIdAsync("Food"));
        var list = await OpenListAsync();
        var downloads = 0;
        Page.Download += (_, _) => downloads++;

        await Page.RouteAsync(ExportRoute, route => route.FulfillAsync(new()
        {
            Status = 500,
            Headers = new Dictionary<string, string>
            {
                ["Access-Control-Allow-Origin"] = TestSettings.WebBaseUrl,
                ["Access-Control-Allow-Credentials"] = "true",
            },
        }));
        // With the keyboard, because the focus is checked: in WebKit a mouse click does not focus a button.
        await list.ExportButton.PressAsync("Enter");

        await Expect(list.ExportError).ToHaveTextAsync(Failed);
        await Expect(list.Rows).ToHaveCountAsync(1);
        await Expect(list.ExportButton).ToBeFocusedAsync();

        await Page.UnrouteAsync(ExportRoute);
        await Page.RouteAsync(ExportRoute, route => route.AbortAsync());
        var failed = Page.WaitForRequestAsync("**/api/expenses/export*");
        await list.ExportButton.ClickAsync();
        await failed;

        await Expect(list.ExportError).ToHaveTextAsync(Failed);
        await Expect(list.Rows).ToHaveCountAsync(1);

        await Page.UnrouteAsync(ExportRoute);
        await ExportAsync(list);

        await Expect(list.ExportError).ToHaveCountAsync(0);
        Assert.That(downloads, Is.EqualTo(1), "only the export that worked made a file");
    }

    // Error guessing: the server made the file, but the browser cannot save it: the script does not load, or it
    // fails while saving. The button must not stay locked, so a second click asks the server again.
    [TestCase(null)]
    [TestCase("export function downloadFile() { throw new Error('cannot save'); }")]
    [Property("TestCase", "TC-CSV-010")]
    public async Task A_file_the_browser_cannot_save_shows_the_message_and_export_can_be_clicked_again(string? script)
    {
        await Expenses.AddAsync(10m, await CategoryIdAsync("Food"));
        var list = await OpenListAsync();
        await Page.RouteAsync("**/js/download*.js", route => script is null
            ? route.AbortAsync()
            : route.FulfillAsync(new() { ContentType = "text/javascript", Body = script }));
        var requests = 0;
        Page.Request += (_, request) => requests += request.Url.Contains("/api/expenses/export") ? 1 : 0;

        await list.ExportButton.ClickAsync();

        await Expect(list.ExportError).ToHaveTextAsync(Failed);
        await Expect(list.ExportButton).ToHaveAttributeAsync("aria-busy", "false");

        await list.ExportButton.ClickAsync();

        await Expect(list.ExportError).ToHaveTextAsync(Failed);
        await Expect(list.ExportButton).ToHaveAttributeAsync("aria-busy", "false");
        Assert.That(requests, Is.EqualTo(2));
    }

    // Error guessing: the fields of the filter differ from the list on the screen.
    [Test]
    [Property("TestCase", "TC-CSV-012")]
    public async Task A_filter_that_is_not_applied_is_not_used()
    {
        var food = await CategoryIdAsync("Food");
        await Expenses.AddAsync(5m, food, date: "2026-11-01T12:00");
        await Expenses.AddAsync(50m, food, date: "2026-11-02T12:00");
        var list = await OpenListAsync();
        await list.OpenFiltersAsync();
        await list.MinimumAmount.FillAsync("10");
        await list.ApplyFilters.ClickAsync();
        await Expect(list.Rows).ToHaveCountAsync(1);

        await list.MinimumAmount.FillAsync("1");
        Assert.That(await ExportedAmountsAsync(list), Is.EqualTo(new[] { "50,00" }), "typed, not applied");

        await list.MinimumAmount.FillAsync("1,000");
        await list.ApplyFilters.ClickAsync();
        await Expect(list.AmountError).ToHaveTextAsync("Amount can have at most 2 decimals.");
        await Expect(list.Rows).ToHaveCountAsync(1);
        Assert.That(await ExportedAmountsAsync(list), Is.EqualTo(new[] { "50,00" }), "not valid");

        await list.MinimumAmount.FillAsync("1");
        await list.ApplyFilters.ClickAsync();
        await Expect(list.Rows).ToHaveCountAsync(2);
        Assert.That(await ExportedAmountsAsync(list), Is.EqualTo(new[] { "50,00", "5,00" }), "control");
    }

    // Error guessing: the second click comes while the file is being made.
    [Test]
    [Property("TestCase", "TC-CSV-013")]
    public async Task A_double_click_while_the_file_is_being_made_sends_one_request()
    {
        await Expenses.AddAsync(10m, await CategoryIdAsync("Food"));
        var list = await OpenListAsync();
        var requests = 0;
        var release = new TaskCompletionSource();
        await Page.RouteAsync(ExportRoute, async route =>
        {
            requests++;
            await release.Task;
            await route.ContinueAsync();
        });
        var downloads = 0;
        Page.Download += (_, _) => downloads++;

        await list.ExportButton.DblClickAsync();
        await list.ExportButton.ClickAsync();
        await Page.RunAndWaitForDownloadAsync(() =>
        {
            release.SetResult();
            return Task.CompletedTask;
        });

        await ExportAsync(list);

        Assert.That((requests, downloads), Is.EqualTo((2, 2)), "one for the clicks while waiting, one for the later click");
    }

    // Error guessing: the file is made before the second click of the double click arrives.
    [Test]
    [Property("TestCase", "TC-CSV-013")]
    public async Task A_double_click_makes_one_file_also_when_the_answer_is_quick()
    {
        await Expenses.AddAsync(10m, await CategoryIdAsync("Food"));
        var list = await OpenListAsync();
        var requests = 0;
        Page.Request += (_, request) => requests += request.Url.Contains("/api/expenses/export") ? 1 : 0;

        // The two clicks of one double click, with the answer of the first one in between.
        var box = (await list.ExportButton.BoundingBoxAsync())!;
        await Page.Mouse.MoveAsync(box.X + (box.Width / 2), box.Y + (box.Height / 2));
        await Page.RunAndWaitForDownloadAsync(async () =>
        {
            await Page.Mouse.DownAsync(new() { ClickCount = 1 });
            await Page.Mouse.UpAsync(new() { ClickCount = 1 });
        });
        await Expect(list.ExportButton).ToHaveAttributeAsync("aria-busy", "false");
        await Page.Mouse.DownAsync(new() { ClickCount = 2 });
        await Page.Mouse.UpAsync(new() { ClickCount = 2 });

        await ExportAsync(list);

        Assert.That(requests, Is.EqualTo(2), "one for the double click, one for the later click");
    }

    [Test]
    [Property("TestCase", "TC-CSV-017")]
    public async Task Export_waits_for_the_list()
    {
        await Expenses.AddAsync(10m, await CategoryIdAsync("Food"));
        var release = new TaskCompletionSource();
        await Page.RouteAsync(ListRoute, async route =>
        {
            await release.Task;
            await route.ContinueAsync();
        });
        var list = new ExpensesPage(Page);
        await list.GotoAsync();

        await Expect(Page.GetByTestId("expenses-loading")).ToBeVisibleAsync();
        await Expect(list.ExportButton).ToBeDisabledAsync();
        release.SetResult();
        await Expect(list.Rows).ToHaveCountAsync(1);
        await Expect(list.ExportButton).ToBeEnabledAsync();

        // A new filter is loading: the old list is still on the screen.
        await Page.UnrouteAsync(ListRoute);
        var again = new TaskCompletionSource();
        await Page.RouteAsync(ListRoute, async route =>
        {
            await again.Task;
            await route.ContinueAsync();
        });
        await list.SortBy.SelectOptionAsync("amount");
        await Expect(list.Results).ToHaveAttributeAsync("aria-busy", "true");
        await Expect(list.ExportButton).ToBeDisabledAsync();
        again.SetResult();
        await Expect(list.ExportButton).ToBeEnabledAsync();

        await Page.UnrouteAsync(ListRoute);
        await Page.RouteAsync(ListRoute, route => route.AbortAsync());
        await Page.ReloadAsync();
        await Expect(list.LoadError).ToBeVisibleAsync(new() { Timeout = Timeouts.AppLoad });
        await Expect(list.ExportButton).ToBeDisabledAsync();

        await Page.UnrouteAsync(ListRoute);
        await list.RetryButton.ClickAsync();
        await Expect(list.Rows).ToHaveCountAsync(1);
        await Expect(list.ExportButton).ToBeEnabledAsync();
    }

    [Test]
    [Property("TestCase", "TC-CSV-017")]
    public async Task Export_is_offered_to_a_user_without_expenses()
    {
        var list = await OpenListAsync();

        await Expect(list.EmptyMessage).ToHaveTextAsync("No expenses yet.");
        Assert.That((await ExportAsync(list)).Lines, Has.Length.EqualTo(1));
    }
}
