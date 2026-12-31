using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

namespace ExpenseTracker.UiTests.Budgets;

/// <summary>The focus on the budget page after Save and Remove (keyboard and screen reader, R12).</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class BudgetFocusTests : BudgetUiTestBase
{
    [SetUp]
    public Task SetClock() => SetLocalNowAsync(2026, 10, 17);

    [Test]
    public async Task The_focus_stays_on_Save_after_a_save_and_after_a_failure()
    {
        await Budget.GotoAsync();
        await Budget.Amount.FillAsync("100");
        await Budget.Save.PressAsync("Enter");
        await Expect(Budget.Overall.Amount).ToHaveTextAsync("KM 100.00");
        await Expect(Budget.Save).ToBeFocusedAsync();

        await FailedAnswer.OnAsync(Page, "PUT", "/api/budgets");
        await Budget.Amount.FillAsync("200");
        await Budget.Save.PressAsync("Enter");
        await Expect(Budget.ActionError).ToBeVisibleAsync();
        await Expect(Budget.Save).ToBeFocusedAsync();
    }

    // The change of a past month is asked about first, so Save is used from the dialog.
    [Test]
    public async Task The_focus_stays_on_Save_when_the_change_was_confirmed()
    {
        await Budgets.SetAsync("2026-09", 1000m);
        await Page.GotoAsync("/budget?month=2026-09");
        await Expect(Budget.Results).ToHaveAttributeAsync("aria-busy", "false", new() { Timeout = Timeouts.AppLoad });
        await Budget.Amount.FillAsync("1500");

        await Budget.Save.PressAsync("Enter");
        await Expect(Budget.Question.Dialog).ToBeFocusedAsync();
        await Budget.Question.ConfirmButton.PressAsync("Enter");

        await Expect(Budget.Overall.Amount).ToHaveTextAsync("KM 1,500.00");
        await Expect(Budget.Save).ToBeFocusedAsync();
    }

    [Test]
    public async Task The_focus_goes_to_the_name_of_the_row_whose_budget_was_removed()
    {
        await Budgets.SetAsync("2026-10", 1000m);
        await Budget.GotoAsync();

        await Budget.Overall.Remove.PressAsync("Enter");

        await Expect(Budget.Overall.Amount).ToHaveTextAsync("No budget");
        await Expect(Budget.Overall.Row.GetByRole(AriaRole.Rowheader)).ToBeFocusedAsync();
    }

    // A category without a budget and without spending has no row.
    [Test]
    public async Task The_focus_goes_to_the_title_when_the_row_is_gone_with_its_budget()
    {
        var food = (await new CategoriesApi(Context.APIRequest).FindAsync("Food")).Id;
        await Budgets.SetAsync("2026-10", 300m, food);
        await new CategoriesApi(Context.APIRequest).ArchiveAsync(food);
        await Budget.GotoAsync();

        await Budget.Category("Food").Remove.PressAsync("Enter");

        await Expect(Budget.CategoryRows).ToHaveCountAsync(0);
        await Expect(Budget.Title).ToBeFocusedAsync();
    }

    [Test]
    public async Task The_focus_stays_on_Remove_when_it_fails()
    {
        await Budgets.SetAsync("2026-10", 1000m);
        await Budget.GotoAsync();
        await FailedAnswer.OnAsync(Page, "DELETE", "/api/budgets");

        await Budget.Overall.Remove.PressAsync("Enter");

        await Expect(Budget.ActionError).ToBeVisibleAsync();
        await Expect(Budget.Overall.Remove).ToBeFocusedAsync();
    }
}
