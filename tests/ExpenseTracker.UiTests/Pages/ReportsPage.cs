using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Pages;

/// <summary>One row of the table by category or by account, as shown.</summary>
public sealed record ReportRow(string Name, string Amount, string Count, string Share);

/// <summary>Page object for the reports page. It offers locators and actions; assertions are in the tests.</summary>
public sealed class ReportsPage(IPage page)
{
    public const string Path = "/reports";

    public ILocator Title => page.GetByTestId("reports-title");
    public ILocator Kind => page.GetByLabel("Period", new() { Exact = true });
    public ILocator DateField => page.GetByLabel("Date", new() { Exact = true });
    public ILocator Previous => page.GetByTestId("report-previous");
    public ILocator Next => page.GetByTestId("report-next");

    /// <summary>The period of the report on the screen, written as the page writes it (<c>November 2026</c>).</summary>
    public ILocator PeriodText => page.GetByTestId("report-period");

    public ILocator Results => page.GetByTestId("report-results");
    public ILocator EmptyMessage => page.GetByTestId("report-empty");
    public ILocator LoadError => page.GetByTestId("report-error");
    public ILocator RetryButton => page.GetByTestId("report-retry");

    public ILocator Sections => page.GetByTestId("report-currency");

    /// <summary>The report of one currency, by its ISO code (<c>BAM</c> is shown as KM).</summary>
    public ILocator Section(string currency) =>
        page.Locator($"[data-testid=report-currency][data-currency={currency}]");

    public ILocator Total(string currency) => Section(currency).GetByTestId("report-total");
    public ILocator Count(string currency) => Section(currency).GetByTestId("report-count");
    public ILocator Chart(string currency) => Section(currency).GetByTestId("category-chart");
    public ILocator Bars(string currency) => Chart(currency).GetByTestId("chart-bar");
    public ILocator ChartNames(string currency) => Chart(currency).GetByTestId("chart-name");
    public ILocator ChartAmounts(string currency) => Chart(currency).GetByTestId("chart-amount");

    /// <summary>The table by category of one currency, found by its role and name, as a screen reader finds it.</summary>
    public ILocator CategoryTable(string label) =>
        page.GetByRole(AriaRole.Table, new() { Name = $"Spending by category in {label}" });

    /// <summary>Opens the page and waits until the first report is shown (or the empty message).</summary>
    public async Task GotoAsync()
    {
        await OpenAsync();
        await Expect(Results).ToBeVisibleAsync(new() { Timeout = Timeouts.AppLoad });
        await Expect(Results).ToHaveAttributeAsync("aria-busy", "false", new() { Timeout = Timeouts.AppLoad });
    }

    /// <summary>Opens the page and waits for its title only, for tests where the report is not expected to appear.</summary>
    public async Task OpenAsync()
    {
        await page.GotoAsync(Path);
        await Expect(Title).ToBeVisibleAsync(new() { Timeout = Timeouts.AppLoad });
    }

    public Task ChooseKindAsync(string label) =>
        Kind.SelectOptionAsync(new SelectOptionValue { Label = label });

    /// <summary>Types a date (<c>2026-11-25</c>) into the date field.</summary>
    public Task ChooseDateAsync(string isoDate) => DateField.FillAsync(isoDate);

    public async Task<IReadOnlyList<string>> CurrencyCodesAsync() =>
        [.. await Sections.EvaluateAllAsync<string[]>("els => els.map(e => e.getAttribute('data-currency'))")];

    public Task<IReadOnlyList<ReportRow>> CategoryRowsAsync(string currency) =>
        RowsAsync(Section(currency).GetByTestId("category-row"), "category");

    public Task<IReadOnlyList<ReportRow>> AccountRowsAsync(string currency) =>
        RowsAsync(Section(currency).GetByTestId("account-row"), "account");

    private static async Task<IReadOnlyList<ReportRow>> RowsAsync(ILocator rows, string prefix)
    {
        var result = new List<ReportRow>();
        foreach (var row in await rows.AllAsync())
        {
            result.Add(new ReportRow(
                (await row.GetByTestId($"{prefix}-name").InnerTextAsync()).Trim(),
                (await row.GetByTestId($"{prefix}-amount").InnerTextAsync()).Trim(),
                (await row.GetByTestId($"{prefix}-count").InnerTextAsync()).Trim(),
                (await row.GetByTestId($"{prefix}-share").InnerTextAsync()).Trim()));
        }

        return result;
    }
}
