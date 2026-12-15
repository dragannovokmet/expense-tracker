using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

namespace ExpenseTracker.UiTests.Categories;

/// <summary>The form for a new category (US-CAT-02, US-CAT-03/AC11). The name rules themselves are unit tests.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class CategoryFormTests : CategoriesUiTestBase
{
    // EP: a name that differs only by case and spaces, and a different name as the control.
    [Test]
    [Property("TestCase", "TC-CAT-006")]
    public async Task A_name_that_only_differs_by_case_and_spaces_is_rejected_and_a_different_name_is_saved()
    {
        var form = new CategoryFormPage(Page);
        await form.GotoAsync();

        await form.Name.FillAsync(" fuel ");
        await form.SaveButton.ClickAsync();

        await Expect(form.NameError).ToHaveTextAsync("You already have a category with this name.");
        Assert.That((await Categories.ListAsync("all")).Count(c => c.Name.Equals("fuel", StringComparison.OrdinalIgnoreCase)), Is.EqualTo(1));

        await form.Name.FillAsync("Fuel 2");
        await form.SaveButton.ClickAsync();

        await Expect(Page).ToHaveURLAsync($"{TestSettings.WebBaseUrl}/categories", new() { Timeout = Timeouts.AppLoad });
        Assert.That((await Categories.ListAsync()).Select(c => c.Name), Does.Contain("Fuel 2"));
    }

    // EP: local letters are saved and shown exactly as typed; only the comparison ignores diacritics.
    [TestCase("Čišćenje i održavanje")]
    [TestCase("Đački dom")]
    [Property("TestCase", "TC-CAT-009")]
    public async Task Local_characters_are_kept_exactly_in_the_list_and_in_the_stored_name(string name)
    {
        var form = new CategoryFormPage(Page);
        var list = new CategoriesPage(Page);
        await form.GotoAsync();

        await form.Name.FillAsync(name);
        await form.SaveButton.ClickAsync();

        await Expect(Page).ToHaveURLAsync($"{TestSettings.WebBaseUrl}/categories", new() { Timeout = Timeouts.AppLoad });
        await Expect(list.Row(name)).ToHaveCountAsync(1);
        Assert.That((await Categories.ListAsync()).Select(c => c.Name), Does.Contain(name));
    }

    // BVA: the form stops typing at 30 characters (the limit of the API is TC-CAT-008's API part).
    [Test]
    [Property("TestCase", "TC-CAT-008")]
    public async Task Name_is_required_and_the_form_stops_typing_at_30_characters()
    {
        var form = new CategoryFormPage(Page);
        await form.GotoAsync();

        await form.SaveButton.ClickAsync();
        await Expect(form.NameError).ToHaveTextAsync("Name is required.");
        await Expect(form.Name).ToHaveAttributeAsync("aria-invalid", "true");

        // Typed one key at a time (as a user does); Fill would set the whole value and ignore the limit.
        await form.Name.PressSequentiallyAsync(new string('a', 31));
        await Expect(form.Name).ToHaveValueAsync(new string('a', 30));
    }

    [Test]
    [Property("TestCase", "TC-CAT-013")]
    public async Task Double_click_on_Save_creates_one_category()
    {
        var form = new CategoryFormPage(Page);
        await form.GotoAsync();
        await form.Name.FillAsync("Kindergarten");

        await form.SaveButton.DblClickAsync();

        await Expect(Page).ToHaveURLAsync($"{TestSettings.WebBaseUrl}/categories", new() { Timeout = Timeouts.AppLoad });
        Assert.That((await Categories.ListAsync("all")).Count(c => c.Name == "Kindergarten"), Is.EqualTo(1));
    }

    [Test]
    [Property("TestCase", "TC-CAT-027")]
    public async Task An_archived_name_is_offered_for_restore_and_restore_brings_back_the_original_category()
    {
        var travel = await Categories.FindAsync("Travel");
        await Categories.ArchiveAsync(travel.Id);
        var form = new CategoryFormPage(Page);
        await form.GotoAsync();

        await form.Name.FillAsync("travel");
        await form.SaveButton.ClickAsync();

        await Expect(form.NameError).ToHaveTextAsync("You have an archived category with this name. Restore it instead?");

        await form.RestoreInsteadButton.ClickAsync();

        await Expect(Page).ToHaveURLAsync($"{TestSettings.WebBaseUrl}/categories", new() { Timeout = Timeouts.AppLoad });
        var all = await Categories.ListAsync("all");
        Assert.Multiple(() =>
        {
            Assert.That(all, Has.Count.EqualTo(9), "No new category was created.");
            Assert.That(all.Single(c => c.Id == travel.Id), Is.EqualTo(travel with { IsArchived = false }));
        });
    }
}
