namespace ExpenseTracker.ApiTests.Accounts;

/// <summary>US-ACC-03: add and change cards.</summary>
public sealed class CardTests : AccountApiTestBase
{
    private const string LastDigitsMessage = "Enter the last 4 digits of the card.";
    private const string NameRequiredMessage = "Card name is required.";
    private const string NameTooLongMessage = "Card name can have at most 50 characters.";

    // TC-ACC-035: a card is stored under its account with the defaults.
    [Test]
    public async Task Added_card_is_stored_under_the_account_with_default_type()
    {
        var account = await AddOkAsync(Me, Bank(UniqueName(), UcDomestic));
        var other = await AddOkAsync(Me, Bank(UniqueName(), InDomestic));

        var response = await AddCardAsync(Me, account, Card("Visa Debit", "4821"));

        Assert.That(response.Status, Is.EqualTo(201));
        var stored = (await StoredCardAsync(await IdAsync(response)))!;
        Assert.That(stored.AccountId.ToString(), Is.EqualTo(account));
        Assert.That(stored, Has.Property(nameof(StoredCard.Name)).EqualTo("Visa Debit")
            .And.Property(nameof(StoredCard.Last4)).EqualTo("4821")
            .And.Property(nameof(StoredCard.Type)).EqualTo("Debit")
            .And.Property(nameof(StoredCard.IsVirtual)).False
            .And.Property(nameof(StoredCard.IsArchived)).False);
        Assert.That(await CountCardsAsync(account), Is.EqualTo(1));
        Assert.That(await CountCardsAsync(other), Is.Zero);
    }

    // TC-ACC-036, boundary values and equivalence partitions: exactly 4 digits, spaces around are removed.
    [TestCase("4821", "4821")]
    [TestCase("0000", "0000")]
    [TestCase("0042", "0042")]
    [TestCase(" 4821 ", "4821")]
    public async Task Last_digits_that_are_four_digits_are_stored_as_they_are(string sent, string stored)
    {
        var account = await AddOkAsync(Me, Online(UniqueName()));

        var response = await AddCardAsync(Me, account, Card("Card", sent));

        Assert.That(response.Status, Is.EqualTo(201));
        Assert.That((await StoredCardAsync(await IdAsync(response)))!.Last4, Is.EqualTo(stored));
        Assert.That(await PropertyAsync(response, "last4"), Is.EqualTo(stored));
    }

    // TC-ACC-036 and TC-ACC-037: anything else is rejected, and a longer value is never cut to its first 4 digits.
    [TestCase("482")]
    [TestCase("48210")]
    [TestCase("48a1")]
    [TestCase("48 21")]
    [TestCase("")]
    [TestCase("4111111111111111")]
    [TestCase("4111 1111 1111 1111")]
    public async Task Last_digits_that_are_not_four_digits_are_rejected(string sent)
    {
        var account = await AddOkAsync(Me, Online(UniqueName()));

        var response = await AddCardAsync(Me, account, Card("Card", sent));

        Assert.That(response.Status, Is.EqualTo(400));
        Assert.That(await FieldErrorAsync(response, "last4"), Is.EqualTo(LastDigitsMessage));
        Assert.That(await CountCardsAsync(account), Is.Zero);
    }

    // TC-ACC-036: a missing value is rejected as well.
    [Test]
    public async Task Missing_last_digits_are_rejected()
    {
        var account = await AddOkAsync(Me, Online(UniqueName()));

        var response = await AddCardAsync(Me, account, new { name = "Card" });

        Assert.That(response.Status, Is.EqualTo(400));
        Assert.That(await FieldErrorAsync(response, "last4"), Is.EqualTo(LastDigitsMessage));
    }

    // TC-ACC-038, equivalence partitions: the four types are stored, no type means Debit, anything else is rejected.
    [TestCase("Debit", "Debit")]
    [TestCase("Credit", "Credit")]
    [TestCase("Charge", "Charge")]
    [TestCase("Prepaid", "Prepaid")]
    [TestCase(null, "Debit")]
    public async Task Card_type_is_stored_and_defaults_to_debit(string? sent, string stored)
    {
        var account = await AddOkAsync(Me, Bank(UniqueName(), UcDomestic));

        var response = await AddCardAsync(Me, account, Card("Card", "1234", sent));

        Assert.That(response.Status, Is.EqualTo(201));
        Assert.That((await StoredCardAsync(await IdAsync(response)))!.Type, Is.EqualTo(stored));
    }

    [TestCase("Gold")]
    [TestCase("credit")]
    [TestCase("")]
    public async Task Unknown_card_type_is_rejected(string sent)
    {
        var account = await AddOkAsync(Me, Bank(UniqueName(), UcDomestic));

        var response = await AddCardAsync(Me, account, Card("Card", "1234", sent));

        Assert.That(response.Status, Is.EqualTo(400));
        Assert.That(await FieldErrorAsync(response, "type"), Is.EqualTo("Card type must be Debit, Credit, Charge or Prepaid."));
        Assert.That(await CountCardsAsync(account), Is.Zero);
    }

