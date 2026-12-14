namespace ExpenseTracker.ApiTests.Accounts;

/// <summary>US-ACC-01: adding bank accounts through the API.</summary>
public sealed class AddBankAccountTests : AccountApiTestBase
{
    // Expected messages are copied from the acceptance criteria and notes, not taken from the production code.
    private const string CheckDigitsMessage = "Account number is not valid (check digits do not match).";
    private const string BiHFormatMessage = "Account number format is not valid for Bosnia and Herzegovina.";
    private const string DuplicateNumberMessage = "You already have an account with this number.";
    private const string NumberRequiredMessage = "Account number is required.";
    private const string UnsupportedCurrencyMessage = "Currency is not supported.";

    // TC-ACC-002: exactly one row, stored as an IBAN, with the country, the bank and the currency code.
    [Test]
    public async Task Adding_an_account_stores_exactly_one_row()
    {
        var response = await AddAsync(Me, Bank("Tekući račun", "ba39 3380 0012 3456 7863"));

        Assert.That(response.Status, Is.EqualTo(201));
        var stored = await StoredAsync(await IdAsync(response));
        Assert.That(stored, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(stored!.Number, Is.EqualTo(UcIban));
            Assert.That(stored.Country, Is.EqualTo("BA"));
            Assert.That(stored.BankCode, Is.EqualTo("338"));
            Assert.That(stored.BankName, Is.EqualTo("UniCredit Bank"));
            Assert.That(stored.Currency, Is.EqualTo("BAM"));
        });
        Assert.That(await CountAccountsAsync(Me), Is.EqualTo(1));
    }

    // TC-ACC-009 (API and database part), equivalence partitioning: every form of one number is stored the same way.
    [TestCase("ba39 3380 0012 3456 7863")]
    [TestCase("BA39-3380-0012-3456-7863")]
    [TestCase("338-000-12345678-63")]
    [TestCase("338 000 12345678 63")]
    [TestCase("BA39  3380--0012 3456 7863")]
    [TestCase("BA39\t3380 0012\t3456 7863")]
    [TestCase("  BA393380001234567863  ")]
    public async Task Number_is_stored_without_separators_and_in_upper_case(string number)
    {
        var id = await AddOkAsync(Me, Bank(UniqueName(), number));

        Assert.That((await StoredAsync(id))!.Number, Is.EqualTo(UcIban));
    }

    // TC-ACC-010 (API part): a forbidden character is rejected and nothing is stored.
    [Test]
    public async Task Number_with_a_forbidden_character_is_rejected()
    {
        var response = await AddAsync(Me, Bank(UniqueName(), "338/000/12345678/63"));

        Assert.That(response.Status, Is.EqualTo(400));
        Assert.That(await FieldErrorAsync(response, "number"), Is.EqualTo(BiHFormatMessage));
        Assert.That(await CountAccountsAsync(Me), Is.EqualTo(0));
    }

    // TC-ACC-011: the rules of Core are wired into the API, one value per rule, with a control.
    [Test]
    public async Task Validation_rules_are_wired_into_the_API()
    {
        Assert.That((await AddAsync(Me, Bank(UniqueName(), UcDomestic))).Status, Is.EqualTo(201), "Control");

        var cases = new (string Number, string Message)[]
        {
            ("BA393380001234567864", CheckDigitsMessage),
            ("BA39338000123456786", "IBAN has the wrong length for Bosnia and Herzegovina."),
            ("XX89370400440532013000", "Unknown IBAN country code."),
            ("338/000/12345678/63", BiHFormatMessage),
            ("", NumberRequiredMessage),
        };

        foreach (var (number, message) in cases)
        {
            var response = await AddAsync(Me, Bank(UniqueName(), number));

            Assert.That(response.Status, Is.EqualTo(400), number);
            Assert.That(await FieldErrorAsync(response, "number"), Is.EqualTo(message), number);
        }

        Assert.That(await CountAccountsAsync(Me), Is.EqualTo(1), "Only the control is stored.");
    }

    // TC-ACC-013: the country sent must match the number.
    [Test]
    public async Task Country_sent_to_the_API_must_match_the_number()
    {
        var control = await AddAsync(Me, Bank(UniqueName(), GermanIban, country: "DE"));
        Assert.That(control.Status, Is.EqualTo(201), "Control");
        Assert.That((await StoredAsync(await IdAsync(control)))!.Country, Is.EqualTo("DE"));

        var wrongCountry = await AddAsync(Me, Bank(UniqueName(), BritishIban, country: "BA"));
        var domesticForGermany = await AddAsync(Me, Bank(UniqueName(), UcDomestic, country: "DE"));

        Assert.That(wrongCountry.Status, Is.EqualTo(400));
        Assert.That(await FieldErrorAsync(wrongCountry, "country"), Is.EqualTo("Country does not match the account number."));
        Assert.That(domesticForGermany.Status, Is.EqualTo(400));
        Assert.That(
            await FieldErrorAsync(domesticForGermany, "number"),
            Is.EqualTo("Account number format is not valid for Germany."));
        Assert.That(await CountAccountsAsync(Me), Is.EqualTo(1), "Only the control is stored.");
    }

    // TC-ACC-014: the same number in the same currency, in any form, is a duplicate.
    [Test]
    public async Task Same_number_in_the_same_currency_is_rejected_in_every_form()
    {
        await AddOkAsync(Me, Bank(UniqueName(), UcDomestic));

        foreach (var number in new[] { UcDomestic, UcIban, "ba39 3380 0012 3456 7863" })
        {
            var response = await AddAsync(Me, Bank(UniqueName(), number));

            Assert.That(response.Status, Is.EqualTo(409), number);
            Assert.That(await FieldErrorAsync(response, "number"), Is.EqualTo(DuplicateNumberMessage), number);
        }

        Assert.That(await CountAccountsAsync(Me), Is.EqualTo(1));
    }

    // TC-ACC-015: one number can hold several currencies, one account for each.
    [Test]
    public async Task Same_number_in_another_currency_is_a_separate_account()
    {
        var km = await AddAsync(Me, Bank("Sparkasse - KM", SpDomestic, "BAM"));
        var cad = await AddAsync(Me, Bank("Sparkasse - CAD", SpDomestic, "CAD"));
        var cadAgain = await AddAsync(Me, Bank(UniqueName(), SpDomestic, "CAD"));

        Assert.Multiple(() =>
        {
            Assert.That(km.Status, Is.EqualTo(201));
            Assert.That(cad.Status, Is.EqualTo(201));
            Assert.That(cadAgain.Status, Is.EqualTo(409));
        });
        Assert.That(await FieldErrorAsync(cadAgain, "number"), Is.EqualTo(DuplicateNumberMessage));
        Assert.That(await CountAccountsAsync(Me), Is.EqualTo(2));
    }

    // TC-ACC-016: the duplicate check is per user.
    [Test]
    public async Task Two_users_can_add_the_same_number()
    {
        var other = await NewUserAsync();

        var mine = await AddAsync(Me, Bank(UniqueName(), UcDomestic));
        var theirs = await AddAsync(other, Bank(UniqueName(), UcDomestic));

        Assert.That(mine.Status, Is.EqualTo(201));
        Assert.That(theirs.Status, Is.EqualTo(201));
    }

    // TC-ACC-017: an archived account still blocks its number.
    [Test]
    public async Task Number_of_an_archived_account_is_still_a_duplicate()
    {
        var id = await AddOkAsync(Me, Bank(UniqueName(), UcDomestic));
        Assert.That((await PostActionAsync(Me, id, "archive")).Status, Is.EqualTo(204));

        var again = await AddAsync(Me, Bank(UniqueName(), UcDomestic));

        Assert.That(again.Status, Is.EqualTo(409));
        Assert.That(await FieldErrorAsync(again, "number"), Is.EqualTo(DuplicateNumberMessage));
        Assert.That((await StoredAsync(id))!.IsArchived, Is.True, "The archived account is unchanged.");
    }

    // TC-ACC-019 (API part), boundary value analysis on the name length (50 and 51).
    [Test]
    public async Task Account_name_is_limited_to_50_characters()
    {
        var fifty = await AddAsync(Me, Bank(new string('a', 50), UcDomestic));
        var fiftyOne = await AddAsync(Me, Bank(new string('b', 51), InDomestic));

        Assert.That(fifty.Status, Is.EqualTo(201));
        Assert.That(fiftyOne.Status, Is.EqualTo(400));
        Assert.That(await FieldErrorAsync(fiftyOne, "name"), Is.EqualTo("Name can have at most 50 characters."));
    }

    // TC-ACC-019: an empty name.
    [Test]
    public async Task Empty_account_name_is_rejected()
    {
        var response = await AddAsync(Me, Bank("   ", UcDomestic));

        Assert.That(response.Status, Is.EqualTo(400));
        Assert.That(await FieldErrorAsync(response, "name"), Is.EqualTo("Name is required."));
    }

    // TC-ACC-020: names are unique per user, without case and surrounding spaces, also for archived accounts.
    [Test]
    public async Task Account_name_is_unique_per_user()
    {
        var other = await NewUserAsync();
        var id = await AddOkAsync(Me, Online("PayPal - EUR"));

        var otherCase = await AddAsync(Me, Online("paypal - eur "));
        Assert.That((await PostActionAsync(Me, id, "archive")).Status, Is.EqualTo(204));
        var whileArchived = await AddAsync(Me, Online("PayPal - EUR"));
        var control = await AddAsync(Me, Online("PayPal - USD", currency: "USD"));
        var otherUser = await AddAsync(other, Online("PayPal - EUR"));

        Assert.Multiple(() =>
        {
            Assert.That(otherCase.Status, Is.EqualTo(409));
            Assert.That(whileArchived.Status, Is.EqualTo(409));
            Assert.That(control.Status, Is.EqualTo(201));
            Assert.That(otherUser.Status, Is.EqualTo(201));
        });
        Assert.That(await FieldErrorAsync(otherCase, "name"), Is.EqualTo("You already have an account with this name."));
    }

    // TC-ACC-022 (API part): a bank account needs a number.
    [TestCase("")]
    [TestCase("   ")]
    [TestCase("- -")]
    public async Task Bank_account_without_a_number_is_rejected(string number)
    {
        var response = await AddAsync(Me, Bank(UniqueName(), number));

        Assert.That(response.Status, Is.EqualTo(400));
        Assert.That(await FieldErrorAsync(response, "number"), Is.EqualTo(NumberRequiredMessage));
    }

    // TC-ACC-023 (API part): the four ISO codes are stored; anything else is rejected.
    [TestCase("BAM")]
    [TestCase("EUR")]
    [TestCase("USD")]
    [TestCase("CAD")]
    public async Task Supported_currency_code_is_stored(string currency)
    {
        var id = await AddOkAsync(Me, Bank(UniqueName(), UcDomestic, currency));

        Assert.That((await StoredAsync(id))!.Currency, Is.EqualTo(currency));
    }

    [TestCase("KM")]
    [TestCase("GBP")]
    [TestCase("eur")]
    [TestCase(" EUR")]
    [TestCase(null)]
    public async Task Other_currency_is_rejected(string? currency)
    {
        var response = await AddAsync(Me, new { type = "Bank", name = UniqueName(), currency, number = UcDomestic });

        Assert.That(response.Status, Is.EqualTo(400));
        Assert.That(await FieldErrorAsync(response, "currency"), Is.EqualTo(UnsupportedCurrencyMessage));
    }

    // US-ACC-01 notes: the type is required.
    [TestCase("Savings")]
    [TestCase("bank")]
    [TestCase(null)]
    public async Task Unknown_account_type_is_rejected(string? type)
    {
        var response = await AddAsync(Me, new { type, name = UniqueName(), currency = "BAM", number = UcDomestic });

        Assert.That(response.Status, Is.EqualTo(400));
        Assert.That(await FieldErrorAsync(response, "type"), Is.EqualTo("Account type must be Bank or Online."));
    }

    // TC-ACC-082: the account name and the typed bank name are one line of text.
    [TestCase("\n")]
    [TestCase("\t")]
    public async Task Line_break_or_tab_in_a_name_or_bank_name_is_rejected(string character)
    {
        const string foreignIban = "DE89370400440532013000";

        var name = await AddAsync(Me, Bank("My" + character + "money", UcDomestic));
        var bankName = await AddAsync(Me, Bank(UniqueName(), foreignIban, "EUR", bankName: "My" + character + "bank"));

        Assert.That(name.Status, Is.EqualTo(400));
        Assert.That(await FieldErrorAsync(name, "name"), Is.EqualTo("Name cannot contain line breaks or tabs."));
        Assert.That(bankName.Status, Is.EqualTo(400));
        Assert.That(
            await FieldErrorAsync(bankName, "bankName"), Is.EqualTo("Bank name cannot contain line breaks or tabs."));
        Assert.That(await CountAccountsAsync(Me), Is.EqualTo(0));

        var control = await AddAsync(Me, Bank("My money", foreignIban, "EUR", bankName: "My bank"));
        Assert.That(control.Status, Is.EqualTo(201), "Control");
    }

    // TC-ACC-082: an invisible character would get around the duplicate check.
    [Test]
    public async Task Invisible_character_in_a_name_is_rejected()
    {
        var name = UniqueName();
        Assert.That((await AddAsync(Me, Bank(name, UcDomestic))).Status, Is.EqualTo(201), "Control");

        var response = await AddAsync(Me, Bank(name.Insert(2, "\u200B"), UcDomestic, "EUR"));

        Assert.That(response.Status, Is.EqualTo(400));
        Assert.That(await FieldErrorAsync(response, "name"), Is.EqualTo("Name cannot contain invisible characters."));
        Assert.That(await CountAccountsAsync(Me), Is.EqualTo(1));
    }
}
