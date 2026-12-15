namespace ExpenseTracker.ApiTests.Accounts;

/// <summary>US-ACC-04: view, change, archive and delete accounts.</summary>
public sealed class ManageAccountTests : AccountApiTestBase
{
    private const string CheckDigitsMessage = "Account number is not valid (check digits do not match).";
    private const string BiHFormatMessage = "Account number format is not valid for Bosnia and Herzegovina.";
    private const string DuplicateNumberMessage = "You already have an account with this number.";
    private const string DuplicateNameMessage = "You already have an account with this name.";

    // TC-ACC-049 (API part): the list has only the last 4 digits; the details have the full number (control).
    [Test]
    public async Task List_masks_the_number_and_details_show_it()
    {
        var uc = await AddOkAsync(Me, Bank(UniqueName(), UcDomestic));
        await AddOkAsync(Me, Bank(UniqueName(), GermanIban));

        var list = await Me.Api.GetAsync("/api/accounts");
        var text = await list.TextAsync();

        Assert.That(list.Status, Is.EqualTo(200));
        Assert.That(await PropertiesAsync(list, "numberLast4"), Is.EquivalentTo(new[] { "7863", "3000" }));
        Assert.That(text, Does.Not.Contain(UcIban).And.Not.Contain(UcDomestic).And.Not.Contain(GermanIban));
        Assert.That(await PropertyAsync(await GetAccountAsync(Me, uc), "number"), Is.EqualTo(UcIban));
    }

    // TC-ACC-051 (API part, the part without expenses): after a rename the list and the details
    // show the new name, and nothing else about the account changes.
    [Test]
    public async Task Renamed_account_shows_the_new_name_and_keeps_its_other_data()
    {
        var id = await AddOkAsync(Me, Bank("Tekući račun", UcDomestic));
        var before = await StoredAsync(id);

        var response = await ChangeAsync(Me, id, Bank("Plata", UcDomestic));
        var list = await Me.Api.GetAsync("/api/accounts");

        Assert.That(response.Status, Is.EqualTo(200));
        Assert.That(await PropertyAsync(response, "name"), Is.EqualTo("Plata"));
        Assert.That(await PropertyAsync(await GetAccountAsync(Me, id), "name"), Is.EqualTo("Plata"));
        Assert.That(await PropertiesAsync(list, "name"), Does.Contain("Plata").And.Not.Contain("Tekući račun"));
        Assert.That(await StoredAsync(id), Is.EqualTo(before! with { Name = "Plata" }));
    }

    // TC-ACC-052: a name of another account is a duplicate; the account's own name in another case is not.
    [Test]
    public async Task Rename_to_the_name_of_another_account_is_rejected()
    {
        await AddOkAsync(Me, Bank("Plata", UcDomestic));
        var id = await AddOkAsync(Me, Bank("Štednja", InDomestic));

        var duplicate = await ChangeAsync(Me, id, Bank("plata", InDomestic));
        var ownNameInOtherCase = await ChangeAsync(Me, id, Bank("štednja", InDomestic));
        var newName = await ChangeAsync(Me, id, Bank("Štednja 2", InDomestic));

        Assert.That(duplicate.Status, Is.EqualTo(409));
        Assert.That(await FieldErrorAsync(duplicate, "name"), Is.EqualTo(DuplicateNameMessage));
        Assert.That(ownNameInOtherCase.Status, Is.EqualTo(200));
        Assert.That(newName.Status, Is.EqualTo(200));
        Assert.That((await StoredAsync(id))!.Name, Is.EqualTo("Štednja 2"));
    }

