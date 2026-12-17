using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Expenses;

/// <summary>
/// Payment method, account and card on the expense form (US-EXP-02), and what the form offers: only active categories,
/// accounts and cards (US-CAT-03, US-ACC-03, US-ACC-04).
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class ExpensePaymentFormTests : ExpensesUiTestBase
{
    private static readonly string ExpensesUrl = $"{TestSettings.WebBaseUrl}/expenses";

    private const string NotChosen = "Not chosen";

    // DT: a cash expense has no account and no card. The fields stay, empty and disabled; a choice made before is dropped.
    [Test]
    [Property("TestCase", "TC-EXP-022")]
    public async Task A_cash_expense_has_no_account_and_no_card()
    {
        var account = await Accounts.AddBankAccountAsync("UC", AccountsApi.UniCredit);
        await Accounts.AddCardAsync(account, "Visa", "4821");
        var form = new ExpenseFormPage(Page);
        await form.GotoAsync();
        await form.FillAsync("10", "Food");
        await form.Account.SelectOptionAsync(new SelectOptionValue { Label = "UC" });
        await form.Card.SelectOptionAsync(new SelectOptionValue { Label = "Visa (4821)" });

        await form.PaymentMethod.SelectOptionAsync("Cash");

        await Expect(form.Account).ToBeDisabledAsync();
        await Expect(form.Card).ToBeDisabledAsync();
        await Expect(form.Account.Locator("option:checked")).ToHaveTextAsync("No account");
        await Expect(form.Card.Locator("option:checked")).ToHaveTextAsync("No card");

        await form.SaveButton.ClickAsync();
        await Expect(Page).ToHaveURLAsync(ExpensesUrl);
        var saved = (await Expenses.ListAsync()).Single();
        Assert.That(saved.PaymentMethod, Is.EqualTo("Cash"));
        Assert.That(saved.AccountId, Is.Null);
        Assert.That(saved.CardId, Is.Null);
    }

    // DT: card or mobile wallet: an account and one of its cards. The card list has the active cards of the chosen account only.
    [TestCase("Card", "Card")]
    [TestCase("MobileWallet", "Mobile wallet")]
    [Property("TestCase", "TC-EXP-023")]
    public async Task The_cards_offered_are_the_active_cards_of_the_chosen_account(string method, string methodLabel)
    {
        var uc = await Accounts.AddBankAccountAsync("UC", AccountsApi.UniCredit);
        await Accounts.AddCardAsync(uc, "Visa", "4821");
        var archived = await Accounts.AddCardAsync(uc, "Old", "9999");
        await Accounts.ArchiveCardAsync(archived);
        var other = await Accounts.AddBankAccountAsync("IN", AccountsApi.Intesa);
        await Accounts.AddCardAsync(other, "Master", "1234");
        var form = new ExpenseFormPage(Page);
        await form.GotoAsync();
        await form.FillAsync("10", "Food");
        await form.PaymentMethod.SelectOptionAsync(new SelectOptionValue { Label = methodLabel });

        await form.Account.SelectOptionAsync(new SelectOptionValue { Label = "UC" });

        Assert.That(await ExpenseFormPage.OptionsOfAsync(form.Card), Is.EqualTo(new[] { NotChosen, "Visa (4821)" }));
        await form.Card.SelectOptionAsync(new SelectOptionValue { Label = "Visa (4821)" });
        await form.SaveButton.ClickAsync();
        await Expect(Page).ToHaveURLAsync(ExpensesUrl);
        var saved = (await Expenses.ListAsync()).Single();
        Assert.That(saved.PaymentMethod, Is.EqualTo(method));
        Assert.That(saved.AccountId, Is.EqualTo(uc));
        Assert.That(saved.CardId, Is.Not.Null);
    }

    // DT: paying by card without an account or a card is allowed, and an edit of the amount does not guess one.
    [Test]
    [Property("TestCase", "TC-EXP-024")]
    public async Task A_card_expense_without_account_and_card_stays_without_them_when_the_amount_is_edited()
    {
        var account = await Accounts.AddBankAccountAsync("UC", AccountsApi.UniCredit);
        await Accounts.AddCardAsync(account, "Visa", "4821");
        var form = new ExpenseFormPage(Page);
        await form.GotoAsync();
        await form.FillAsync("10", "Food");

        await form.SaveButton.ClickAsync();

        await Expect(Page).ToHaveURLAsync(ExpensesUrl);
        var saved = (await Expenses.ListAsync()).Single();
        Assert.That(saved.AccountId, Is.Null);
        Assert.That(saved.CardId, Is.Null);

        var details = new ExpenseDetailsPage(Page);
        await details.GotoAsync(saved.Id);
        await details.Form.Amount.FillAsync("12");
        await details.Form.SaveButton.ClickAsync();

        await Expect(Page).ToHaveURLAsync(ExpensesUrl);
        var edited = (await Expenses.ListAsync()).Single();
        Assert.That(edited.Amount, Is.EqualTo(12m));
        Assert.That(edited.AccountId, Is.Null);
        Assert.That(edited.CardId, Is.Null);
    }

    // DT: a bank transfer is from a bank account: only bank accounts are offered and there is no card.
    [Test]
    [Property("TestCase", "TC-EXP-027")]
    public async Task A_bank_transfer_offers_only_bank_accounts_and_no_card()
    {
        var uc = await Accounts.AddBankAccountAsync("UC", AccountsApi.UniCredit);
        await Accounts.AddCardAsync(uc, "Visa", "4821");
        await Accounts.AddOnlineAccountAsync("AirCash - KM");
        var form = new ExpenseFormPage(Page);
        await form.GotoAsync();
        await form.FillAsync("10", "Food");

        await form.PaymentMethod.SelectOptionAsync(new SelectOptionValue { Label = "Bank transfer" });

        Assert.That(await ExpenseFormPage.OptionsOfAsync(form.Account), Is.EqualTo(new[] { NotChosen, "UC" }));
        await Expect(form.Card).ToHaveCountAsync(0);

        await form.Account.SelectOptionAsync(new SelectOptionValue { Label = "UC" });
        await form.SaveButton.ClickAsync();
        await Expect(Page).ToHaveURLAsync(ExpensesUrl);
        var saved = (await Expenses.ListAsync()).Single();
        Assert.That(saved.PaymentMethod, Is.EqualTo("BankTransfer"));
        Assert.That(saved.AccountId, Is.EqualTo(uc));
        Assert.That(saved.CardId, Is.Null);
    }

    // DT: choosing a card first sets its account. When another account is chosen afterwards, the card of the old one is dropped.
    [Test]
    [Property("TestCase", "TC-EXP-029")]
    public async Task Choosing_a_card_sets_its_account_and_changing_the_account_drops_the_card()
    {
        var uc = await Accounts.AddBankAccountAsync("UC", AccountsApi.UniCredit);
        await Accounts.AddCardAsync(uc, "Visa", "4821");
        var other = await Accounts.AddBankAccountAsync("IN", AccountsApi.Intesa);
        var form = new ExpenseFormPage(Page);
        await form.GotoAsync();
        await form.FillAsync("10", "Food");

        await form.Card.SelectOptionAsync(new SelectOptionValue { Label = "Visa (4821)" });

        await Expect(form.Account.Locator("option:checked")).ToHaveTextAsync("UC");

        await form.Account.SelectOptionAsync(new SelectOptionValue { Label = "IN" });

        await Expect(form.Card.Locator("option:checked")).ToHaveTextAsync(NotChosen);
        Assert.That(await ExpenseFormPage.OptionsOfAsync(form.Card), Is.EqualTo(new[] { NotChosen }), "IN has no card, and the card of UC is not offered for IN");
        await form.SaveButton.ClickAsync();
        await Expect(Page).ToHaveURLAsync(ExpensesUrl);
        var saved = (await Expenses.ListAsync()).Single();
        Assert.That(saved.AccountId, Is.EqualTo(other));
        Assert.That(saved.CardId, Is.Null);
    }

    // ST (UI part of TC-ACC-047): an archived card, and the cards of an archived account, are not offered; after the restore they are.
    [Test]
    [Property("TestCase", "TC-ACC-047")]
    public async Task An_archived_card_is_not_offered_for_a_new_expense_until_it_is_restored()
    {
        var uc = await Accounts.AddBankAccountAsync("UC", AccountsApi.UniCredit);
        await Accounts.AddCardAsync(uc, "Visa", "4821");
        var archivedCard = await Accounts.AddCardAsync(uc, "Master", "1234");
        await Accounts.ArchiveCardAsync(archivedCard);
        var form = new ExpenseFormPage(Page);
        await form.GotoAsync();

        Assert.That(await ExpenseFormPage.OptionsOfAsync(form.Card), Is.EqualTo(new[] { NotChosen, "Visa (4821)" }));

        await Accounts.RestoreCardAsync(archivedCard);
        await form.GotoAsync();

        Assert.That(await ExpenseFormPage.OptionsOfAsync(form.Card), Is.EqualTo(new[] { NotChosen, "Master (1234)", "Visa (4821)" }));

        await Accounts.ArchiveAccountAsync(uc);
        await form.GotoAsync();

        Assert.That(await ExpenseFormPage.OptionsOfAsync(form.Card), Is.EqualTo(new[] { NotChosen }));
    }

    // ST (UI part of TC-ACC-059): an archived account is not offered for a new expense; after the restore it is.
    [Test]
    [Property("TestCase", "TC-ACC-059")]
    public async Task An_archived_account_is_not_offered_for_a_new_expense_until_it_is_restored()
    {
        await Accounts.AddBankAccountAsync("UC", AccountsApi.UniCredit);
        var archived = await Accounts.AddBankAccountAsync("IN", AccountsApi.Intesa);
        await Accounts.ArchiveAccountAsync(archived);
        var form = new ExpenseFormPage(Page);
        await form.GotoAsync();

        Assert.That(await ExpenseFormPage.OptionsOfAsync(form.Account), Is.EqualTo(new[] { NotChosen, "UC" }));

        await Accounts.RestoreAccountAsync(archived);
        await form.GotoAsync();

        Assert.That(await ExpenseFormPage.OptionsOfAsync(form.Account), Is.EqualTo(new[] { NotChosen, "IN", "UC" }));
    }

    // UI part of TC-CAT-005: a category the user created is offered in the form, with the predefined ones.
    [Test]
    [Property("TestCase", "TC-CAT-005")]
    public async Task A_new_category_is_offered_on_the_expense_form()
    {
        await Categories.AddAsync("Kafići");
        var form = new ExpenseFormPage(Page);

        await form.GotoAsync();

        var options = await ExpenseFormPage.OptionsOfAsync(form.Category);
        Assert.That(options, Does.Contain("Kafići"));
        Assert.That(options, Does.Contain("Food"));
    }

    // ST (UI part of TC-CAT-020): an archived category is not offered for a new expense; after the restore it is.
    [Test]
    [Property("TestCase", "TC-CAT-020")]
    public async Task An_archived_category_is_not_offered_for_a_new_expense_until_it_is_restored()
    {
        var travel = await Categories.FindAsync("Travel");
        await Categories.ArchiveAsync(travel.Id);
        var form = new ExpenseFormPage(Page);
        await form.GotoAsync();

        Assert.That(await ExpenseFormPage.OptionsOfAsync(form.Category), Does.Not.Contain("Travel").And.Not.Contain("Travel (archived)"));

        await Categories.RestoreAsync(travel.Id);
        await form.GotoAsync();

        Assert.That(await ExpenseFormPage.OptionsOfAsync(form.Category), Does.Contain("Travel"));
    }

    // UI part of TC-CAT-022: the expense keeps its archived category; the form shows it as selected and an edit does not change it.
    [Test]
    [Property("TestCase", "TC-CAT-022")]
    public async Task Editing_an_expense_keeps_its_archived_category()
    {
        var travel = await Categories.FindAsync("Travel");
        var id = await Expenses.AddAsync(50m, travel.Id);
        await Categories.ArchiveAsync(travel.Id);
        var details = new ExpenseDetailsPage(Page);
        await details.GotoAsync(id);

        await Expect(details.Form.Category.Locator("option:checked")).ToHaveTextAsync("Travel (archived)");

        await details.Form.Amount.FillAsync("55");
        await details.Form.SaveButton.ClickAsync();

        await Expect(Page).ToHaveURLAsync(ExpensesUrl);
        var edited = await Expenses.GetAsync(id);
        Assert.That(edited.Amount, Is.EqualTo(55m));
        Assert.That(edited.CategoryId, Is.EqualTo(travel.Id));
    }

    // DT (UI part of TC-EXP-035): the expense keeps its account and card after they are archived; the form shows them as
    // selected (marked as archived) and an edit of the amount saves.
    [Test]
    [Property("TestCase", "TC-EXP-035")]
    public async Task Editing_an_expense_keeps_its_archived_account_and_card()
    {
        var food = await CategoryIdAsync("Food");
        var uc = await Accounts.AddBankAccountAsync("UC", AccountsApi.UniCredit);
        var card = await Accounts.AddCardAsync(uc, "Visa", "4821");
        var id = await Expenses.AddAsync(35.58m, food, accountId: uc, cardId: card);
        await Accounts.ArchiveCardAsync(card);
        await Accounts.ArchiveAccountAsync(uc);
        var details = new ExpenseDetailsPage(Page);
        await details.GotoAsync(id);

        await Expect(details.Form.Account.Locator("option:checked")).ToHaveTextAsync("UC (archived)");
        await Expect(details.Form.Card.Locator("option:checked")).ToHaveTextAsync("Visa (4821) (archived)");

        await details.Form.Amount.FillAsync("36.58");
        await details.Form.SaveButton.ClickAsync();

        await Expect(Page).ToHaveURLAsync(ExpensesUrl);
        var edited = await Expenses.GetAsync(id);
        Assert.That(edited.Amount, Is.EqualTo(36.58m));
        Assert.That(edited.AccountId, Is.EqualTo(uc));
        Assert.That(edited.CardId, Is.EqualTo(card));
    }
}
