namespace ExpenseTracker.ApiTests.Accounts;

/// <summary>US-ACC-02: the bank is recognized from the number, or typed by the user.</summary>
public sealed class BankRecognitionTests : AccountApiTestBase
{
    // TC-ACC-029 (API part): the name of a recognized bank cannot be set by the client.
    [Test]
    public async Task Bank_name_cannot_be_sent_for_a_recognized_bank()
    {
        var response = await AddAsync(Me, Bank(UniqueName(), UcDomestic, bankName: "Moja banka"));

        Assert.That(response.Status, Is.EqualTo(400));
        Assert.That(
            await FieldErrorAsync(response, "bankName"),
            Is.EqualTo("Bank name is set automatically for this account number."));
        Assert.That(await CountAccountsAsync(Me), Is.EqualTo(0));
    }

    // TC-ACC-030 (API part): an unknown code is accepted and the typed name is stored; the control is recognized.
    [Test]
    public async Task Unknown_bank_code_is_saved_with_the_typed_name()
    {
        var control = await AddOkAsync(Me, Bank(UniqueName(), UcDomestic));
        var unknown = await AddOkAsync(Me, Bank(UniqueName(), UnkDomestic, bankName: "Moja banka"));

        Assert.That((await StoredAsync(control))!.BankCode, Is.EqualTo("338"));
        var stored = (await StoredAsync(unknown))!;
        Assert.That(stored.BankCode, Is.Null);
        Assert.That(stored.BankName, Is.EqualTo("Moja banka"));
    }

    // TC-ACC-031: the bank is recognized only for BiH numbers.
    [Test]
    public async Task Bank_is_not_recognized_for_a_foreign_number()
    {
        var german = await AddOkAsync(Me, Bank(UniqueName(), GermanIban, bankName: "Commerzbank"));
        var lookalike = await AddOkAsync(Me, Bank(UniqueName(), "DE78338000000123456789"));

        var germanStored = (await StoredAsync(german))!;
        Assert.That(germanStored.BankCode, Is.Null);
        Assert.That(germanStored.BankName, Is.EqualTo("Commerzbank"));
        var lookalikeStored = (await StoredAsync(lookalike))!;
        Assert.That(lookalikeStored.BankCode, Is.Null, "338 in a German number is not UniCredit.");
        Assert.That(lookalikeStored.BankName, Is.Null);
    }

    // TC-ACC-032: the user's own bank name is offered again, once, and a catalog name is not offered as the user's own.
    [Test]
    public async Task Own_bank_name_is_offered_once_and_catalog_names_are_not()
    {
        var name = $"Moja banka {Guid.NewGuid():N}";
        await AddOkAsync(Me, Bank(UniqueName(), UnkDomestic, bankName: name));
        await AddOkAsync(Me, Bank(UniqueName(), BritishIban, bankName: name.ToUpperInvariant() + " "));
        await AddOkAsync(Me, Bank(UniqueName(), GermanIban, bankName: "UniCredit Bank"));

        var offered = await StringsAsync(await Me.Api.GetAsync("/api/accounts/banks"));

        Assert.That(offered, Has.Exactly(1).EqualTo(name).IgnoreCase);
        Assert.That(offered, Does.Not.Contain("UniCredit Bank"));
    }

    // TC-ACC-033: the user's own bank name stays private, and the catalog does not get it.
    [Test]
    public async Task Own_bank_name_is_not_offered_to_another_user()
    {
        var other = await NewUserAsync();
        var name = $"Moja banka {Guid.NewGuid():N}";
        await AddOkAsync(Me, Bank(UniqueName(), UnkDomestic, bankName: name));

        var mine = await StringsAsync(await Me.Api.GetAsync("/api/accounts/banks"));
        var theirs = await StringsAsync(await other.Api.GetAsync("/api/accounts/banks"));
        var catalog = await PropertiesAsync(await other.Api.GetAsync("/api/banks?country=BA"), "name");

        Assert.That(mine, Does.Contain(name), "Control: the owner is offered the name.");
        Assert.That(theirs, Does.Not.Contain(name));
        Assert.That(catalog, Does.Not.Contain(name));
    }

    // US-ACC-02 notes: the catalog endpoint lists the banks of a country.
    [Test]
    public async Task Catalog_lists_the_banks_of_a_country()
    {
        var bih = await Me.Api.GetAsync("/api/banks?country=BA");
        var germany = await Me.Api.GetAsync("/api/banks?country=DE");

        Assert.That(bih.Status, Is.EqualTo(200));
        Assert.That(await PropertiesAsync(bih, "code"), Does.Contain("338"));
        Assert.That(await PropertiesAsync(germany, "code"), Is.Empty);
    }

    // TC-ACC-078 (API part), boundary value analysis on the typed bank name length (100 and 101).
    [Test]
    public async Task Typed_bank_name_is_limited_to_100_characters()
    {
        var hundred = await AddAsync(Me, Bank(UniqueName(), GermanIban, bankName: new string('a', 100)));
        var hundredOne = await AddAsync(Me, Bank(UniqueName(), BritishIban, bankName: new string('b', 101)));

        Assert.That(hundred.Status, Is.EqualTo(201));
        Assert.That(hundredOne.Status, Is.EqualTo(400));
        Assert.That(await FieldErrorAsync(hundredOne, "bankName"), Is.EqualTo("Bank name can have at most 100 characters."));
    }
}
