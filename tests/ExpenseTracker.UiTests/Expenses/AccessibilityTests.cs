using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;
using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

namespace ExpenseTracker.UiTests.Expenses;

/// <summary>Automatic accessibility check of the expense pages (TC-EXP-060, risk R12).</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class AccessibilityTests : ExpensesUiTestBase
{
    // The rules of the test plan (5.1): WCAG 2.1 level A and AA.
    private static readonly string[] Wcag21AaTags = ["wcag2a", "wcag2aa", "wcag21a", "wcag21aa"];

    // EG: one test goes through every state of the pages, because axe only checks what is on the screen at that moment.
    [Test]
    [Property("TestCase", "TC-EXP-060")]
    public async Task Expense_pages_have_no_WCAG_2_1_AA_violations()
    {
        var list = new ExpensesPage(Page);
        var form = new ExpenseFormPage(Page);
        var details = new ExpenseDetailsPage(Page);

        await list.GotoAsync();
        await Expect(list.EmptyMessage).ToBeVisibleAsync();
        await AssertNoViolationsAsync("expense list of a user without expenses");

        var food = await CategoryIdAsync("Food");
        var uc = await Accounts.AddBankAccountAsync("UC", AccountsApi.UniCredit);
        var id = await Expenses.AddAsync(35.58m, food, accountId: uc, merchant: "Konzum", description: "Kafa");
        await Expenses.AddAsync(15m, food, currency: "EUR", merchant: "Bingo");
        await Page.ReloadAsync();
        await Expect(list.Rows).ToHaveCountAsync(2);
        await Expect(list.Totals).ToBeVisibleAsync();
        await AssertNoViolationsAsync("expense list with filters and totals");

        await list.Search.FillAsync("nothing-matches-this");
        await list.ApplyFilters.ClickAsync();
        await Expect(list.NoResultsMessage).ToBeVisibleAsync();
        await AssertNoViolationsAsync("expense list without results");

        await list.MinimumAmount.FillAsync("abc");
        await list.ApplyFilters.ClickAsync();
        await Expect(list.AmountError).ToBeVisibleAsync();
        await AssertNoViolationsAsync("expense list with a filter error");

        await form.GotoAsync();
        await AssertNoViolationsAsync("new expense form");

        await form.SaveButton.ClickAsync();
        await Expect(form.AmountError).ToBeVisibleAsync();
        await Expect(form.CategoryError).ToBeVisibleAsync();
        await AssertNoViolationsAsync("new expense form with errors");

        await details.GotoAsync(id);
        await AssertNoViolationsAsync("expense details");

        await details.DeleteButton.ClickAsync();
        await Expect(details.Dialog.Message).ToBeVisibleAsync();
        await AssertNoViolationsAsync("delete expense question");
        await details.Dialog.CancelButton.ClickAsync();
        await Expect(details.Dialog.Dialog).ToHaveCountAsync(0);

        // The expense is changed elsewhere (the API) while this page is open: the save is refused.
        await Expenses.ChangeAmountAsync(id, 40m);
        await details.Form.Description.FillAsync("Kasa");
        await details.Form.SaveButton.ClickAsync();
        await Expect(details.Form.FormError).ToContainTextAsync("This expense was changed in the meantime. Reload it.");
        await AssertNoViolationsAsync("expense changed in the meantime");
    }

    private async Task AssertNoViolationsAsync(string state)
    {
        var result = await Page.RunAxe(new AxeRunOptions { RunOnly = new RunOnlyOptions { Type = "tag", Values = [.. Wcag21AaTags] } });

        var report = result.Violations
            .Select(v => $"{v.Id} ({v.Impact}): {v.Help}; elements: {string.Join(" | ", v.Nodes.Select(n => $"{n.Html} {n.Any.FirstOrDefault()?.Message}"))}");
        Assert.That(report, Is.Empty, $"Accessibility violations on: {state}");
    }
}