    // TC-ACC-054: a changed number is checked like a new one.
    [Test]
    public async Task Changed_number_is_validated_like_a_new_one()
    {
        var uc = await AddOkAsync(Me, Bank("UC", UcDomestic));
        await AddOkAsync(Me, Bank("IN", InDomestic));
        await AddOkAsync(Me, Bank("SP", SpDomestic, "CAD"));

        var invalid = new (string Number, int Status, string Message)[]
        {
            ("BA393380001234567864", 400, CheckDigitsMessage),
            ("XX89370400440532013000", 400, "Unknown IBAN country code."),
            ("338/000/12345678/63", 400, BiHFormatMessage),
            ("", 400, "Account number is required."),
            (InDomestic, 409, DuplicateNumberMessage),
        };

        foreach (var (number, status, message) in invalid)
        {
            var response = await ChangeAsync(Me, uc, Bank("UC", number));

            Assert.That(response.Status, Is.EqualTo(status), number);
            Assert.That(await FieldErrorAsync(response, "number"), Is.EqualTo(message), number);
            Assert.That((await StoredAsync(uc))!.Number, Is.EqualTo(UcIban), $"{number}: nothing changes");
        }

        var ownNumberInOtherForm = await ChangeAsync(Me, uc, Bank("UC", UcIban));
        var numberOfOtherCurrency = await ChangeAsync(Me, uc, Bank("UC", SpDomestic));

        Assert.That(ownNumberInOtherForm.Status, Is.EqualTo(200));
        Assert.That(numberOfOtherCurrency.Status, Is.EqualTo(200), "The currency of the other account is different.");
    }

    // TC-ACC-055 (API part): the bank is recognized again from the new number.
    [Test]
    public async Task Bank_is_recognized_again_after_the_number_changes()
    {
        var id = await AddOkAsync(Me, Bank("UC", UcDomestic));

        var toIntesa = await ChangeAsync(Me, id, Bank("UC", InDomestic));
        Assert.That(await PropertyAsync(toIntesa, "bankName"), Is.EqualTo("Intesa Sanpaolo Banka"));

        var toUnknown = await ChangeAsync(Me, id, Bank("UC", UnkDomestic));
        Assert.That(await PropertyAsync(toUnknown, "bankName"), Is.Null);
        Assert.That(await PropertyAsync(toUnknown, "bankCode"), Is.Null);

        var toGermany = await ChangeAsync(Me, id, Bank("UC", GermanIban, bankName: "Commerzbank"));
        Assert.That(await PropertyAsync(toGermany, "country"), Is.EqualTo("DE"));
        Assert.That(await PropertyAsync(toGermany, "bankName"), Is.EqualTo("Commerzbank"));
    }

    // TC-ACC-058: the account life cycle (active, archived, deleted).
    [Test]
    public async Task Account_life_cycle_follows_the_state_transitions()
    {
        var first = await AddOkAsync(Me, Bank(UniqueName(), UcDomestic));
        var second = await AddOkAsync(Me, Bank(UniqueName(), InDomestic));

        Assert.That((await PostActionAsync(Me, first, "archive")).Status, Is.EqualTo(204));
        Assert.That((await StoredAsync(first))!.IsArchived, Is.True);
        Assert.That((await PostActionAsync(Me, first, "archive")).Status, Is.EqualTo(204), "Archiving twice changes nothing.");
        Assert.That((await StoredAsync(first))!.IsArchived, Is.True);
        Assert.That((await PostActionAsync(Me, first, "restore")).Status, Is.EqualTo(204));
        Assert.That((await StoredAsync(first))!.IsArchived, Is.False);
        Assert.That((await PostActionAsync(Me, first, "restore")).Status, Is.EqualTo(204), "Restoring an active account changes nothing.");

        Assert.That((await Me.Api.DeleteAsync($"/api/accounts/{first}")).Status, Is.EqualTo(204), "Delete from active.");
        Assert.That((await PostActionAsync(Me, second, "archive")).Status, Is.EqualTo(204));
        Assert.That((await Me.Api.DeleteAsync($"/api/accounts/{second}")).Status, Is.EqualTo(204), "Delete from archived.");

        Assert.That(await StoredAsync(first), Is.Null);
        Assert.That(await StoredAsync(second), Is.Null);
        Assert.That((await GetAccountAsync(Me, first)).Status, Is.EqualTo(404));
        Assert.That((await PostActionAsync(Me, first, "archive")).Status, Is.EqualTo(404));
        Assert.That((await PostActionAsync(Me, first, "restore")).Status, Is.EqualTo(404));
        Assert.That((await Me.Api.DeleteAsync($"/api/accounts/{first}")).Status, Is.EqualTo(404));
    }