    // TC-ACC-039: cards on an online account, virtual or physical.
    [Test]
    public async Task Virtual_and_physical_cards_can_be_added_to_an_online_account()
    {
        var account = await AddOkAsync(Me, Online("AirCash - KM", "AirCash", "BAM"));

        var virtualCard = await AddCardAsync(Me, account, Card("AirCash virtual", "1234", "Prepaid", isVirtual: true));
        var physical = await AddCardAsync(Me, account, Card("AirCash Mastercard", "5678"));

        Assert.That(virtualCard.Status, Is.EqualTo(201));
        Assert.That(physical.Status, Is.EqualTo(201));
        Assert.That((await StoredCardAsync(await IdAsync(virtualCard)))!, Has.Property(nameof(StoredCard.IsVirtual)).True
            .And.Property(nameof(StoredCard.Type)).EqualTo("Prepaid"));
        Assert.That((await StoredCardAsync(await IdAsync(physical)))!.IsVirtual, Is.False);

        var details = await GetAccountAsync(Me, account);
        Assert.That(await CardPropertiesAsync(details, "name"), Is.EquivalentTo(new[] { "AirCash virtual", "AirCash Mastercard" }));
        Assert.That(await CardPropertiesAsync(details, "isVirtual"), Is.EquivalentTo(new[] { "True", "False" }));
    }

    // TC-ACC-040: a card belongs to one account; moving it is rejected, and the same digits on another account is a new card.
    [Test]
    public async Task Card_cannot_be_moved_to_another_account()
    {
        var uc = await AddOkAsync(Me, Bank("UC", UcDomestic));
        var inAccount = await AddOkAsync(Me, Bank("IN", InDomestic));
        var card = await AddCardOkAsync(Me, uc, Card("Visa", "4821"));

        var move = await ChangeCardAsync(Me, card, Card("Visa", "4821", "Debit", accountId: inAccount));
        var sameAccount = await ChangeCardAsync(Me, card, Card("Visa", "4821", "Debit", accountId: uc));
        var second = await AddCardAsync(Me, inAccount, Card("Visa", "4821"));

        Assert.That(move.Status, Is.EqualTo(400));
        Assert.That(await FieldErrorAsync(move, "accountId"), Is.EqualTo("A card cannot be moved to another account."));
        Assert.That(sameAccount.Status, Is.EqualTo(200), "Control: the card's own account is not a move.");
        Assert.That((await StoredCardAsync(card))!.AccountId.ToString(), Is.EqualTo(uc));
        Assert.That(second.Status, Is.EqualTo(201));
        Assert.That(await IdAsync(second), Is.Not.EqualTo(card));
        Assert.That((await StoredCardAsync(await IdAsync(second)))!.AccountId.ToString(), Is.EqualTo(inAccount));
    }

    // TC-ACC-041, boundary values: the name is trimmed, 1 and 50 characters are fine, empty and 51 are not.
    [TestCase("S")]
    [TestCase("Shop & Fun Sparkasse")]
    [TestCase("  Padded  ")]
    public async Task Card_name_within_the_limits_is_accepted_and_trimmed(string name)
    {
        var account = await AddOkAsync(Me, Online(UniqueName()));

        var response = await AddCardAsync(Me, account, Card(name, "1234"));

        Assert.That(response.Status, Is.EqualTo(201));
        Assert.That((await StoredCardAsync(await IdAsync(response)))!.Name, Is.EqualTo(name.Trim()));
    }

    [Test]
    public async Task Card_name_of_fifty_characters_is_accepted_and_fifty_one_is_not()
    {
        var account = await AddOkAsync(Me, Online(UniqueName()));

        var fifty = await AddCardAsync(Me, account, Card(new string('a', 50), "1234"));
        var fiftyOne = await AddCardAsync(Me, account, Card(new string('b', 51), "1234"));
        var paddedFifty = await AddCardAsync(Me, account, Card("  " + new string('c', 50) + "  ", "1234"));

        Assert.That(fifty.Status, Is.EqualTo(201));
        Assert.That(fiftyOne.Status, Is.EqualTo(400));
        Assert.That(await FieldErrorAsync(fiftyOne, "name"), Is.EqualTo(NameTooLongMessage));
        Assert.That(paddedFifty.Status, Is.EqualTo(201), "Spaces around the name do not count.");
        Assert.That(await CountCardsAsync(account), Is.EqualTo(2));
    }

    [TestCase("")]
    [TestCase("   ")]
    public async Task Empty_card_name_is_rejected(string name)
    {
        var account = await AddOkAsync(Me, Online(UniqueName()));

        var response = await AddCardAsync(Me, account, Card(name, "1234"));

        Assert.That(response.Status, Is.EqualTo(400));
        Assert.That(await FieldErrorAsync(response, "name"), Is.EqualTo(NameRequiredMessage));
    }

