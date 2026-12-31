using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

namespace ExpenseTracker.UiTests.Planned;

/// <summary>The focus on the pages that change and pay a planned item (keyboard and screen reader, R12).</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class PlannedFormFocusTests : UiTestBase
{
    private PlannedApi Plan => new(Context.APIRequest);

    private Guid item;

    [SetUp]
    public async Task AddItem()
    {
        await CreateSignedInUserAsync();
        var food = (await new CategoriesApi(Context.APIRequest).FindAsync("Food")).Id;
        item = await Plan.AddAsync("2090-12", "gym", 50m, food);
    }

    [Test]
    public async Task The_focus_stays_on_Save_when_the_save_fails()
    {
        var form = new PlannedFormPage(Page);
        await form.GotoAsync(item);
        await FailedAnswer.OnAsync(Page, "PUT", "/api/planned-expenses/");

        await form.SaveButton.PressAsync("Enter");

        await Expect(form.FormError).ToBeVisibleAsync();
        await Expect(form.SaveButton).ToBeFocusedAsync();
    }

    [Test]
    public async Task The_focus_goes_to_the_title_after_Reload()
    {
        var form = new PlannedFormPage(Page);
        await form.GotoAsync(item);
        // Both change the version of the item.
        await Plan.SkipAsync(item);
        await Plan.UndoSkipAsync(item);
        await form.SaveButton.PressAsync("Enter");

        await form.ReloadButton.PressAsync("Enter");

        await Expect(form.FormError).ToHaveCountAsync(0);
        await Expect(Page.GetByTestId("planned-item-title")).ToBeFocusedAsync();
    }

    [Test]
    public async Task The_focus_goes_to_the_message_when_the_item_was_deleted_before_it_is_paid()
    {
        var pay = new PayPlannedPage(Page);
        await pay.GotoAsync(item);
        await Plan.DeleteAsync(item);

        await pay.Form.SaveButton.PressAsync("Enter");

        await Expect(pay.Unavailable).ToContainTextAsync("No expense was saved.");
        await Expect(pay.Unavailable.GetByRole(AriaRole.Heading)).ToBeFocusedAsync();
    }
}
