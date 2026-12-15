using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Pages;

/// <summary>Page object for the category list.</summary>
public sealed class CategoriesPage(IPage page)
{
    public const string Path = "/categories";

    public ILocator Title => page.GetByTestId("categories-title");
    public ILocator AddCategoryButton => page.GetByTestId("add-category");
    public ILocator StatusFilter => page.GetByLabel("Show");
    public ILocator Rows => page.GetByTestId("category-row");
    public ILocator Names => page.GetByTestId("category-name");
    public ILocator EmptyMessage => page.GetByTestId("categories-empty");

    /// <summary>The row of the category with this name.</summary>
    public ILocator Row(string name) =>
        Rows.Filter(new() { Has = page.GetByTestId("category-name").GetByText(name, new() { Exact = true }) });

    /// <summary>The color of the swatch in a row, as the hex code the page puts on it.</summary>
    public ILocator Swatch(string name) => Row(name).Locator("[data-color]");

    public ILocator ArchivedBadge(string name) => Row(name).GetByTestId("category-archived");

    public async Task GotoAsync()
    {
        await page.GotoAsync(Path);
        await Expect(Title).ToBeVisibleAsync(new() { Timeout = Timeouts.AppLoad });
    }

    /// <summary>The names in the list, top to bottom, after the list has been loaded.</summary>
    public async Task<IReadOnlyList<string>> ReadNamesAsync()
    {
        await Expect(page.GetByTestId("categories-loading")).ToHaveCountAsync(0, new() { Timeout = Timeouts.AppLoad });
        return await Names.AllInnerTextsAsync();
    }
}
