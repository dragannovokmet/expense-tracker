using ExpenseTracker.UiTests.Components;
using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Pages;

/// <summary>Page object for the details of one category: the form, and archive, restore and delete.</summary>
public sealed class CategoryDetailsPage(IPage page)
{
    public static string PathOf(Guid id) => $"/categories/{id}";

    public ILocator Title => page.GetByTestId("category-title");
    public ILocator Archived => page.GetByTestId("category-archived");
    public ILocator ArchiveButton => page.GetByTestId("archive-category");
    public ILocator RestoreButton => page.GetByTestId("restore-category");
    public ILocator DeleteButton => page.GetByTestId("delete-category");
    public ILocator ActionError => page.GetByTestId("action-error");

    public CategoryFormPage Form { get; } = new(page);
    public ConfirmDialog Dialog { get; } = new(page);

    public async Task GotoAsync(Guid id)
    {
        await page.GotoAsync(PathOf(id));
        await Expect(Title).ToBeVisibleAsync(new() { Timeout = Timeouts.AppLoad });
    }
}
