namespace ExpenseTracker.ApiTests.Accounts;

/// <summary>US-ACC-05: online accounts.</summary>
public sealed class OnlineAccountTests : AccountApiTestBase
{
    // TC-ACC-066: each provider of the list is stored and listed.
    [TestCase("PayPal")]
    [TestCase("AirCash")]
    [TestCase("Revolut")]
    [TestCase("Wise")]
    [TestCase("Skrill")]
    [TestCase("Payoneer")]
    public async Task Online_account_with_a_provider_from_the_list_is_stored(string provider)
    {
        var id = await AddOkAsync(Me, Online($"{provider} - EUR", provider));

        var stored = (await StoredAsync(id))!;
        Assert.That(stored.Type, Is.EqualTo("Online"));
        Assert.That(stored.Provider, Is.EqualTo(provider));
        Assert.That(stored.Number, Is.Null);
        Assert.That(await PropertiesAsync(await Me.Api.GetAsync("/api/accounts"), "id"), Does.Contain(id));
    }

    // TC-ACC-067: bank fields on an online account are rejected, not ignored.
    [Test]
    public async Task Online_account_with_bank_fields_is_rejected()
    {
        var cases = new (string Field, object Body)[]
        {
            ("number", new { type = "Online", name = UniqueName(), currency = "EUR", provider = "PayPal", number = UcIban }),
            ("country", new { type = "Online", name = UniqueName(), currency = "EUR", provider = "PayPal", country = "BA" }),
            ("bankName", new { type = "Online", name = UniqueName(), currency = "EUR", provider = "PayPal", bankName = "Moja banka" }),
        };

        foreach (var (field, body) in cases)
        {
            var response = await AddAsync(Me, body);

            Assert.That(response.Status, Is.EqualTo(400), field);
            Assert.That(await FieldErrorAsync(response, field), Is.EqualTo("This field is not used for online accounts."), field);
        }

        Assert.That(await CountAccountsAsync(Me), Is.EqualTo(0));
    }

    // US-ACC-05 notes: the provider field does not belong to a bank account.
    [Test]
    public async Task Bank_account_with_a_provider_is_rejected()
    {
        var response = await AddAsync(Me, new
        {
            type = "Bank", name = UniqueName(), currency = "BAM", number = UcDomestic, provider = "PayPal",
        });

        Assert.That(response.Status, Is.EqualTo(400));
        Assert.That(await FieldErrorAsync(response, "provider"), Is.EqualTo("This field is not used for bank accounts."));
        Assert.That(await CountAccountsAsync(Me), Is.EqualTo(0));
    }

    // TC-ACC-068 (API part): the provider is required.
    [TestCase("")]
    [TestCase("   ")]
    public async Task Online_account_without_a_provider_is_rejected(string provider)
    {
        var control = await AddAsync(Me, Online(UniqueName(), "PayPal"));
        var response = await AddAsync(Me, Online(UniqueName(), provider));

        Assert.That(control.Status, Is.EqualTo(201), "Control");
        Assert.That(response.Status, Is.EqualTo(400));
        Assert.That(await FieldErrorAsync(response, "provider"), Is.EqualTo("Provider is required."));
    }

    // TC-ACC-079 (API part), boundary value analysis on the provider length (50 and 51).
    [Test]
    public async Task Provider_is_limited_to_50_characters()
    {
        var fifty = await AddAsync(Me, Online(UniqueName(), new string('a', 50)));
        var fiftyOne = await AddAsync(Me, Online(UniqueName(), new string('b', 51)));

        Assert.That(fifty.Status, Is.EqualTo(201));
        Assert.That(fiftyOne.Status, Is.EqualTo(400));
        Assert.That(await FieldErrorAsync(fiftyOne, "provider"), Is.EqualTo("Provider can have at most 50 characters."));
    }

