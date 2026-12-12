using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;
using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

namespace ExpenseTracker.UiTests.Accounts;

/// <summary>Automatic accessibility check of the account pages (TC-ACC-075, risk R12).</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class AccessibilityTests : AccountsUiTestBase
{
    // The rules of the test plan (5.1): WCAG 2.1 level A and AA.
    private static readonly string[] Wcag21AaTags = ["wcag2a", "wcag2aa", "wcag21a", "wcag21aa"];

    // EG: one test goes through every state of the pages, because axe only checks what is on the screen at that moment.
    [Test]
    [Property("TestCase", "TC-ACC-075")]
    public async Task Account_pages_have_no_WCAG_2_1_AA_violations()
    {
        var id = await Accounts.AddBankAccountAsync("Tekući račun", AccountsApi.UniCredit);
        await Accounts.AddCardAsync(id, "Visa", "4821");
        var list = new AccountsPage(Page);
        var form = new AccountFormPage(Page);
        var details = new AccountDetailsPage(Page);

        await list.GotoAsync();
        await Expect(list.Rows).ToHaveCountAsync(1);
        await AssertNoViolationsAsync("account list");

        await form.GotoAsync();
        await AssertNoViolationsAsync("new bank account form");

        await form.AccountType.SelectOptionAsync("Online");
        await Expect(form.Provider).ToBeVisibleAsync();
        await AssertNoViolationsAsync("new online account form");

        // The form with its error messages is a state of its own.
        await form.SaveButton.ClickAsync();
        await Expect(form.NameError).ToBeVisibleAsync();
        await AssertNoViolationsAsync("new account form with errors");

        await details.GotoAsync(id);
        await Expect(details.CardRows).ToHaveCountAsync(1);
        await AssertNoViolationsAsync("account details with a card");

        await details.RevealButton.ClickAsync();
        await Expect(details.HideButton).ToBeVisibleAsync();
        await AssertNoViolationsAsync("account details with the number revealed");

        await details.AddCardButton.ClickAsync();
        await details.CardForm.FillAsync("Mastercard", "4821");
        await details.CardForm.SaveButton.ClickAsync();
        await Expect(details.Dialog.Message).ToBeVisibleAsync();
        await AssertNoViolationsAsync("duplicate card question");
    }

    private async Task AssertNoViolationsAsync(string state)
    {
        var result = await Page.RunAxe(new AxeRunOptions { RunOnly = new RunOnlyOptions { Type = "tag", Values = [.. Wcag21AaTags] } });

        var report = result.Violations
            .Select(v => $"{v.Id} ({v.Impact}): {v.Help}; elements: {string.Join(" | ", v.Nodes.Select(n => n.Html))}");
        Assert.That(report, Is.Empty, $"Accessibility violations on: {state}");
    }
}