    // TC-ACC-059 (API part): an archived account is not offered for new expenses; the list shows it when asked.
    [Test]
    public async Task Archived_account_is_not_in_the_default_list_until_it_is_restored()
    {
        var active = await AddOkAsync(Me, Bank(UniqueName("Active"), UcDomestic));
        var archived = await AddOkAsync(Me, Bank(UniqueName("Archived"), InDomestic));
        await PostActionAsync(Me, archived, "archive");

        Assert.That(await PropertiesAsync(await Me.Api.GetAsync("/api/accounts"), "id"), Is.EqualTo(new[] { active }));
        Assert.That(await PropertiesAsync(await Me.Api.GetAsync("/api/accounts?status=archived"), "id"), Is.EqualTo(new[] { archived }));
        Assert.That(await PropertiesAsync(await Me.Api.GetAsync("/api/accounts?status=all"), "id"), Is.EquivalentTo(new[] { active, archived }));

        await PostActionAsync(Me, archived, "restore");

        Assert.That(await PropertiesAsync(await Me.Api.GetAsync("/api/accounts"), "id"), Is.EquivalentTo(new[] { active, archived }));
    }

    // TC-ACC-061 (without expenses): the currency can change while the account has no expenses.
    [Test]
    public async Task Currency_can_change_while_the_account_has_no_expenses()
    {
        var id = await AddOkAsync(Me, Bank("UC", UcDomestic));

        var response = await ChangeAsync(Me, id, Bank("UC", UcDomestic, "EUR"));

        Assert.That(response.Status, Is.EqualTo(200));
        Assert.That((await StoredAsync(id))!.Currency, Is.EqualTo("EUR"));
    }

    // TC-ACC-062: a currency change that would make a duplicate.
    [Test]
    public async Task Currency_change_that_creates_a_duplicate_is_rejected()
    {
        await AddOkAsync(Me, Bank("Sparkasse - KM", SpDomestic, "BAM"));
        var cad = await AddOkAsync(Me, Bank("Sparkasse - CAD", SpDomestic, "CAD"));

        var response = await ChangeAsync(Me, cad, Bank("Sparkasse - CAD", SpDomestic, "BAM"));

        Assert.That(response.Status, Is.EqualTo(409));
        Assert.That(await FieldErrorAsync(response, "number"), Is.EqualTo(DuplicateNumberMessage));
        Assert.That((await StoredAsync(cad))!.Currency, Is.EqualTo("CAD"));
    }

    // TC-ACC-081 (API part).
    [Test]
    public async Task Account_names_are_compared_without_diacritics()
    {
        var savings = await AddOkAsync(Me, Online("Štednja"));
        var student = await AddOkAsync(Me, Online("Đački račun"));

        var first = await AddAsync(Me, Online("stednja"));
        var second = await AddAsync(Me, Online("Djacki racun"));
        var third = await ChangeAsync(Me, student, Online("STEDNJA"));
        var ownName = await ChangeAsync(Me, savings, Online("Stednja"));

        foreach (var rejected in new[] { first, second, third })
        {
            Assert.That(rejected.Status, Is.EqualTo(409));
            Assert.That(await FieldErrorAsync(rejected, "name"), Is.EqualTo("You already have an account with this name."));
        }

        Assert.That(ownName.Status, Is.EqualTo(200), "control: its own name");
        Assert.That((await StoredAsync(savings))!.Name, Is.EqualTo("Stednja"));
    }

    // TC-ACC-081 (control). The database must not treat different emoji as the same name.
    [Test]
    public async Task Names_that_differ_only_in_the_emoji_are_different_names()
    {
        await AddOkAsync(Me, Online("Lunch 🍔"));

        var response = await AddAsync(Me, Online("Lunch 🍕"));

        Assert.That(response.Status, Is.EqualTo(201), await response.TextAsync());
    }
}
