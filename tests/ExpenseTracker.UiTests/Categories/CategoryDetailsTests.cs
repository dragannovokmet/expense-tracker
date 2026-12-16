using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

namespace ExpenseTracker.UiTests.Categories;

/// <summary>Change, archive and delete a category (US-CAT-03).</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class CategoryDetailsTests : CategoriesUiTestBase
{
    [Test]
    [Property("TestCase", "TC-CAT-016")]
    public async Task Renaming_to_the_name_of_an_archived_category_is_rejected_without_an_offer_to_restore()
    {
        await Categories.ArchiveAsync((await Categories.FindAsync("Travel")).Id);
        var food = await Categories.FindAsync("Food");
        var details = new CategoryDetailsPage(Page);
        await details.GotoAsync(food.Id);

        await details.Form.Name.FillAsync("travel");
        await details.Form.SaveButton.ClickAsync();

        await Expect(details.Form.NameError).ToHaveTextAsync("You have an archived category with this name.");
        await Expect(details.Form.RestoreInsteadButton).ToHaveCountAsync(0);
        Assert.That((await Categories.ListAsync()).Single(c => c.Id == food.Id), Is.EqualTo(food));
    }

    [Test]
    [Property("TestCase", "TC-CAT-017")]
    public async Task Changing_the_color_shows_the_new_color_in_the_list()
    {
        var food = await Categories.FindAsync("Food");
        var details = new CategoryDetailsPage(Page);
        var list = new CategoriesPage(Page);
        await details.GotoAsync(food.Id);

        // Control: the form shows the color the category has.
        await Expect(details.Form.Color("Green")).ToBeCheckedAsync();

        await details.Form.Color("Indigo").CheckAsync();
        // Wait for the answer of the API, so leaving the page cannot cancel the request.
        var saved = Page.WaitForResponseAsync(r => r.Request.Method == "PUT" && r.Url.EndsWith($"/api/categories/{food.Id}"));
        await details.Form.SaveButton.ClickAsync();
        Assert.That((await saved).Status, Is.EqualTo(200));
        Assert.That((await Categories.ListAsync()).Single(c => c.Id == food.Id).Color, Is.EqualTo(CategoriesApi.Indigo));

        await list.GotoAsync();
        await Expect(list.Swatch("Food")).ToHaveAttributeAsync("data-color", CategoriesApi.Indigo);
        // The color #FFFFFF cannot be chosen in the form; the API part of the test case sends it.
    }

    // BVA: with 2 active categories the first can be archived, the second cannot.
    [Test]
    [Property("TestCase", "TC-CAT-023")]
    public async Task The_last_active_category_cannot_be_archived()
    {
        await Categories.ArchiveAllExceptAsync("Food", "Fuel");
        var food = await Categories.FindAsync("Food");
        var fuel = await Categories.FindAsync("Fuel");
        var details = new CategoryDetailsPage(Page);

        await details.GotoAsync(food.Id);
        await details.ArchiveButton.ClickAsync();
        await Expect(details.Archived).ToBeVisibleAsync();

        await details.GotoAsync(fuel.Id);
        await details.ArchiveButton.ClickAsync();

        await Expect(details.ActionError).ToHaveTextAsync("At least one category must stay active.");
        await Expect(details.Archived).ToHaveCountAsync(0);
        Assert.That((await Categories.ListAsync()).Select(c => c.Name), Is.EqualTo(new[] { "Fuel" }));
    }

    // DT: the active category (refused), then the archived one (allowed, it is not active).
    [Test]
    [Property("TestCase", "TC-CAT-024")]
    public async Task The_last_active_category_cannot_be_deleted_but_an_archived_one_can()
    {
        await Categories.ArchiveAllExceptAsync("Food", "Travel");
        var travel = await Categories.FindAsync("Travel");
        await Categories.ArchiveAsync(travel.Id);
        var food = await Categories.FindAsync("Food");
        var details = new CategoryDetailsPage(Page);

        await details.GotoAsync(food.Id);
        await details.DeleteButton.ClickAsync();
        await details.Dialog.ConfirmButton.ClickAsync();

        await Expect(details.ActionError).ToHaveTextAsync("At least one category must stay active.");
        Assert.That((await Categories.ListAsync()).Select(c => c.Name), Is.EqualTo(new[] { "Food" }));

        await details.GotoAsync(travel.Id);
        await details.DeleteButton.ClickAsync();
        await details.Dialog.ConfirmButton.ClickAsync();

        await Expect(Page).ToHaveURLAsync($"{TestSettings.WebBaseUrl}/categories", new() { Timeout = Timeouts.AppLoad });
        Assert.That((await Categories.ListAsync("all")).Select(c => c.Name), Does.Contain("Food").And.No.Member("Travel"));
    }

    [Test]
    [Property("TestCase", "TC-CAT-029")]
    public async Task Delete_asks_for_confirmation_and_cancel_keeps_the_category()
    {
        var kindergarten = await Categories.AddAsync("Kindergarten");
        var details = new CategoryDetailsPage(Page);
        await details.GotoAsync(kindergarten);

        await details.DeleteButton.ClickAsync();
        await Expect(details.Dialog.Message).ToContainTextAsync("Kindergarten");
        await details.Dialog.CancelButton.ClickAsync();

        await Expect(details.Dialog.Dialog).ToHaveCountAsync(0);
        Assert.That((await Categories.ListAsync()).Select(c => c.Name), Does.Contain("Kindergarten"));

        await details.DeleteButton.ClickAsync();
        await details.Dialog.ConfirmButton.ClickAsync();

        await Expect(Page).ToHaveURLAsync($"{TestSettings.WebBaseUrl}/categories", new() { Timeout = Timeouts.AppLoad });
        Assert.That((await Categories.ListAsync("all")).Select(c => c.Name), Does.Not.Contain("Kindergarten"));
    }

    // The confirm dialog is shared by accounts, cards, categories and (from ET11) expenses, so its keyboard
    // behaviour is checked once here. It closes a known limitation from ET7 and has no TC of its own.
    [Test]
    public async Task The_confirm_dialog_keeps_focus_inside_closes_with_Escape_and_returns_focus_to_its_opener()
    {
        var kindergarten = await Categories.AddAsync("Kindergarten");
        var details = new CategoryDetailsPage(Page);
        await details.GotoAsync(kindergarten);

        await details.DeleteButton.FocusAsync();
        await Page.Keyboard.PressAsync("Enter");

        // Focus moved into the dialog, and Tab goes round between its two buttons without leaving it.
        await Expect(details.Dialog.Dialog).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("Tab");
        await Expect(details.Dialog.CancelButton).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("Tab");
        await Expect(details.Dialog.ConfirmButton).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("Tab");
        await Expect(details.Dialog.CancelButton).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("Shift+Tab");
        await Expect(details.Dialog.ConfirmButton).ToBeFocusedAsync();

        // Escape is the same as Cancel: the category stays, and the focus is back on the Delete button.
        await Page.Keyboard.PressAsync("Escape");
        await Expect(details.Dialog.Dialog).ToHaveCountAsync(0);
        await Expect(details.DeleteButton).ToBeFocusedAsync();
        Assert.That((await Categories.ListAsync()).Select(c => c.Name), Does.Contain("Kindergarten"));
    }
}
