using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Budgets;

/// <summary>US-BUD-01 on the page: the amount, archived categories and a double click.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class BudgetFormTests : BudgetUiTestBase
{
    // TC-BUD-007 (UI part), equivalence partitions: a comma and a point are both accepted and saved exactly.
    [TestCase("1700,50")]
    [TestCase("1700.50")]
    [Property("TestCase", "TC-BUD-007")]
    public async Task An_amount_with_a_decimal_comma_or_point_is_saved_exactly(string text)
    {
        await SetLocalNowAsync(2026, 10, 17);
        await Budget.GotoAsync();

        await Budget.SubmitAsync("Overall", text);
        await Budget.WaitForSavedAsync();

        await Expect(Budget.Overall.Amount).ToHaveTextAsync("KM 1,700.50");
        Assert.That(await Budgets.AmountOfAsync("2026-10"), Is.EqualTo(1700.50m));
    }

    // TC-BUD-007 (UI part), equivalence partitions: a rejected amount is explained and the old budget stays.
    [TestCase("0", "Amount must be greater than 0.")]
    [TestCase("1,000", "Amount can have at most 2 decimals.")]
    [TestCase("abc", "Amount is not a valid number.")]
    [TestCase("", "Amount is required.")]
    [Property("TestCase", "TC-BUD-007")]
    public async Task A_rejected_amount_keeps_the_old_budget(string text, string message)
    {
        await Budgets.SetAsync("2026-10", 1000m);
        await SetLocalNowAsync(2026, 10, 17);
        await Budget.GotoAsync();
        if (text.Length > 0)
        {
            await Budget.PasteAmountAsync(text);
        }

        await Budget.Save.ClickAsync();

        await Expect(Budget.AmountError).ToHaveTextAsync(message);
        await Expect(Budget.Overall.Amount).ToHaveTextAsync("KM 1,000.00");
        Assert.That(await Budgets.AmountOfAsync("2026-10"), Is.EqualTo(1000m));
    }

    // TC-BUD-009 (UI part), decision table: an archived category is not offered, its budget stays and can be removed.
    // Control: an active category is offered and accepted.
    [Test]
    [Property("TestCase", "TC-BUD-009")]
    public async Task An_archived_category_is_not_offered_but_its_budget_can_be_removed()
    {
        var travel = await CategoryIdAsync("Travel");
        await Budgets.SetAsync("2026-10", 300m, travel);
        await Categories.ArchiveAsync(travel);
        await SetLocalNowAsync(2026, 10, 17);
        await Budget.GotoAsync();

        await Expect(Budget.TargetOptions.Filter(new() { HasTextString = "Travel" })).ToHaveCountAsync(0);
        await Expect(Budget.Category("Travel").Amount).ToHaveTextAsync("KM 300.00");
        await Expect(Budget.Category("Travel").ArchivedMark).ToHaveTextAsync("Archived");

        await Budget.Category("Travel").Remove.ClickAsync();

        await Expect(Budget.CategoryRows).ToHaveCountAsync(0);
        Assert.That(await Budgets.AmountOfAsync("2026-10", travel), Is.Null);

        await Budget.SubmitAsync("Food", "400");
        await Budget.WaitForSavedAsync();
        await Expect(Budget.Category("Food").Amount).ToHaveTextAsync("KM 400.00");
    }

    // TC-BUD-012 (UI part), error guessing: a double click sends one request. The answer is held back, so the second
    // click happens while the first save is still running.
    [Test]
    [Property("TestCase", "TC-BUD-012")]
    public async Task A_double_click_on_Save_makes_one_budget()
    {
        await SetLocalNowAsync(2026, 10, 17);
        await Budget.GotoAsync();
        var held = new TaskCompletionSource<IRoute>(TaskCreationOptions.RunContinuationsAsynchronously);
        var saves = 0;
        await Page.RouteAsync("**/api/budgets", async route =>
        {
            // The preflight of the browser is not a save.
            if (route.Request.Method == "PUT" && Interlocked.Increment(ref saves) == 1)
            {
                held.SetResult(route);
            }
            else
            {
                await route.ContinueAsync();
            }
        });
        await Budget.Amount.FillAsync("1700");

        await Budget.Save.DblClickAsync();
        var first = await held.Task.WaitAsync(TimeSpan.FromMilliseconds(Timeouts.AppLoad));
        await Expect(Budget.Save).ToBeDisabledAsync();
        await first.ContinueAsync();
        await Budget.WaitForSavedAsync();

        Assert.That(Volatile.Read(ref saves), Is.EqualTo(1), "The second click must not send a request.");
        await Expect(Budget.Overall.Amount).ToHaveTextAsync("KM 1,700.00");
        Assert.That(await Budgets.AmountOfAsync("2026-10"), Is.EqualTo(1700m));
    }
}
