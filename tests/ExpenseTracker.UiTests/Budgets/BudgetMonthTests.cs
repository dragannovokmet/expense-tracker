using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Budgets;

/// <summary>The month of the Budget page is in its address (US-BUD-02/AC21), and what belongs to a month stays with it (US-BUD-01/AC22 to AC24).</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class BudgetMonthTests : BudgetUiTestBase
{
    // TC-BUD-038, equivalence partitions: the month survives a reload and Back.
    [Test]
    [Property("TestCase", "TC-BUD-038")]
    public async Task The_month_of_the_budget_is_in_the_address()
    {
        await Budgets.SetAsync("2026-11", 1700m);
        await Budgets.SetAsync("2027-01", 1900m);
        await SetLocalNowAsync(2026, 12, 17);

        await Page.GotoAsync("/budget?month=2026-11");
        await ShowsAsync("November 2026", "KM 1,700.00");
        await Page.ReloadAsync();
        await ShowsAsync("November 2026", "KM 1,700.00");

        await Budget.GoNextAsync("December 2026");
        await Budget.GoNextAsync("January 2027");
        await Expect(Page).ToHaveURLAsync($"{TestSettings.WebBaseUrl}/budget?month=2027-01");
        await ShowsAsync("January 2027", "KM 1,900.00");

        await Page.GoBackAsync();
        await ShowsAsync("December 2026", "KM 1,700.00");

        async Task ShowsAsync(string month, string amount)
        {
            await Expect(Budget.Month).ToHaveTextAsync(month, new() { Timeout = Timeouts.AppLoad });
            await Expect(Budget.Results).ToHaveAttributeAsync("aria-busy", "false", new() { Timeout = Timeouts.AppLoad });
            await Expect(Budget.Overall.Amount).ToHaveTextAsync(amount);
        }
    }

    // TC-BUD-038, boundary values and equivalence partitions: the first and the last month, and values that are not a month.
    [TestCase("?month=2000-01", "January 2000")]
    [TestCase("?month=2100-12", "December 2100")]
    [TestCase("?month=1999-12", "December 2026")]
    [TestCase("?month=2101-01", "December 2026")]
    [TestCase("?month=2026-13", "December 2026")]
    [TestCase("?month=abc", "December 2026")]
    [TestCase("", "December 2026")]
    [Property("TestCase", "TC-BUD-038")]
    public async Task An_address_with_a_month_that_is_not_valid_opens_the_current_one(string query, string month)
    {
        await SetLocalNowAsync(2026, 12, 17);

        await Page.GotoAsync($"/budget{query}");

        await Expect(Budget.Month).ToHaveTextAsync(month, new() { Timeout = Timeouts.AppLoad });
        await Expect(Budget.Results).ToHaveAttributeAsync("aria-busy", "false", new() { Timeout = Timeouts.AppLoad });
        await Expect(Budget.LoadError).ToHaveCountAsync(0);
    }

    // TC-BUD-039, error guessing: Back while the question about past months is open. The question must go: confirming it
    // would change a month that is no longer on the screen.
    [Test]
    [Property("TestCase", "TC-BUD-039")]
    public async Task Back_closes_the_question_about_past_months()
    {
        await Budgets.SetAsync("2026-10", 1000m);
        await SetLocalNowAsync(2026, 12, 17);
        await Budget.GotoAsync();
        await Budget.GoPreviousAsync("November 2026");
        await Budget.SubmitAsync("Overall", "500");
        await Expect(Budget.Question.Dialog).ToBeVisibleAsync();

        await Page.GoBackAsync();

        await Budget.ShowsAsync("December 2026");
        await Expect(Budget.Question.Dialog).ToHaveCountAsync(0);
        Assert.That(await Budgets.AmountOfAsync("2026-11"), Is.EqualTo(1000m), "Nothing was saved.");
    }

    // TC-BUD-040, error guessing: Back while a save is running, and then the save fails. The message names the month it is
    // about, and the amount goes, so another Save cannot set it for the month on the screen.
    [TestCase(500, "{}", "Something went wrong. Try again.")]
    [TestCase(400, ArchivedCategory, "This category is archived.")]
    [Property("TestCase", "TC-BUD-040")]
    public async Task A_save_that_fails_after_Back_names_its_month_and_empties_the_amount(int status, string body, string reason)
    {
        await Budgets.SetAsync("2026-12", 1700m);
        await SetLocalNowAsync(2026, 12, 17);
        await Budget.GotoAsync();
        await Budget.GoNextAsync("January 2027");
        var answer = await HoldChangesAsync("PUT", status, body);
        await Budget.SubmitAsync("Overall", "1900");
        await answer.Asked;

        await Page.GoBackAsync();
        await Budget.ShowsAsync("December 2026");
        await Expect(Budget.Amount).ToHaveValueAsync("1900");
        answer.Release();

        await Expect(Budget.ActionError).ToHaveTextAsync($"The budget of January 2027 was not saved. {reason}");
        await Expect(Budget.Amount).ToHaveValueAsync(string.Empty);
        await Expect(Budget.CategoryError).ToHaveCountAsync(0);
        await Expect(Budget.Month).ToHaveTextAsync("December 2026");
        await Expect(Budget.Overall.Amount).ToHaveTextAsync("KM 1,700.00");
    }

    // TC-BUD-040, equivalence partitioning: the same for a removal. It has nothing to do with the amount in the form.
    [Test]
    [Property("TestCase", "TC-BUD-040")]
    public async Task A_removal_that_fails_after_Back_names_its_month()
    {
        await Budgets.SetAsync("2026-12", 1700m);
        await SetLocalNowAsync(2026, 12, 17);
        await Budget.GotoAsync();
        await Budget.GoNextAsync("January 2027");
        var answer = await HoldChangesAsync("DELETE", 500, "{}");
        await Budget.Amount.FillAsync("250");
        await Budget.Overall.Remove.ClickAsync();
        await answer.Asked;

        await Page.GoBackAsync();
        await Budget.ShowsAsync("December 2026");
        answer.Release();

        await Expect(Budget.ActionError)
            .ToHaveTextAsync("The budget of January 2027 was not removed. Something went wrong. Try again.");
        await Expect(Budget.Amount).ToHaveValueAsync("250");
    }

    // TC-BUD-041, state transitions: the message of a failed save is on the screen, and goes with its month. Both places
    // where it can be: above the form and at the field.
    [TestCase(500, "{}", "Something went wrong. Try again.", false)]
    [TestCase(400, ArchivedCategory, "This category is archived.", true)]
    [Property("TestCase", "TC-BUD-041")]
    public async Task The_message_of_a_failed_save_does_not_follow_to_another_month(
        int status, string body, string message, bool atTheField)
    {
        await SetLocalNowAsync(2026, 12, 17);
        await Budget.GotoAsync();
        await Budget.GoNextAsync("January 2027");
        var answer = await HoldChangesAsync("PUT", status, body);
        answer.Release();
        await Budget.SubmitAsync("Overall", "1900");
        await Expect(atTheField ? Budget.CategoryError : Budget.ActionError).ToHaveTextAsync(message);

        await Page.GoBackAsync();

        await Budget.ShowsAsync("December 2026");
        await Expect(Budget.ActionError).ToHaveCountAsync(0);
        await Expect(Budget.CategoryError).ToHaveCountAsync(0);
    }

    private const string ArchivedCategory = """{"errors":{"categoryId":["This category is archived."]}}""";

    /// <summary>Answers every change of a budget with an error, but only after it is released.</summary>
    private Task<HeldAnswer> HoldChangesAsync(string method, int status, string body) =>
        HeldAnswer.OnAsync(Page, method, "/api/budgets", status, body);

    // Boundary values, the first and the last month: the button that was used is now disabled, so the focus goes to the
    // other one (R12, the same rule as US-DSH-01/AC21). In between it stays on the button.
    [Test]
    public async Task The_focus_stays_on_the_button_of_the_month_or_moves_to_the_other_one()
    {
        await OpenAsync("2000-03", "March 2000");
        await Budget.Previous.PressAsync("Enter");
        await Budget.ShowsAsync("February 2000");
        await Expect(Budget.Previous).ToBeFocusedAsync();
        await Budget.Previous.PressAsync("Enter");
        await Budget.ShowsAsync("January 2000");
        await Expect(Budget.Next).ToBeFocusedAsync();

        await OpenAsync("2100-11", "November 2100");
        await Budget.Next.PressAsync("Enter");
        await Budget.ShowsAsync("December 2100");
        await Expect(Budget.Previous).ToBeFocusedAsync();

        async Task OpenAsync(string month, string name)
        {
            await Page.GotoAsync($"/budget?month={month}");
            await Expect(Budget.Title).ToBeVisibleAsync(new() { Timeout = Timeouts.AppLoad });
            await Budget.ShowsAsync(name);
        }
    }

    // Error guessing: the user leaves the button while the last month loads. The button is disabled then, but the focus
    // must stay where the user went.
    [Test]
    public async Task The_focus_is_not_taken_from_a_link_while_the_last_month_loads()
    {
        await Page.GotoAsync("/budget?month=2100-11");
        await Expect(Budget.Title).ToBeVisibleAsync(new() { Timeout = Timeouts.AppLoad });
        await Budget.ShowsAsync("November 2100");
        var december = await HeldAnswer.OfApiAsync(Page, "GET", "month=2100-12");
        var link = Page.GetByRole(AriaRole.Navigation).GetByRole(AriaRole.Link, new() { Name = "Reports" });

        await Budget.Next.PressAsync("Enter");
        await december.Asked;
        await link.FocusAsync();
        december.Release();

        await Budget.ShowsAsync("December 2100");
        // The page gets the answer a moment after the browser has it. Two frames later it has drawn what it does with it.
        await Page.EvaluateAsync("() => new Promise(done => requestAnimationFrame(() => requestAnimationFrame(done)))");
        await Expect(link).ToBeFocusedAsync();
    }
}
