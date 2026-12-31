using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

namespace ExpenseTracker.UiTests.Layout;

/// <summary>
/// An address of something that does not exist: the message is the title of the page and has the focus, so a screen
/// reader reads it and the keyboard starts there (R12).
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class NotFoundFocusTests : UiTestBase
{
    [TestCase("/expenses/{0}", "Expense not found.")]
    [TestCase("/accounts/{0}", "Account not found.")]
    [TestCase("/categories/{0}", "Category not found.")]
    [TestCase("/groups/{0}", "Group not found.")]
    [TestCase("/groups/{0}/edit", "Group not found.")]
    [TestCase("/groups/{0}/add", "Group not found.")]
    [TestCase("/planned/{0}", "This planned item no longer exists.")]
    [TestCase("/planned/{0}/pay", "This planned item no longer exists.")]
    public async Task The_message_is_the_title_and_has_the_focus(string address, string message)
    {
        await CreateSignedInUserAsync();

        await Page.GotoAsync(string.Format(address, Guid.NewGuid()));

        var title = Page.GetByRole(AriaRole.Heading, new() { Level = 1 });
        await Expect(title).ToHaveTextAsync(message, new() { Timeout = Timeouts.AppLoad });
        await Expect(title).ToBeFocusedAsync();
    }
}
