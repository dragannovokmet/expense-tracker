using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Expenses;

/// <summary>Changing and deleting an expense (US-EXP-03): the expense page, the question before a delete, two tabs.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class ChangeExpenseTests : ExpensesUiTestBase
{
    private static readonly string ExpensesUrl = $"{TestSettings.WebBaseUrl}/expenses";

    [Test]
    [Property("TestCase", "TC-EXP-032")]
    public async Task Changing_the_amount_shows_the_new_amount_in_the_list_and_in_the_API()
    {
        var id = await Expenses.AddAsync(35.58m, await CategoryIdAsync("Food"));
        var details = new ExpenseDetailsPage(Page);
        await details.GotoAsync(id);

        await details.Form.Amount.FillAsync("36.58");
        await details.Form.SaveButton.ClickAsync();

        await Expect(Page).ToHaveURLAsync(ExpensesUrl);
        await Expect(new ExpensesPage(Page).Rows.First.GetByTestId("expense-amount")).ToHaveTextAsync("KM 36.58");
        Assert.That((await Expenses.GetAsync(id)).Amount, Is.EqualTo(36.58m));
    }

    // EP: an edit follows the rules of a new expense, one value per rule. A rejected edit leaves the expense as it was.
    // (A merchant of 101 characters cannot be typed in the form; the API test covers it.)
    [Test]
    [Property("TestCase", "TC-EXP-033")]
    public async Task An_edit_that_breaks_a_rule_is_rejected_and_the_expense_is_unchanged()
    {
        var food = await CategoryIdAsync("Food");
        var id = await Expenses.AddAsync(35.58m, food, date: "2026-01-10T12:00");
        var details = new ExpenseDetailsPage(Page);
        var form = details.Form;
        await details.GotoAsync(id);

        await form.Amount.FillAsync("0");
        await form.SaveButton.ClickAsync();
        await Expect(form.AmountError).ToHaveTextAsync("Amount must be greater than 0.");

        await form.PasteAmountAsync("10.555");
        await form.SaveButton.ClickAsync();
        await Expect(form.AmountError).ToHaveTextAsync("Amount can have at most 2 decimals.");

        await form.Amount.FillAsync("35.58");
        await form.DateAndTime.FillAsync($"{DateTime.UtcNow.AddDays(2):yyyy-MM-dd}T12:00");
        await form.SaveButton.ClickAsync();
        await Expect(form.DateError).ToHaveTextAsync("Date cannot be in the future.");

        await form.DateAndTime.FillAsync("2026-01-10T12:00");
        await form.Category.SelectOptionAsync(new SelectOptionValue { Label = "Choose a category" });
        await form.SaveButton.ClickAsync();
        await Expect(form.CategoryError).ToHaveTextAsync("Category is required.");

        var unchanged = await Expenses.GetAsync(id);
        Assert.That(unchanged.Amount, Is.EqualTo(35.58m));
        Assert.That(unchanged.CategoryId, Is.EqualTo(food));
        Assert.That(unchanged.Date, Does.StartWith("2026-01-10T12:00"));
    }

    // ST: the question before a delete. Cancel keeps the expense; confirm removes it.
    [Test]
    [Property("TestCase", "TC-EXP-034")]
    public async Task Delete_asks_first_cancel_keeps_the_expense_and_confirm_removes_it()
    {
        var id = await Expenses.AddAsync(35.58m, await CategoryIdAsync("Food"));
        var details = new ExpenseDetailsPage(Page);
        await details.GotoAsync(id);

        await details.DeleteButton.ClickAsync();
        await Expect(details.Dialog.Message).ToHaveTextAsync("Delete this expense? This cannot be undone.");
        await details.Dialog.CancelButton.ClickAsync();

        await Expect(details.Dialog.Dialog).ToHaveCountAsync(0);
        Assert.That(await Expenses.StatusOfAsync(id), Is.EqualTo(200), "Cancel must keep the expense.");

        await details.DeleteButton.ClickAsync();
        await details.Dialog.ConfirmButton.ClickAsync();

        await Expect(Page).ToHaveURLAsync(ExpensesUrl);
        await Expect(new ExpensesPage(Page).EmptyMessage).ToBeVisibleAsync();
        Assert.That(await Expenses.StatusOfAsync(id), Is.EqualTo(404));
    }

    // EG: two tabs with the same expense. The second save is rejected, nothing of the first is overwritten.
    [Test]
    [Property("TestCase", "TC-EXP-036")]
    public async Task The_second_of_two_saves_from_two_tabs_is_rejected_and_nothing_is_overwritten()
    {
        var id = await Expenses.AddAsync(35.58m, await CategoryIdAsync("Food"), description: "Kafa");
        var tab1 = new ExpenseDetailsPage(Page);
        var secondTab = await Context.NewPageAsync();
        var tab2 = new ExpenseDetailsPage(secondTab);
        await tab1.GotoAsync(id);
        await tab2.GotoAsync(id);

        await tab1.Form.Amount.FillAsync("36.58");
        await tab1.Form.SaveButton.ClickAsync();
        await Expect(Page).ToHaveURLAsync(ExpensesUrl);

        await tab2.Form.Description.FillAsync("Kasa");
        await tab2.Form.SaveButton.ClickAsync();

        await Expect(tab2.Form.FormError).ToContainTextAsync("This expense was changed in the meantime. Reload it.");
        var stored = await Expenses.GetAsync(id);
        Assert.That(stored.Amount, Is.EqualTo(36.58m));
        Assert.That(stored.Description, Is.EqualTo("Kafa"));

        // Reload shows the current values, and the change can be made again on top of them.
        await tab2.Form.ReloadButton.ClickAsync();
        await Expect(tab2.Form.Amount).ToHaveValueAsync("36.58");
        await tab2.Form.Description.FillAsync("Kasa");
        await tab2.Form.SaveButton.ClickAsync();
        // The error is gone already after Reload, so only the return to the list shows that the save has finished.
        await Expect(secondTab).ToHaveURLAsync(ExpensesUrl);
        Assert.That((await Expenses.GetAsync(id)).Description, Is.EqualTo("Kasa"));
    }

    // EG: delete in one tab, then in the other. The second one says the expense is gone and the list no longer has it.
    [Test]
    [Property("TestCase", "TC-EXP-037")]
    public async Task Deleting_an_expense_that_is_already_deleted_says_so_and_the_list_has_no_trace_of_it()
    {
        var id = await Expenses.AddAsync(35.58m, await CategoryIdAsync("Food"), merchant: "Gone");
        var tab1 = new ExpenseDetailsPage(Page);
        var page2 = await Context.NewPageAsync();
        var tab2 = new ExpenseDetailsPage(page2);
        await tab1.GotoAsync(id);
        await tab2.GotoAsync(id);

        await tab1.DeleteButton.ClickAsync();
        await tab1.Dialog.ConfirmButton.ClickAsync();
        await Expect(Page).ToHaveURLAsync(ExpensesUrl);

        await tab2.DeleteButton.ClickAsync();
        await tab2.Dialog.ConfirmButton.ClickAsync();

        await Expect(tab2.ActionError).ToHaveTextAsync("This expense no longer exists.");
        await tab2.BackLink.ClickAsync();
        var list2 = new ExpensesPage(page2);
        await Expect(list2.EmptyMessage).ToBeVisibleAsync();
        await Expect(list2.Row("Gone")).ToHaveCountAsync(0);
    }
}
