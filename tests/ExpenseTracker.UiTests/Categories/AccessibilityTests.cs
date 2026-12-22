using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

namespace ExpenseTracker.UiTests.Categories;

/// <summary>Automatic accessibility check of the category pages (TC-CAT-033, risk R12).</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class AccessibilityTests : CategoriesUiTestBase
{
    // EG: one test goes through every state of the pages, because axe only checks what is on the screen at that moment.
    [Test]
    [Property("TestCase", "TC-CAT-033")]
    public async Task Category_pages_have_no_WCAG_2_1_AA_violations()
    {
        var travel = await Categories.FindAsync("Travel");
        await Categories.ArchiveAsync(travel.Id);
        var food = await Categories.FindAsync("Food");
        await new ExpensesApi(Context.APIRequest).AddAsync(10m, food.Id);
        var list = new CategoriesPage(Page);
        var form = new CategoryFormPage(Page);
        var details = new CategoryDetailsPage(Page);

        await list.GotoAsync();
        await Expect(list.Row("Food")).ToHaveCountAsync(1);
        await Page.AssertNoAccessibilityViolationsAsync("category list, active");

        await list.StatusFilter.SelectOptionAsync("Archived");
        await Expect(list.Rows).ToHaveCountAsync(1);
        await Page.AssertNoAccessibilityViolationsAsync("category list, archived");

        await list.StatusFilter.SelectOptionAsync("All");
        await Expect(list.Rows).ToHaveCountAsync(9);
        await Page.AssertNoAccessibilityViolationsAsync("category list, all");

        await form.GotoAsync();
        await Page.AssertNoAccessibilityViolationsAsync("new category form with the color choice");

        await form.SaveButton.ClickAsync();
        await Expect(form.NameError).ToBeVisibleAsync();
        await Page.AssertNoAccessibilityViolationsAsync("new category form with an error");

        await form.Name.FillAsync("travel");
        await form.SaveButton.ClickAsync();
        await Expect(form.RestoreInsteadButton).ToBeVisibleAsync();
        await Page.AssertNoAccessibilityViolationsAsync("archived-name message with Restore");

        await details.GotoAsync(food.Id);
        await details.DeleteButton.ClickAsync();
        await Expect(details.Dialog.Message).ToBeVisibleAsync();
        await Page.AssertNoAccessibilityViolationsAsync("delete category question");

        // A category with expenses cannot be deleted (US-CAT-03/AC7). The expense is a real one, so the answer is the real one.
        await details.Dialog.ConfirmButton.ClickAsync();
        await Expect(details.ActionError).ToContainTextAsync("This category has expenses. Archive it instead.");
        await Page.AssertNoAccessibilityViolationsAsync("category that cannot be deleted");
    }
}
