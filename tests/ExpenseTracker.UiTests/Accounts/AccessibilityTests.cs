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
        await details.Dialog.CancelButton.ClickAsync();
        await Expect(details.Dialog.Dialog).ToHaveCountAsync(0);

        await details.CardRow("Visa · Debit · ****4821").GetByTestId("delete-card").ClickAsync();
        await Expect(details.Dialog.Message).ToBeVisibleAsync();
        await AssertNoViolationsAsync("delete card question");
        await details.Dialog.CancelButton.ClickAsync();
        await Expect(details.Dialog.Dialog).ToHaveCountAsync(0);

        await details.DeleteButton.ClickAsync();
        await Expect(details.Dialog.Message).ToBeVisibleAsync();
        await AssertNoViolationsAsync("delete account question");

        // An account with expenses cannot be deleted (US-ACC-04/AC6). Expenses do not exist yet, so the answer of the
        // API is replaced here; the page shown is the real one. The text is the message of the API.
        await Page.RouteAsync($"**/api/accounts/{id}", async route =>
        {
            if (route.Request.Method == "DELETE")
            {
                await route.FulfillAsync(new()
                {
                    Status = 409,
                    ContentType = "application/problem+json",
                    Body = "{\"detail\":\"This account has expenses. Archive it instead.\"}",
                });
            }
            else
            {
                await route.ContinueAsync();
            }
        });
        await details.Dialog.ConfirmButton.ClickAsync();
        await Expect(details.ActionError).ToContainTextAsync("This account has expenses. Archive it instead.");
        await Expect(details.ArchiveInsteadButton).ToBeVisibleAsync();
        await AssertNoViolationsAsync("account that cannot be deleted");
    }

    private async Task AssertNoViolationsAsync(string state)
    {
        var result = await Page.RunAxe(new AxeRunOptions { RunOnly = new RunOnlyOptions { Type = "tag", Values = [.. Wcag21AaTags] } });

        var report = result.Violations
            .Select(v => $"{v.Id} ({v.Impact}): {v.Help}; elements: {string.Join(" | ", v.Nodes.Select(n => $"{n.Html} {n.Any.FirstOrDefault()?.Message}"))}");
        Assert.That(report, Is.Empty, $"Accessibility violations on: {state}");
    }
}
