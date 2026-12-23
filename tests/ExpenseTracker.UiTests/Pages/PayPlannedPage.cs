using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Pages;

/// <summary>Page object for paying a planned item: the expense form (see <see cref="Form"/>) and the messages.</summary>
public sealed class PayPlannedPage(IPage page)
{
    public static string PathOf(Guid id) => $"/planned/{id}/pay";

    public ExpenseFormPage Form { get; } = new(page);

    public ILocator Title => page.GetByTestId("pay-title");
    public ILocator Month => page.GetByTestId("pay-month");
    public ILocator Unavailable => page.GetByTestId("pay-unavailable");
    public ILocator BackLink => page.GetByTestId("back-to-plan");

    public async Task GotoAsync(Guid id)
    {
        await page.GotoAsync(PathOf(id));
        await ShownAsync();
    }

    /// <summary>Waits until the form is filled in and can be used.</summary>
    public async Task ShownAsync()
    {
        await Expect(Title).ToBeVisibleAsync(new() { Timeout = Timeouts.AppLoad });
        await Expect(Form.Form).ToBeVisibleAsync(new() { Timeout = Timeouts.AppLoad });
    }
}
