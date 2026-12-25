using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Pages;

/// <summary>Page object for the list of groups.</summary>
public sealed class GroupsPage(IPage page)
{
    public const string Path = "/groups";

    public ILocator Title => page.GetByTestId("groups-title");
    public ILocator AddGroupButton => page.GetByTestId("add-group");
    public ILocator Rows => page.GetByTestId("group-row");
    public ILocator Names => page.GetByTestId("group-name");
    public ILocator EmptyMessage => page.GetByTestId("groups-empty");
    public ILocator Error => page.GetByTestId("groups-error");
    public ILocator RetryButton => page.GetByTestId("groups-retry");
    public ILocator Notice => page.GetByTestId("groups-notice");

    public ILocator Row(string name) =>
        Rows.Filter(new() { Has = page.GetByTestId("group-name").GetByText(name, new() { Exact = true }) });

    public ILocator Count(string name) => Row(name).GetByTestId("group-count");
    public ILocator Totals(string name) => Row(name).GetByTestId("group-totals");
    public ILocator Period(string name) => Row(name).GetByTestId("group-period");

    public async Task GotoAsync()
    {
        await page.GotoAsync(Path);
        await Expect(Title).ToBeVisibleAsync(new() { Timeout = Timeouts.AppLoad });
    }
}
