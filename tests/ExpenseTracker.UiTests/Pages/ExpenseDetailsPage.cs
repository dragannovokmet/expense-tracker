using ExpenseTracker.UiTests.Components;
using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Pages;

/// <summary>Page object for one expense: its form (see <see cref="Form"/>), the Delete button and the messages.</summary>
public sealed class ExpenseDetailsPage(IPage page)
{
    public static string PathOf(Guid id) => $"/expenses/{id}";

    public ExpenseFormPage Form { get; } = new(page);
    public ConfirmDialog Dialog { get; } = new(page);

    public ILocator Title => page.GetByTestId("expense-title");
    public ILocator Planned => page.GetByTestId("expense-planned");
    public ILocator PlannedLink => page.GetByTestId("expense-planned-link");
    public ILocator Group => page.GetByTestId("expense-group");
    public ILocator GroupLink => page.GetByTestId("expense-group-link");
    public ILocator DeleteButton => page.GetByTestId("delete-expense");
    public ILocator BackLink => page.GetByTestId("back-to-expenses");
    public ILocator ActionError => page.GetByTestId("action-error");
    public ILocator NotFound => page.GetByTestId("expense-not-found");
    public ILocator LoadError => page.GetByTestId("expense-error");
    public ILocator RetryButton => page.GetByTestId("expense-retry");

    public async Task GotoAsync(Guid id)
    {
        await page.GotoAsync(PathOf(id));
        await Expect(Title).ToBeVisibleAsync(new() { Timeout = Timeouts.AppLoad });
        await Expect(Form.Form).ToBeVisibleAsync(new() { Timeout = Timeouts.AppLoad });
    }
}
