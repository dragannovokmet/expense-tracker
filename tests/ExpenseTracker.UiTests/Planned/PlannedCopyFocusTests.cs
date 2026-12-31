using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

namespace ExpenseTracker.UiTests.Planned;

/// <summary>The focus while the items of a month are copied to the next one (keyboard and screen reader, R12).</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class PlannedCopyFocusTests : UiTestBase
{
    private const string CopyAddress = "/api/planned-expenses/copy";

    private PlannedApi Api => new(Context.APIRequest);

    private PlannedPage Plan => new(Page);

    private Guid food;

    [SetUp]
    public async Task AddItem()
    {
        await CreateSignedInUserAsync();
        food = (await new CategoriesApi(Context.APIRequest).FindAsync("Food")).Id;
        await Api.AddAsync("2090-11", "gym", 50m, food);
    }

    [Test]
    public async Task The_focus_stays_on_Copy_when_the_copy_fails()
    {
        await FailedAnswer.OnAsync(Page, "POST", CopyAddress);

        await CopyAsync();

        await Expect(Plan.Copy.Error).ToBeVisibleAsync();
        await Expect(Plan.Copy.Confirm).ToBeFocusedAsync();
    }

    // The buttons are replaced. The focus goes to the one that deletes nothing.
    [Test]
    public async Task The_focus_goes_to_Edit_existing_when_the_next_month_has_a_plan()
    {
        await Api.AddAsync("2090-12", "rent", 600m, food);

        await CopyAsync();

        await Expect(Plan.Copy.HasPlanMessage).ToBeVisibleAsync();
        await Expect(Plan.Copy.EditExisting).ToBeFocusedAsync();
    }

    [Test]
    public async Task The_focus_returns_to_Delete_all_and_copy_when_the_question_is_cancelled()
    {
        await Api.AddAsync("2090-12", "rent", 600m, food);
        await CopyAsync();

        await AskToReplaceAsync();
        await Page.Keyboard.PressAsync("Escape");

        await Expect(Plan.Dialog.Dialog).ToHaveCountAsync(0);
        await Expect(Plan.Copy.Replace).ToBeFocusedAsync();
    }

    [Test]
    public async Task The_focus_goes_to_Copy_when_delete_all_and_copy_fails()
    {
        await Api.AddAsync("2090-12", "rent", 600m, food);
        await CopyAsync();
        await FailedAnswer.OnAsync(Page, "POST", CopyAddress);

        await AskToReplaceAsync();
        await Plan.Dialog.ConfirmButton.PressAsync("Enter");

        await Expect(Plan.Copy.Error).ToBeVisibleAsync();
        await Expect(Plan.Copy.Confirm).ToBeFocusedAsync();
    }

    private async Task CopyAsync()
    {
        await Plan.GotoAsync("2090-11");
        await Plan.Copy.Open.PressAsync("Enter");
        await Plan.Copy.Item("gym").CheckAsync();
        await Plan.Copy.Confirm.PressAsync("Enter");
    }

    private async Task AskToReplaceAsync()
    {
        // The button is shown already while the plan is read again, but disabled, and PressAsync does not wait for that.
        await Expect(Plan.Copy.Replace).ToBeEnabledAsync();
        await Plan.Copy.Replace.PressAsync("Enter");
        await Expect(Plan.Dialog.Dialog).ToBeFocusedAsync();
    }
}
