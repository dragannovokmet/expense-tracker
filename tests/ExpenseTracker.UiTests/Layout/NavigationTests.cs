using ExpenseTracker.UiTests.Components;
using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Layout;

/// <summary>The menu on a narrow screen: the mobile viewport of the test plan (390×844).</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class NavigationTests : UiTestBase
{
    public override BrowserNewContextOptions ContextOptions()
    {
        var options = base.ContextOptions();
        options.ViewportSize = new() { Width = 390, Height = 844 };
        return options;
    }

    // Error guessing: a link or a button pushed off the screen counts as "visible" for Playwright, so the check is
    // that all of it is inside the viewport.
    [Test]
    public async Task The_whole_menu_fits_a_phone_screen()
    {
        await CreateSignedInUserAsync();
        var bar = new NavBar(Page);

        await Page.GotoAsync("/planned");
        await Expect(bar.CurrentUser).ToBeVisibleAsync(new() { Timeout = Timeouts.AppLoad });

        foreach (var item in new[]
        {
            "nav-expenses", "nav-accounts", "nav-categories", "nav-reports", "nav-budget", "nav-planned", "nav-groups", "sign-out",
        })
        {
            await Expect(Page.GetByTestId(item)).ToBeInViewportAsync(new() { Ratio = 1 });
        }
    }
}
