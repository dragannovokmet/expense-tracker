using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

namespace ExpenseTracker.UiTests.Accounts;

/// <summary>
/// The focus on the page of an account after an action (keyboard and screen reader, R12): a form that opens is entered,
/// and a form that closes gives the focus back to the button that opened it.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class AccountFocusTests : UiTestBase
{
    private AccountsApi Accounts => new(Context.APIRequest);

    private AccountDetailsPage Details => new(Page);

    [SetUp]
    public async Task SignInNewUser() => await CreateSignedInUserAsync();

    [Test]
    public async Task The_focus_goes_from_Archive_to_Restore_and_back()
    {
        await OpenAsync();

        await Details.ArchiveButton.PressAsync("Enter");
        await Expect(Details.RestoreButton).ToBeFocusedAsync();

        await Details.RestoreButton.PressAsync("Enter");
        await Expect(Details.ArchiveButton).ToBeFocusedAsync();
    }

    [Test]
    public async Task Edit_opens_on_Name_and_Cancel_and_Save_return_to_Edit()
    {
        await OpenAsync();

        await Details.EditButton.PressAsync("Enter");
        await Expect(Details.Form.Name).ToBeFocusedAsync();
        await Details.Form.CancelButton.PressAsync("Enter");
        await Expect(Details.EditButton).ToBeFocusedAsync();

        await Details.EditButton.PressAsync("Enter");
        await Details.Form.Name.FillAsync("Savings");
        await Details.Form.SaveButton.PressAsync("Enter");
        await Expect(Details.Title).ToHaveTextAsync("Savings");
        await Expect(Details.EditButton).ToBeFocusedAsync();
    }

    [Test]
    public async Task The_focus_stays_on_Save_when_the_save_fails()
    {
        await OpenAsync();
        await FailedAnswer.OnAsync(Page, "PUT", "/api/accounts/");
        await Details.EditButton.PressAsync("Enter");

        await Details.Form.SaveButton.PressAsync("Enter");

        await Expect(Details.Form.FormError).ToBeVisibleAsync();
        await Expect(Details.Form.SaveButton).ToBeFocusedAsync();
    }

    [Test]
    public async Task The_focus_returns_to_Delete_when_it_fails()
    {
        await OpenAsync();
        await FailedAnswer.OnAsync(Page, "DELETE", "/api/accounts/");

        await Details.DeleteButton.PressAsync("Enter");
        await ConfirmAsync();

        await Expect(Details.ActionError).ToBeVisibleAsync();
        await Expect(Details.DeleteButton).ToBeFocusedAsync();
    }

    [Test]
    public async Task The_focus_goes_from_Reveal_to_Hide_and_back()
    {
        await Details.GotoAsync(await Accounts.AddBankAccountAsync("Main", AccountsApi.UniCredit));

        await Details.RevealButton.PressAsync("Enter");
        await Expect(Details.HideButton).ToBeFocusedAsync();

        await Details.HideButton.PressAsync("Enter");
        await Expect(Details.RevealButton).ToBeFocusedAsync();
    }

    [Test]
    public async Task Add_card_opens_on_the_card_name_and_Cancel_and_Save_return_to_Add_card()
    {
        await OpenAsync();

        await Details.AddCardButton.PressAsync("Enter");
        await Expect(Details.CardForm.Name).ToBeFocusedAsync();
        await Details.CardForm.CancelButton.PressAsync("Enter");
        await Expect(Details.AddCardButton).ToBeFocusedAsync();

        await Details.AddCardButton.PressAsync("Enter");
        await Details.CardForm.FillAsync("Visa", "1111");
        await Details.CardForm.SaveButton.PressAsync("Enter");
        await Expect(Details.CardRows).ToHaveCountAsync(1);
        await Expect(Details.AddCardButton).ToBeFocusedAsync();
    }

    [Test]
    public async Task Edit_of_a_card_opens_on_the_card_name_and_Cancel_and_Save_return_to_the_same_card()
    {
        await OpenAsync("Amex", "Visa");

        await Button("Visa", "edit-card").PressAsync("Enter");
        await Expect(Details.CardForm.Name).ToBeFocusedAsync();
        await Expect(Details.CardForm.Name).ToHaveValueAsync("Visa");
        await Details.CardForm.CancelButton.PressAsync("Enter");
        await Expect(Button("Visa", "edit-card")).ToBeFocusedAsync();

        await Button("Visa", "edit-card").PressAsync("Enter");
        await Details.CardForm.SaveButton.PressAsync("Enter");
        await Expect(Details.CardForm.Form).ToHaveCountAsync(0);
        await Expect(Button("Visa", "edit-card")).ToBeFocusedAsync();
    }

    [Test]
    public async Task The_focus_stays_on_Save_card_when_the_save_fails()
    {
        await OpenAsync("Visa");
        await FailedAnswer.OnAsync(Page, "PUT", "/api/cards/");
        await Button("Visa", "edit-card").PressAsync("Enter");

        await Details.CardForm.SaveButton.PressAsync("Enter");

        await Expect(Details.CardForm.FormError).ToBeVisibleAsync();
        await Expect(Details.CardForm.SaveButton).ToBeFocusedAsync();
    }

    [Test]
    public async Task The_focus_goes_from_Archive_to_Restore_of_the_same_card_and_back()
    {
        await OpenAsync("Amex", "Visa");

        await Button("Visa", "archive-card").PressAsync("Enter");
        await Expect(Button("Visa", "restore-card")).ToBeFocusedAsync();

        await Button("Visa", "restore-card").PressAsync("Enter");
        await Expect(Button("Visa", "archive-card")).ToBeFocusedAsync();
    }

    // Equivalence partitions: a card in the middle, the last one, and the only one.
    [Test]
    public async Task After_a_delete_the_focus_goes_to_the_card_in_its_place_or_to_the_heading_when_none_is_left()
    {
        await OpenAsync("Amex", "Maestro", "Visa");

        await DeleteAsync("Maestro");
        await Expect(Details.CardRows).ToHaveCountAsync(2);
        await Expect(Button("Visa", "edit-card")).ToBeFocusedAsync();

        await DeleteAsync("Visa");
        await Expect(Details.CardRows).ToHaveCountAsync(1);
        await Expect(Button("Amex", "edit-card")).ToBeFocusedAsync();

        await DeleteAsync("Amex");
        await Expect(Details.CardsEmpty).ToBeVisibleAsync();
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Cards", Exact = true })).ToBeFocusedAsync();
    }

    [Test]
    public async Task The_focus_returns_to_Delete_of_the_card_when_it_fails()
    {
        await OpenAsync("Amex", "Visa");
        await FailedAnswer.OnAsync(Page, "DELETE", "/api/cards/");

        await DeleteAsync("Visa");

        await Expect(Details.ActionError).ToBeVisibleAsync();
        await Expect(Button("Visa", "delete-card")).ToBeFocusedAsync();
    }

    private async Task OpenAsync(params string[] cards)
    {
        var id = await Accounts.AddOnlineAccountAsync("Wallet");
        for (var i = 0; i < cards.Length; i++)
        {
            await Accounts.AddCardAsync(id, cards[i], $"{1111 * (i + 1)}");
        }

        await Details.GotoAsync(id);
        await Expect(Details.CardRows).ToHaveCountAsync(cards.Length);
    }

    private ILocator Button(string card, string testId) =>
        Details.CardRows.Filter(new() { HasText = card }).GetByTestId(testId);

    private async Task DeleteAsync(string card)
    {
        await Button(card, "delete-card").PressAsync("Enter");
        await ConfirmAsync();
    }

    private async Task ConfirmAsync()
    {
        await Expect(Details.Dialog.Dialog).ToBeFocusedAsync();
        await Details.Dialog.ConfirmButton.PressAsync("Enter");
    }
}
