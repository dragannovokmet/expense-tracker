using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Pages;

/// <summary>Page object for the form of a group, on <c>/groups/new</c> and <c>/groups/{id}/edit</c>.</summary>
public sealed class GroupFormPage(IPage page)
{
    public const string NewPath = "/groups/new";

    public ILocator Form => page.GetByTestId("group-form");
    public ILocator Name => page.GetByLabel("Name");
    public ILocator Note => page.GetByLabel("Note");
    public ILocator From => page.GetByLabel("From");
    public ILocator To => page.GetByLabel("To", new() { Exact = true });
    public ILocator SaveButton => page.GetByTestId("save");

    public ILocator NameError => page.GetByTestId("name-error");
    public ILocator NoteError => page.GetByTestId("note-error");
    public ILocator FromError => page.GetByTestId("from-error");
    public ILocator ToError => page.GetByTestId("to-error");
    public ILocator PeriodError => page.GetByTestId("period-error");

    public static string EditAddress(Guid id) => $"/groups/{id}/edit";

    public Task GotoNewAsync() => OpenAsync(NewPath);

    public Task GotoEditAsync(Guid id) => OpenAsync(EditAddress(id));

    public Task ShownAsync() => Expect(Form).ToBeVisibleAsync(new() { Timeout = Timeouts.AppLoad });

    private async Task OpenAsync(string address)
    {
        await page.GotoAsync(address);
        await ShownAsync();
    }
}
