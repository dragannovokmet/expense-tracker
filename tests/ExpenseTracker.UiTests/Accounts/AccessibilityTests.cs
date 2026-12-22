using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

namespace ExpenseTracker.UiTests.Accounts;

/// <summary>Automatic accessibility check of the account pages (TC-ACC-075, risk R12).</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class AccessibilityTests : AccountsUiTestBase
{
    // EG: one test goes through every state of the pages, because axe only checks what is on the screen at that moment.
    [Test]
    [Property("TestCase", "TC-ACC-075")]
    public async Task Account_pages_have_no_WCAG_2_1_AA_violations()
    {
        var id = await Accounts.AddBankAccountAsync("Tekući račun", AccountsApi.UniCredit);
        await Accounts.AddCardAsync(id, "Visa", "4821");
        var food = (await new CategoriesApi(Context.APIRequest).FindAsync("Food")).Id;
        await new ExpensesApi(Context.APIRequest).AddAsync(10m, food, accountId: id);
        var list = new AccountsPage(Page);
        var form = new AccountFormPage(Page);
        var details = new AccountDetailsPage(Page);

        await list.GotoAsync();
        await Expect(list.Rows).ToHaveCountAsync(1);
        await Page.AssertNoAccessibilityViolationsAsync("account list");

        await form.GotoAsync();
        await Page.AssertNoAccessibilityViolationsAsync("new bank account form");

        await form.AccountType.SelectOptionAsync("Online");
        await Expect(form.Provider).ToBeVisibleAsync();
        await Page.AssertNoAccessibilityViolationsAsync("new online account form");

        // The form with its error messages is a state of its own.
        await form.SaveButton.ClickAsync();
        await Expect(form.NameError).ToBeVisibleAsync();
        await Page.AssertNoAccessibilityViolationsAsync("new account form with errors");

        await details.GotoAsync(id);
        await Expect(details.CardRows).ToHaveCountAsync(1);
        await Page.AssertNoAccessibilityViolationsAsync("account details with a card");

        await details.RevealButton.ClickAsync();
        await Expect(details.HideButton).ToBeVisibleAsync();
        await Page.AssertNoAccessibilityViolationsAsync("account details with the number revealed");

        await details.AddCardButton.ClickAsync();
        await details.CardForm.FillAsync("Mastercard", "4821");
        await details.CardForm.SaveButton.ClickAsync();
        await Expect(details.Dialog.Message).ToBeVisibleAsync();
        await Page.AssertNoAccessibilityViolationsAsync("duplicate card question");
        await details.Dialog.CancelButton.ClickAsync();
        await Expect(details.Dialog.Dialog).ToHaveCountAsync(0);

        await details.CardRow("Visa · Debit · ****4821").GetByTestId("delete-card").ClickAsync();
        await Expect(details.Dialog.Message).ToBeVisibleAsync();
        await Page.AssertNoAccessibilityViolationsAsync("delete card question");
        await details.Dialog.CancelButton.ClickAsync();
        await Expect(details.Dialog.Dialog).ToHaveCountAsync(0);

        await details.DeleteButton.ClickAsync();
        await Expect(details.Dialog.Message).ToBeVisibleAsync();
        await Page.AssertNoAccessibilityViolationsAsync("delete account question");

        // An account with expenses cannot be deleted (US-ACC-04/AC6). The expense is a real one, so the answer is the real one.
        await details.Dialog.ConfirmButton.ClickAsync();
        await Expect(details.ActionError).ToContainTextAsync("This account has expenses. Archive it instead.");
        await Expect(details.ArchiveInsteadButton).ToBeVisibleAsync();
        await Page.AssertNoAccessibilityViolationsAsync("account that cannot be deleted");
    }
}