    // TC-ACC-044: every field can be changed; invalid values leave the card as it was.
    [Test]
    public async Task Card_can_be_edited_and_invalid_values_leave_it_unchanged()
    {
        var account = await AddOkAsync(Me, Bank(UniqueName(), UcDomestic));
        var card = await AddCardOkAsync(Me, account, Card("Visa", "1234"));

        var changed = await ChangeCardAsync(Me, card, Card("Visa Gold", "5678", "Credit", isVirtual: true));
        var afterChange = await StoredCardAsync(card);
        var emptyName = await ChangeCardAsync(Me, card, Card("", "5678", "Credit", isVirtual: true));
        var shortDigits = await ChangeCardAsync(Me, card, Card("Visa Gold", "567", "Credit", isVirtual: true));

        Assert.That(changed.Status, Is.EqualTo(200));
        Assert.That(afterChange, Is.EqualTo(new StoredCard(Guid.Parse(card), Guid.Parse(account), "Visa Gold", "5678", "Credit", true, false)));
        Assert.That(emptyName.Status, Is.EqualTo(400));
        Assert.That(await FieldErrorAsync(emptyName, "name"), Is.EqualTo(NameRequiredMessage));
        Assert.That(shortDigits.Status, Is.EqualTo(400));
        Assert.That(await FieldErrorAsync(shortDigits, "last4"), Is.EqualTo(LastDigitsMessage));
        Assert.That(await StoredCardAsync(card), Is.EqualTo(afterChange));
    }

    // US-ACC-03/AC4 is about adding: a change without a type is rejected, and the card keeps its type.
    [Test]
    public async Task Changing_a_card_without_a_type_is_rejected_and_keeps_the_type()
    {
        var account = await AddOkAsync(Me, Bank(UniqueName(), UcDomestic));
        var card = await AddCardOkAsync(Me, account, Card("Visa", "1234", "Credit"));
        var before = await StoredCardAsync(card);

        var response = await ChangeCardAsync(Me, card, Card("Visa Gold", "5678"));

        Assert.That(response.Status, Is.EqualTo(400));
        Assert.That(await FieldErrorAsync(response, "type"), Is.EqualTo("Card type must be Debit, Credit, Charge or Prepaid."));
        Assert.That(await StoredCardAsync(card), Is.EqualTo(before));
    }

    // A card can be added to an archived account (no AC forbids it); it is not offered for new expenses.
    [Test]
    public async Task Card_can_be_added_to_an_archived_account()
    {
        var account = await AddOkAsync(Me, Bank(UniqueName(), UcDomestic));
        await PostActionAsync(Me, account, "archive");

        var response = await AddCardAsync(Me, account, Card("Visa", "4821"));

        Assert.That(response.Status, Is.EqualTo(201));
        Assert.That(await CountCardsAsync(account), Is.EqualTo(1));
    }

    // US-ACC-03/AC10 is a question of the form only: the API accepts a second card with the same digits.
    [Test]
    public async Task Two_cards_with_the_same_last_digits_are_allowed()
    {
        var account = await AddOkAsync(Me, Bank(UniqueName(), UcDomestic));

        await AddCardOkAsync(Me, account, Card("Visa", "4821"));
        await AddCardOkAsync(Me, account, Card("Visa", "4821"));

        Assert.That(await CountCardsAsync(account), Is.EqualTo(2));
    }

    // TC-ACC-034 (API part, US-ACC-03/AC5): the account details list its own cards with type and digits only.
    [Test]
    public async Task Account_details_list_only_the_cards_of_that_account()
    {
        var uc = await AddOkAsync(Me, Bank("UC", UcDomestic));
        var inAccount = await AddOkAsync(Me, Bank("IN", InDomestic));
        await AddCardOkAsync(Me, uc, Card("Shop & Fun Sparkasse", "4821", "Credit"));
        await AddCardOkAsync(Me, uc, Card("Visa", "1234"));
        await AddCardOkAsync(Me, inAccount, Card("Maestro", "9999"));

        var details = await GetAccountAsync(Me, uc);
        var text = await details.TextAsync();

        Assert.That(await CardPropertiesAsync(details, "name"), Is.EquivalentTo(new[] { "Shop & Fun Sparkasse", "Visa" }));
        Assert.That(await CardPropertiesAsync(details, "last4"), Is.EquivalentTo(new[] { "4821", "1234" }));
        Assert.That(await CardPropertiesAsync(details, "type"), Is.EquivalentTo(new[] { "Credit", "Debit" }));
        Assert.That(text, Does.Not.Contain("9999"));
    }

    // TC-ACC-082: a card name is one line of text.
    [TestCase("\n")]
    [TestCase("\t")]
    public async Task Line_break_or_tab_in_a_card_name_is_rejected(string character)
    {
        var account = await AddOkAsync(Me, Online(UniqueName()));

        var response = await AddCardAsync(Me, account, Card("Visa" + character + "Debit", "1234"));

        Assert.That(response.Status, Is.EqualTo(400));
        Assert.That(
            await FieldErrorAsync(response, "name"), Is.EqualTo("Card name cannot contain line breaks or tabs."));
        Assert.That(await CountCardsAsync(account), Is.EqualTo(0));

        var control = await AddCardAsync(Me, account, Card("Visa Debit", "1234"));
        Assert.That(control.Status, Is.EqualTo(201), "Control");
    }
}
