using ExpenseTracker.UiTests.Components;
using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Pages;

/// <summary>One budget on the page: the overall one or one of a category.</summary>
public sealed class BudgetRow(ILocator row)
{
    public ILocator Row => row;
    public ILocator Amount => row.GetByTestId("budget-amount");
    public ILocator Spent => row.GetByTestId("budget-spent");
    public ILocator Remaining => row.GetByTestId("budget-remaining");
    public ILocator Used => row.GetByTestId("budget-used");
    public ILocator Warning => row.GetByTestId("budget-warning");
    public ILocator ArchivedMark => row.GetByTestId("budget-archived");
    public ILocator Remove => row.GetByTestId("budget-remove");
}

/// <summary>Page object for the budget page. It offers locators and actions; assertions are in the tests.</summary>
public sealed class BudgetPage(IPage page)
{
    public const string Path = "/budget";

    public ILocator Title => page.GetByTestId("budget-title");
    public ILocator Month => page.GetByTestId("budget-month");
    public ILocator Previous => page.GetByTestId("budget-previous");
    public ILocator Next => page.GetByTestId("budget-next");
    public ILocator Results => page.GetByTestId("budget-results");
    public ILocator NoBudgetMessage => page.GetByTestId("budget-none");
    public ILocator NotIncluded => page.GetByTestId("budget-not-included");
    public ILocator LoadError => page.GetByTestId("budget-error");
    public ILocator RetryButton => page.GetByTestId("budget-retry");

    /// <summary>A save or a removal that failed.</summary>
    public ILocator ActionError => page.GetByTestId("budget-action-error");
    public ILocator CategoryError => page.GetByTestId("budget-category-error");

    public ILocator Target => page.GetByLabel("Budget for", new() { Exact = true });
    public ILocator TargetOptions => Target.Locator("option");
    public ILocator Amount => page.GetByLabel("Amount", new() { Exact = true });
    public ILocator Save => page.GetByTestId("budget-save");
    public ILocator Applies => page.GetByTestId("budget-applies");
    public ILocator AmountError => page.GetByTestId("budget-amount-error");

    public ConfirmDialog Question { get; } = new(page);

    public ILocator OverallTable => page.GetByTestId("budget-overall");
    public ILocator CategoriesTable => page.GetByTestId("budget-categories");

    public BudgetRow Overall => new(page.GetByTestId("budget-overall").GetByTestId("budget-row"));

    public ILocator CategoryRows => page.GetByTestId("budget-categories").GetByTestId("budget-row");

    public ILocator CategoryNames => page.GetByTestId("budget-category");

    public BudgetRow Category(string name) =>
        new(CategoryRows.Filter(new() { Has = page.GetByText(name, new() { Exact = true }) }));

    /// <summary>Opens the page and waits until the first month is shown.</summary>
    public async Task GotoAsync()
    {
        await OpenAsync();
        await Expect(Results).ToHaveAttributeAsync("aria-busy", "false", new() { Timeout = Timeouts.AppLoad });
    }

    /// <summary>Opens the page and waits for its title only, for tests where the budget is not expected to appear.</summary>
    public async Task OpenAsync()
    {
        await page.GotoAsync(Path);
        await Expect(Title).ToBeVisibleAsync(new() { Timeout = Timeouts.AppLoad });
    }

    /// <summary>Waits until the month is on the screen and the page accepts clicks again.</summary>
    public async Task ShowsAsync(string month)
    {
        await Expect(Month).ToHaveTextAsync(month);
        await Expect(Results).ToHaveAttributeAsync("aria-busy", "false");
    }

    public async Task GoPreviousAsync(string expectedMonth)
    {
        await Previous.ClickAsync();
        await ShowsAsync(expectedMonth);
    }

    public async Task GoNextAsync(string expectedMonth)
    {
        await Next.ClickAsync();
        await ShowsAsync(expectedMonth);
    }

    /// <summary>Fills the form and clicks Save; <paramref name="target"/> is <c>Overall</c> or a category name.</summary>
    public async Task SubmitAsync(string target, string amount)
    {
        await Target.SelectOptionAsync(new SelectOptionValue { Label = target });
        await Amount.FillAsync(amount);
        await Save.ClickAsync();
    }

    /// <summary>After an accepted save: the form is emptied and the page has loaded the month again.</summary>
    public async Task WaitForSavedAsync()
    {
        await Expect(Amount).ToHaveValueAsync(string.Empty);
        await Expect(Save).ToBeEnabledAsync();
        await Expect(Results).ToHaveAttributeAsync("aria-busy", "false");
    }

    /// <summary>
    /// Pastes the text into the amount field. A typed or filled third decimal is stopped by the field, a pasted one
    /// arrives whole (as in the expense form).
    /// </summary>
    public async Task PasteAmountAsync(string text)
    {
        await page.Context.GrantPermissionsAsync(["clipboard-read", "clipboard-write"]);
        await page.EvaluateAsync("value => navigator.clipboard.writeText(value)", text);
        await Amount.ClearAsync();
        await Amount.FocusAsync();
        await page.Keyboard.PressAsync("ControlOrMeta+V");
        await Expect(Amount).ToHaveValueAsync(text);
    }
}
