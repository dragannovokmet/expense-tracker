using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

namespace ExpenseTracker.UiTests.Accounts;

/// <summary>Cards on the account details page (US-ACC-03).</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class CardTests : AccountsUiTestBase
{
    [Test]
    [Property("TestCase", "TC-ACC-034")]
    public async Task Cards_are_added_through_the_form_and_shown_under_their_own_account()
    {
        var uc = await Accounts.AddBankAccountAsync("Tekući račun", AccountsApi.UniCredit);
        var intesa = await Accounts.AddBankAccountAsync("Intesa račun", AccountsApi.Intesa);
        await Accounts.AddCardAsync(intesa, "Maestro", "9999");
        var details = new AccountDetailsPage(Page);
        await details.GotoAsync(uc);
        await Expect(details.CardsEmpty).ToHaveTextAsync("No cards yet.");

        await details.AddCardButton.ClickAsync();
        await Expect(details.CardForm.Type).ToHaveValueAsync("Debit");
        await details.CardForm.FillAsync("Shop & Fun Sparkasse", "4821", type: "Credit");
        await details.CardForm.SaveButton.ClickAsync();
        await Expect(details.CardForm.Form).ToHaveCountAsync(0);
        await details.AddCardAsync("Visa", "1234");

        await Expect(details.CardRows).ToHaveCountAsync(2);
        await Expect(details.CardRow("Shop & Fun Sparkasse · Credit · ****4821")).ToHaveCountAsync(1);
        await Expect(details.CardRow("Visa · Debit · ****1234")).ToHaveCountAsync(1);
        await Expect(details.CardRow("Maestro · Debit · ****9999")).ToHaveCountAsync(0);
    }

    // EG: the field stops typing after 4 characters, but a pasted number is not cut to its first 4 digits
    // (those are the bank's prefix, not the last digits) - it is refused.
    [Test]
    [Property("TestCase", "TC-ACC-037")]
    public async Task A_full_card_number_cannot_be_typed_and_a_pasted_one_is_refused_whole()
    {
        var id = await Accounts.AddBankAccountAsync("Tekući račun", AccountsApi.UniCredit);
        var details = new AccountDetailsPage(Page);
        await details.GotoAsync(id);
        await details.AddCardButton.ClickAsync();
        await details.CardForm.Name.FillAsync("Visa");

        await details.CardForm.Last4.PressSequentiallyAsync("4111111111111111");
        await Expect(details.CardForm.Last4).ToHaveValueAsync("4111");

        // Fill puts the whole value in at once, like a paste.
        await details.CardForm.Last4.FillAsync("4111 1111 1111 1111");
        await Expect(details.CardForm.Last4).ToHaveValueAsync("4111 1111 1111 1111");
        await details.CardForm.SaveButton.ClickAsync();

        await Expect(details.CardForm.Last4Error).ToHaveTextAsync("Enter the last 4 digits of the card.");
        Assert.That(await Accounts.CardsOfAsync(id), Is.Empty, "A pasted number must never be saved as its first 4 digits.");
    }

    [Test]
    [Property("TestCase", "TC-ACC-039")]
    public async Task A_virtual_card_on_an_online_account_has_the_Virtual_label()
    {
        var id = await Accounts.AddOnlineAccountAsync("AirCash - KM");
        var details = new AccountDetailsPage(Page);
        await details.GotoAsync(id);

        await details.AddCardAsync("AirCash virtual", "1234", type: "Prepaid", isVirtual: true);
        await details.AddCardAsync("AirCash Mastercard", "5678");

        await Expect(details.CardRow("AirCash virtual · Prepaid · ****1234").GetByTestId("card-virtual")).ToHaveTextAsync("Virtual");
        await Expect(details.CardRow("AirCash Mastercard · Debit · ****5678").GetByTestId("card-virtual")).ToHaveCountAsync(0);
    }

    [Test]
    [Property("TestCase", "TC-ACC-042")]
    public async Task Adding_a_card_with_the_digits_of_another_card_asks_first()
    {
        var id = await Accounts.AddBankAccountAsync("Tekući račun", AccountsApi.UniCredit);
        await Accounts.AddCardAsync(id, "Visa", "4821");
        var details = new AccountDetailsPage(Page);
        await details.GotoAsync(id);

        // Cancel: nothing is saved.
        await details.AddCardButton.ClickAsync();
        await details.CardForm.FillAsync("Mastercard", "4821");
        await details.CardForm.SaveButton.ClickAsync();
        await Expect(details.Dialog.Message).ToHaveTextAsync("This account already has a card ending in 4821. Add it anyway?");
        await details.Dialog.CancelButton.ClickAsync();
        await Expect(details.Dialog.Dialog).ToHaveCountAsync(0);
        Assert.That(await Accounts.CardsOfAsync(id), Has.Count.EqualTo(1));

        // Add: the second card is saved.
        await details.CardForm.SaveButton.ClickAsync();
        await details.Dialog.ConfirmButton.ClickAsync();
        await Expect(details.CardRows).ToHaveCountAsync(2);
        Assert.That(await Accounts.CardsOfAsync(id), Has.Count.EqualTo(2));

        // Control: other digits are saved without a question.
        await details.AddCardAsync("Maestro", "1234");
        await Expect(details.CardRows).ToHaveCountAsync(3);
    }

    // The question names an archived card, because a replacement card often keeps the digits of the expired one.
    [Test]
    [Property("TestCase", "TC-ACC-042")]
    public async Task The_question_says_so_when_the_card_with_the_same_digits_is_archived()
    {
        var id = await Accounts.AddBankAccountAsync("Tekući račun", AccountsApi.UniCredit);
        var old = await Accounts.AddCardAsync(id, "Visa stara", "4821");
        await Accounts.ArchiveCardAsync(old);
        var details = new AccountDetailsPage(Page);
        await details.GotoAsync(id);

        await details.AddCardButton.ClickAsync();
        await details.CardForm.FillAsync("Visa nova", "4821");
        await details.CardForm.SaveButton.ClickAsync();

        await Expect(details.Dialog.Message).ToHaveTextAsync("This account already has an archived card ending in 4821. Add it anyway?");
    }

    [Test]
    [Property("TestCase", "TC-ACC-043")]
    public async Task Changing_a_card_to_the_digits_of_another_card_asks_but_renaming_does_not()
    {
        var id = await Accounts.AddBankAccountAsync("Tekući račun", AccountsApi.UniCredit);
        await Accounts.AddCardAsync(id, "Visa", "4821");
        await Accounts.AddCardAsync(id, "Maestro", "1234");
        var details = new AccountDetailsPage(Page);
        await details.GotoAsync(id);

        // The card 1234 gets the digits 4821: the question, worded for a change.
        await details.CardRow("Maestro · Debit · ****1234").GetByTestId("edit-card").ClickAsync();
        await details.CardForm.Last4.FillAsync("4821");
        await details.CardForm.SaveButton.ClickAsync();
        await Expect(details.Dialog.Message).ToHaveTextAsync("This account already has a card ending in 4821. Save it anyway?");
        await Expect(details.Dialog.ConfirmButton).ToHaveTextAsync("Save");
        await details.Dialog.CancelButton.ClickAsync();
        await details.CardForm.CancelButton.ClickAsync();
        await Expect(details.CardRow("Maestro · Debit · ****1234")).ToHaveCountAsync(1);

        // Renaming the card 4821 does not ask: its own digits are not a duplicate.
        await details.CardRow("Visa · Debit · ****4821").GetByTestId("edit-card").ClickAsync();
        await details.CardForm.Name.FillAsync("Visa Gold");
        await details.CardForm.SaveButton.ClickAsync();

        await Expect(details.CardRow("Visa Gold · Debit · ****4821")).ToHaveCountAsync(1);
        await Expect(details.Dialog.Dialog).ToHaveCountAsync(0);
    }

    [Test]
    [Property("TestCase", "TC-ACC-041")]
    public async Task Card_validation_messages_are_shown_next_to_their_fields()
    {
        var id = await Accounts.AddBankAccountAsync("Tekući račun", AccountsApi.UniCredit);
        var details = new AccountDetailsPage(Page);
        await details.GotoAsync(id);
        await details.AddCardButton.ClickAsync();

        await details.CardForm.FillAsync("", "482");
        await details.CardForm.SaveButton.ClickAsync();
        await Expect(details.CardForm.NameError).ToHaveTextAsync("Card name is required.");
        await Expect(details.CardForm.Last4Error).ToHaveTextAsync("Enter the last 4 digits of the card.");

        await details.CardForm.FillAsync(new string('K', 51), "4821");
        await details.CardForm.SaveButton.ClickAsync();
        await Expect(details.CardForm.NameError).ToHaveTextAsync("Card name can have at most 50 characters.");
        await Expect(details.CardForm.Last4Error).ToHaveCountAsync(0);

        Assert.That(await Accounts.CardsOfAsync(id), Is.Empty);
    }

    [Test]
    [Property("TestCase", "TC-ACC-077")]
    public async Task A_double_click_on_Save_creates_one_card()
    {
        var id = await Accounts.AddBankAccountAsync("Tekući račun", AccountsApi.UniCredit);
        var details = new AccountDetailsPage(Page);
        await details.GotoAsync(id);
        await details.AddCardButton.ClickAsync();
        await details.CardForm.FillAsync("Visa", "4821");

        await details.CardForm.SaveButton.DblClickAsync();

        await Expect(details.CardRows).ToHaveCountAsync(1);
        await Expect(details.CardForm.Form).ToHaveCountAsync(0);
        Assert.That(await Accounts.CardsOfAsync(id), Has.Count.EqualTo(1));
    }

    // ST: active -> archived -> active -> deleted (a card without expenses).
    [Test]
    [Property("TestCase", "TC-ACC-045")]
    public async Task A_card_can_be_archived_restored_and_deleted_from_the_page()
    {
        var id = await Accounts.AddBankAccountAsync("Tekući račun", AccountsApi.UniCredit);
        await Accounts.AddCardAsync(id, "Visa", "4821");
        var details = new AccountDetailsPage(Page);
        await details.GotoAsync(id);
        var row = details.CardRow("Visa · Debit · ****4821");

        await row.GetByTestId("archive-card").ClickAsync();
        await Expect(row.GetByTestId("card-archived")).ToBeVisibleAsync();

        await row.GetByTestId("restore-card").ClickAsync();
        await Expect(row.GetByTestId("card-archived")).ToHaveCountAsync(0);

        await row.GetByTestId("delete-card").ClickAsync();
        await details.Dialog.CancelButton.ClickAsync();
        await Expect(row).ToHaveCountAsync(1);

        await row.GetByTestId("delete-card").ClickAsync();
        await details.Dialog.ConfirmButton.ClickAsync();
        await Expect(details.CardsEmpty).ToHaveTextAsync("No cards yet.");
        Assert.That(await Accounts.CardsOfAsync(id), Is.Empty);
    }
}
