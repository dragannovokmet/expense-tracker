using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

namespace ExpenseTracker.UiTests.Categories;

/// <summary>
/// The focus on the page of a category after an action (keyboard and screen reader, R12). A button that was used is
/// disabled while the request runs, or is replaced by another one, and the browser then drops the focus.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class CategoryFocusTests : UiTestBase
{
    private CategoryDetailsPage Details => new(Page);

    [SetUp]
    public async Task OpenFood()
    {
        await CreateSignedInUserAsync();
        var food = await new CategoriesApi(Context.APIRequest).FindAsync("Food");
        await Details.GotoAsync(food.Id);
    }

    [Test]
    public async Task The_focus_goes_from_Archive_to_Restore_and_back()
    {
        await Details.ArchiveButton.PressAsync("Enter");
        await Expect(Details.RestoreButton).ToBeFocusedAsync();

        await Details.RestoreButton.PressAsync("Enter");
        await Expect(Details.ArchiveButton).ToBeFocusedAsync();
    }

    [TestCase("the button")]
    [TestCase("the field")]
    public async Task The_focus_goes_to_the_title_with_the_saved_name(string from)
    {
        await Details.Form.Name.FillAsync("Groceries");

        await (from == "the button" ? Details.Form.SaveButton : Details.Form.Name).PressAsync("Enter");

        await Expect(Details.Title).ToHaveTextAsync("Groceries");
        await Expect(Details.Title).ToBeFocusedAsync();
    }

    [Test]
    public async Task The_focus_stays_on_Save_when_the_save_fails()
    {
        await FailedAnswer.OnAsync(Page, "PUT", "/api/categories/");

        await Details.Form.SaveButton.PressAsync("Enter");

        await Expect(Details.Form.FormError).ToBeVisibleAsync();
        await Expect(Details.Form.SaveButton).ToBeFocusedAsync();
    }

    // Enter in a field does not lose the focus, so nothing may move it to the button.
    [Test]
    public async Task The_focus_stays_in_the_field_when_a_save_from_it_fails()
    {
        await FailedAnswer.OnAsync(Page, "PUT", "/api/categories/");

        await Details.Form.Name.PressAsync("Enter");

        await Expect(Details.Form.FormError).ToBeVisibleAsync();
        await Expect(Details.Form.SaveButton).ToBeEnabledAsync();
        await Expect(Details.Form.Name).ToBeFocusedAsync();
    }

    [Test]
    public async Task The_focus_stays_on_Archive_when_it_fails()
    {
        await FailedAnswer.OnAsync(Page, "POST", "/archive");

        await Details.ArchiveButton.PressAsync("Enter");

        await Expect(Details.ActionError).ToBeVisibleAsync();
        await Expect(Details.ArchiveButton).ToBeFocusedAsync();
    }

    [Test]
    public async Task The_focus_returns_to_Delete_when_it_fails()
    {
        await FailedAnswer.OnAsync(Page, "DELETE", "/api/categories/");

        await Details.DeleteButton.PressAsync("Enter");
        await Expect(Details.Dialog.Dialog).ToBeFocusedAsync();
        await Details.Dialog.ConfirmButton.PressAsync("Enter");

        await Expect(Details.ActionError).ToBeVisibleAsync();
        await Expect(Details.DeleteButton).ToBeFocusedAsync();
    }
}
