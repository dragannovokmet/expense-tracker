using Microsoft.Playwright;

namespace ExpenseTracker.UiTests.Components;

/// <summary>The question the app asks before something that cannot be taken back, or that may be a mistake.</summary>
public sealed class ConfirmDialog(IPage page)
{
    public ILocator Dialog => page.GetByTestId("confirm-dialog");
    public ILocator Message => page.GetByTestId("confirm-message");
    public ILocator ConfirmButton => page.GetByTestId("confirm-ok");
    public ILocator CancelButton => page.GetByTestId("confirm-cancel");
}