    // TC-ACC-069: the user's own provider stays private.
    [Test]
    public async Task Own_provider_is_not_offered_to_another_user()
    {
        var other = await NewUserAsync();
        var provider = $"Paysera {Guid.NewGuid():N}";
        await AddOkAsync(Me, Online(UniqueName(), provider));
        await AddOkAsync(Me, Online(UniqueName(), "PayPal"));

        var mine = await StringsAsync(await Me.Api.GetAsync("/api/accounts/providers"));
        var theirs = await StringsAsync(await other.Api.GetAsync("/api/accounts/providers"));

        Assert.That(mine, Does.Contain(provider), "Control: the owner is offered the provider.");
        Assert.That(mine, Does.Not.Contain("PayPal"), "The built-in providers are not the user's own.");
        Assert.That(theirs, Does.Not.Contain(provider));
    }

    // TC-ACC-070: the same rules and transitions as for bank accounts; no number fields.
    [Test]
    public async Task Online_account_follows_the_same_rules_as_a_bank_account()
    {
        var id = await AddOkAsync(Me, Online("AirCash - KM", "AirCash", "BAM"));

        var renamed = await ChangeAsync(Me, id, Online("AirCash - EUR", "AirCash", "EUR"));
        Assert.That(renamed.Status, Is.EqualTo(200));
        var stored = (await StoredAsync(id))!;
        Assert.That(stored.Name, Is.EqualTo("AirCash - EUR"));
        Assert.That(stored.Currency, Is.EqualTo("EUR"), "No expenses, so the currency can change.");

        Assert.That((await PostActionAsync(Me, id, "archive")).Status, Is.EqualTo(204));
        Assert.That((await PostActionAsync(Me, id, "archive")).Status, Is.EqualTo(204));
        Assert.That((await StoredAsync(id))!.IsArchived, Is.True);
        Assert.That((await PostActionAsync(Me, id, "restore")).Status, Is.EqualTo(204));
        Assert.That((await StoredAsync(id))!.IsArchived, Is.False);
        Assert.That((await Me.Api.DeleteAsync($"/api/accounts/{id}")).Status, Is.EqualTo(204));
        Assert.That(await StoredAsync(id), Is.Null);
    }

    // TC-ACC-071: the type cannot change after saving, in either direction.
    [Test]
    public async Task Account_type_cannot_be_changed()
    {
        var bank = await AddOkAsync(Me, Bank("Bank", UcDomestic));
        var online = await AddOkAsync(Me, Online("Online"));

        var bankToOnline = await ChangeAsync(Me, bank, Online("Bank"));
        var onlineToBank = await ChangeAsync(Me, online, Bank("Online", InDomestic));
        var control = await ChangeAsync(Me, bank, Bank("Bank renamed", UcDomestic));

        Assert.That(bankToOnline.Status, Is.EqualTo(400));
        Assert.That(await FieldErrorAsync(bankToOnline, "type"), Is.EqualTo("Account type cannot be changed."));
        Assert.That(onlineToBank.Status, Is.EqualTo(400));
        Assert.That(await FieldErrorAsync(onlineToBank, "type"), Is.EqualTo("Account type cannot be changed."));
        Assert.That((await StoredAsync(bank))!.Type, Is.EqualTo("Bank"));
        Assert.That((await StoredAsync(online))!.Type, Is.EqualTo("Online"));
        Assert.That(control.Status, Is.EqualTo(200));
    }

    // TC-ACC-082: a typed provider is one line of text.
    [TestCase("\n")]
    [TestCase("\t")]
    public async Task Line_break_or_tab_in_a_provider_is_rejected(string character)
    {
        var response = await AddAsync(Me, Online(UniqueName(), "My" + character + "wallet"));

        Assert.That(response.Status, Is.EqualTo(400));
        Assert.That(
            await FieldErrorAsync(response, "provider"), Is.EqualTo("Provider cannot contain line breaks or tabs."));
        Assert.That(await CountAccountsAsync(Me), Is.EqualTo(0));

        var control = await AddAsync(Me, Online(UniqueName(), "My wallet"));
        Assert.That(control.Status, Is.EqualTo(201), "Control");
    }
}
