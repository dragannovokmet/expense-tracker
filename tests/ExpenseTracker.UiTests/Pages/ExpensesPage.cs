using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Pages;

/// <summary>Page object for the expense list (a placeholder until the list is built; the tests do not change later).</summary>
public sealed class ExpensesPage(IPage page)
{
    public const string Path = "/expenses";

    public ILocator Title => page.GetByTestId("expenses-title");
    public ILocator EmptyMessage => page.GetByTestId("expenses-empty");

    public async Task GotoAsync()
    {
        await page.GotoAsync(Path);
        await Expect(Title).ToBeVisibleAsync(new() { Timeout = Timeouts.AppLoad });
    }
}
