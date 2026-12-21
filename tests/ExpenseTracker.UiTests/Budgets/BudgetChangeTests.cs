using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Budgets;

/// <summary>US-BUD-01 on the page: from which month a budget applies, and the question about past months.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class BudgetChangeTests : BudgetUiTestBase
{
    // TC-BUD-001 (UI part), boundary values: the month of the change has the budget, the month before it has none.
    [Test]
    [Property("TestCase", "TC-BUD-001")]
    public async Task A_budget_set_in_the_form_is_not_valid_in_the_month_before()
    {
        await SetLocalNowAsync(2026, 10, 17);
        await Budget.GotoAsync();

        await Budget.SubmitAsync("Overall", "1700");
        await Budget.WaitForSavedAsync();

        await Expect(Budget.Overall.Amount).ToHaveTextAsync("KM 1,700.00");
        await Budget.GoPreviousAsync("September 2026");
        await Expect(Budget.NoBudgetMessage).ToHaveTextAsync("No budget for this month.");
        await Expect(Budget.Overall.Amount).ToHaveTextAsync("No budget");
    }

    // TC-BUD-004 (UI part), boundary values: the form says until when the amount is valid, before a later change only.
    [Test]
    [Property("TestCase", "TC-BUD-004")]
    public async Task The_form_says_until_when_the_budget_is_valid()
    {
        await Budgets.SetAsync("2026-08", 1700m);
        await Budgets.SetAsync("2026-11", 2000m);
        await Budgets.SetAsync("2026-10", 1850m);
        await SetLocalNowAsync(2026, 12, 17);
        await Budget.GotoAsync();

        await Budget.GoPreviousAsync("November 2026");
        await Expect(Budget.Applies).ToHaveTextAsync("The amount applies from November 2026 on.");

        await Budget.GoPreviousAsync("October 2026");
        await Expect(Budget.Applies).ToHaveTextAsync("The amount applies from October 2026 on. Valid until October 2026.");
    }

    // TC-BUD-005 (UI part), decision table: no question for a later month; a question for past months, which can be
    // cancelled or confirmed, both for setting and for removing.
    [Test]
    [Property("TestCase", "TC-BUD-005")]
    public async Task A_change_or_removal_in_past_months_asks_first()
    {
        await Budgets.SetAsync("2026-12", 1850m);
        await SetLocalNowAsync(2026, 12, 17);
        await Budget.GotoAsync();

        await Budget.GoNextAsync("January 2027");
        await Budget.SubmitAsync("Overall", "1900");
        await Budget.WaitForSavedAsync();
        await Expect(Budget.Question.Dialog).ToHaveCountAsync(0);

        await Budget.GoPreviousAsync("December 2026");
        await Budget.GoPreviousAsync("November 2026");
        await Budget.GoPreviousAsync("October 2026");
        await Budget.GoPreviousAsync("September 2026");
        await Budget.SubmitAsync("Overall", "1500");
        await Expect(Budget.Question.Message)
            .ToHaveTextAsync("This changes past months: September 2026 to November 2026. Save it?");
        await Budget.Question.CancelButton.ClickAsync();
        await Expect(Budget.Question.Dialog).ToHaveCountAsync(0);
        await Expect(Budget.NoBudgetMessage).ToBeVisibleAsync();
        Assert.That(await Budgets.AmountOfAsync("2026-09"), Is.Null, "Cancel must save nothing.");

        await Budget.Save.ClickAsync();
        await Budget.Question.ConfirmButton.ClickAsync();
        await Budget.WaitForSavedAsync();
        await Expect(Budget.Overall.Amount).ToHaveTextAsync("KM 1,500.00");
        await AssertAmountsAsync(("2026-08", null), ("2026-09", 1500m), ("2026-11", 1500m), ("2026-12", 1850m));

        await Budget.GoNextAsync("October 2026");
        await Budget.Overall.Remove.ClickAsync();
        await Expect(Budget.Question.Message)
            .ToHaveTextAsync("This changes past months: October 2026 to November 2026. Save it?");
        await Budget.Question.ConfirmButton.ClickAsync();
        await Expect(Budget.NoBudgetMessage).ToBeVisibleAsync();
        await AssertAmountsAsync(("2026-09", 1500m), ("2026-10", null), ("2026-11", null), ("2026-12", 1850m));
    }

    // TC-BUD-006 (UI part), state transition: removing ends the budget from the month shown; the month before keeps it.
    [Test]
    [Property("TestCase", "TC-BUD-006")]
    public async Task A_removed_budget_stays_in_the_earlier_month()
    {
        await Budgets.SetAsync("2026-09", 1700m);
        await SetLocalNowAsync(2026, 11, 17);
        await Budget.GotoAsync();

        await Budget.Overall.Remove.ClickAsync();

        await Expect(Budget.NoBudgetMessage).ToHaveTextAsync("No budget for this month.");
        await Budget.GoPreviousAsync("October 2026");
        await Expect(Budget.Overall.Amount).ToHaveTextAsync("KM 1,700.00");
    }

    // TC-BUD-029 (UI part), decision table: saving the amount that is already valid changes no month, so no question.
    [Test]
    [Property("TestCase", "TC-BUD-029")]
    public async Task The_amount_already_valid_is_saved_without_a_question()
    {
        await Budgets.SetAsync("2026-10", 1700m);
        await SetLocalNowAsync(2026, 12, 17);
        await Budget.GotoAsync();

        await Budget.GoPreviousAsync("November 2026");
        await Budget.SubmitAsync("Overall", "1700");
        await Budget.WaitForSavedAsync();
        await Expect(Budget.Question.Dialog).ToHaveCountAsync(0);

        await Budget.GoPreviousAsync("October 2026");
        await Budget.SubmitAsync("Overall", "1800");
        await Expect(Budget.Question.Message).ToHaveTextAsync("This changes past months: October 2026. Save it?");
        await Budget.Question.ConfirmButton.ClickAsync();
        await Budget.WaitForSavedAsync();
        await AssertAmountsAsync(("2026-10", 1800m), ("2026-11", 1700m));

        // Control: a month without a budget is asked about.
        await Budget.GoPreviousAsync("September 2026");
        await Budget.SubmitAsync("Overall", "1700");
        await Expect(Budget.Question.Dialog).ToBeVisibleAsync();
    }

    // TC-BUD-030 (UI part), state transition: removing one month does not remove the change of a later month.
    [Test]
    [Property("TestCase", "TC-BUD-030")]
    public async Task Removing_a_budget_keeps_a_later_change()
    {
        await Budgets.SetAsync("2026-09", 1700m);
        await Budgets.SetAsync("2026-12", 2000m);
        await SetLocalNowAsync(2026, 12, 17);
        await Budget.GotoAsync();
        await Budget.GoPreviousAsync("November 2026");
        await Budget.GoPreviousAsync("October 2026");

        await Budget.Overall.Remove.ClickAsync();
        await Expect(Budget.Question.Message)
            .ToHaveTextAsync("This changes past months: October 2026 to November 2026. Save it?");
        await Budget.Question.ConfirmButton.ClickAsync();

        await Expect(Budget.NoBudgetMessage).ToBeVisibleAsync();
        await AssertAmountsAsync(
            ("2026-09", 1700m), ("2026-10", null), ("2026-11", null), ("2026-12", 2000m), ("2027-01", 2000m));
    }

    // TC-BUD-037, state transition: the budget is set from the month shown and the page stays there.
    [Test]
    [Property("TestCase", "TC-BUD-037")]
    public async Task A_budget_is_set_from_the_month_shown()
    {
        await SetLocalNowAsync(2026, 12, 17);
        await Budget.GotoAsync();
        await Budget.GoNextAsync("January 2027");

        await Budget.SubmitAsync("Overall", "1900");
        await Budget.WaitForSavedAsync();
        await Budget.SubmitAsync("Food", "300");
        await Budget.WaitForSavedAsync();

        await Expect(Budget.Question.Dialog).ToHaveCountAsync(0);
        await Expect(Budget.Month).ToHaveTextAsync("January 2027");
        await Expect(Budget.Overall.Amount).ToHaveTextAsync("KM 1,900.00");
        await Expect(Budget.Category("Food").Amount).ToHaveTextAsync("KM 300.00");

        await Budget.GoPreviousAsync("December 2026");
        await Expect(Budget.NoBudgetMessage).ToHaveTextAsync("No budget for this month.");
        await Expect(Budget.CategoryRows).ToHaveCountAsync(0);
    }

    private async Task AssertAmountsAsync(params (string Month, decimal? Amount)[] expected)
    {
        foreach (var (month, amount) in expected)
        {
            Assert.That(await Budgets.AmountOfAsync(month), Is.EqualTo(amount), month);
        }
    }
}
