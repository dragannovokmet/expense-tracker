using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Pages;

/// <summary>
/// Page object for the category form. The same form is on the new category page and, for changes, on the
/// category details page, so its locators are in one place.
/// </summary>
public sealed class CategoryFormPage(IPage page)
{
    public const string NewPath = "/categories/new";

    public ILocator Heading => page.GetByTestId("new-category-title");
    public ILocator Form => page.GetByTestId("category-form");
    public ILocator Name => page.GetByLabel("Name", new() { Exact = true });
    public ILocator SaveButton => page.GetByTestId("save");
    public ILocator NameError => page.GetByTestId("name-error");
    public ILocator ColorError => page.GetByTestId("color-error");
    public ILocator FormError => page.GetByTestId("form-error");
    public ILocator RestoreInsteadButton => page.GetByTestId("restore-instead");

    /// <summary>The radio button of a palette color, found by the color name the user reads.</summary>
    public ILocator Color(string colorName) => page.GetByRole(AriaRole.Radio, new() { Name = colorName });

    public async Task GotoAsync()
    {
        await page.GotoAsync(NewPath);
        await Expect(Heading).ToBeVisibleAsync(new() { Timeout = Timeouts.AppLoad });
    }
}
