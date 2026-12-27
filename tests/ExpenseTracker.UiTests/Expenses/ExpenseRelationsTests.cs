using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Expenses;

/// <summary>
/// What accounts, cards and categories do once expenses use them (US-ACC-03, US-ACC-04, US-CAT-03): the UI parts of
/// the test cases that waited for the expense pages.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class ExpenseRelationsTests : ExpensesUiTestBase
{
    private const string AccountHasExpenses = "This account has expenses. Archive it instead.";
    private const string CardHasExpenses = "This card has expenses. Archive it instead.";
    private const string CategoryHasExpenses = "This category has expenses. Archive it instead.";

    private const string VisaSummary = "Visa · Debit · ****4821";

    // ST: a card with an expense cannot be deleted and the page says what to do instead. After the expense is deleted it can.
    [Test]
    [Property("TestCase", "TC-ACC-046")]
    public async Task A_card_with_an_expense_cannot_be_deleted_until_the_expense_is_deleted()
    {
        var food = await CategoryIdAsync("Food");
        var uc = await Accounts.AddBankAccountAsync("UC", AccountsApi.UniCredit);
        var card = await Accounts.AddCardAsync(uc, "Visa", "4821");
        var expense = await Expenses.AddAsync(10m, food, accountId: uc, cardId: card);
        var details = new AccountDetailsPage(Page);
        await details.GotoAsync(uc);

        await details.CardRow(VisaSummary).GetByTestId("delete-card").ClickAsync();
        await details.Dialog.ConfirmButton.ClickAsync();

        await Expect(details.ActionError).ToContainTextAsync(CardHasExpenses);
        await Expect(details.CardRows).ToHaveCountAsync(1);
        Assert.That((await Expenses.GetAsync(expense)).CardId, Is.EqualTo(card), "The expense must keep its card.");

        await Expenses.DeleteAsync(expense);
        await details.GotoAsync(uc);
        await details.CardRow(VisaSummary).GetByTestId("delete-card").ClickAsync();
        await details.Dialog.ConfirmButton.ClickAsync();

        await Expect(details.CardRows).ToHaveCountAsync(0);
    }

    // An archived card stays on its old expenses: the expense shows it, marked as archived.
    [Test]
    [Property("TestCase", "TC-ACC-048")]
    public async Task An_archived_card_stays_on_its_old_expenses()
    {
        var food = await CategoryIdAsync("Food");
        var uc = await Accounts.AddBankAccountAsync("UC", AccountsApi.UniCredit);
        var card = await Accounts.AddCardAsync(uc, "Visa", "4821");
        var first = await Expenses.AddAsync(10m, food, accountId: uc, cardId: card);
        var second = await Expenses.AddAsync(20m, food, accountId: uc, cardId: card);
        await Accounts.ArchiveCardAsync(card);
        var details = new ExpenseDetailsPage(Page);

        foreach (var id in new[] { first, second })
        {
            await details.GotoAsync(id);
            await Expect(details.Form.Card.Locator("option:checked")).ToHaveTextAsync("Visa (4821) (archived)");
        }
    }

    // Renaming an account: the expenses paid from it show the new name.
    [Test]
    [Property("TestCase", "TC-ACC-051")]
    public async Task Renaming_an_account_shows_the_new_name_on_its_expenses()
    {
        var uc = await Accounts.AddBankAccountAsync("Tekući račun", AccountsApi.UniCredit);
        await Expenses.AddAsync(10m, await CategoryIdAsync("Food"), accountId: uc, merchant: "Konzum");
        var details = new AccountDetailsPage(Page);
        await details.GotoAsync(uc);

        await details.EditButton.ClickAsync();
        await details.Form.Name.FillAsync("Plata");
        await details.Form.SaveButton.ClickAsync();
        await Expect(details.Title).ToHaveTextAsync("Plata");

        var list = new ExpensesPage(Page);
        await list.GotoAsync();
        await Expect(list.Row("Konzum").GetByTestId("expense-payment")).ToHaveTextAsync("Card · Plata");
    }

    // The number of an account changes: its expenses stay on it.
    [Test]
    [Property("TestCase", "TC-ACC-055")]
    public async Task The_expenses_stay_on_the_account_when_its_number_changes()
    {
        var uc = await Accounts.AddBankAccountAsync("Tekući račun", AccountsApi.UniCredit);
        var expense = await Expenses.AddAsync(10m, await CategoryIdAsync("Food"), accountId: uc, merchant: "Konzum");
        var details = new AccountDetailsPage(Page);
        await details.GotoAsync(uc);

        await details.EditButton.ClickAsync();
        await details.Form.Number.FillAsync(AccountsApi.Intesa);
        await details.Form.SaveButton.ClickAsync();
        await details.Dialog.ConfirmButton.ClickAsync();
        await Expect(details.Bank).ToHaveTextAsync("Intesa Sanpaolo Banka");

        var list = new ExpensesPage(Page);
        await list.GotoAsync();
        await Expect(list.Row("Konzum").GetByTestId("expense-payment")).ToHaveTextAsync("Card · Tekući račun");
        Assert.That((await Expenses.GetAsync(expense)).AccountId, Is.EqualTo(uc));
    }

    // ST: an account with an expense cannot be deleted and offers Archive. After the expense is deleted it can be deleted.
    [Test]
    [Property("TestCase", "TC-ACC-057")]
    public async Task An_account_with_an_expense_cannot_be_deleted_until_the_expense_is_deleted()
    {
        var uc = await Accounts.AddBankAccountAsync("UC", AccountsApi.UniCredit);
        var expense = await Expenses.AddAsync(10m, await CategoryIdAsync("Food"), accountId: uc);
        var details = new AccountDetailsPage(Page);
        await details.GotoAsync(uc);

        await details.DeleteButton.ClickAsync();
        await details.Dialog.ConfirmButton.ClickAsync();

        await Expect(details.ActionError).ToContainTextAsync(AccountHasExpenses);
        await Expect(details.ArchiveInsteadButton).ToBeVisibleAsync();
        Assert.That((await Expenses.GetAsync(expense)).AccountId, Is.EqualTo(uc));

        await Expenses.DeleteAsync(expense);
        await Page.ReloadAsync();
        await Expect(details.Title).ToBeVisibleAsync(new() { Timeout = Timeouts.AppLoad });
        await details.DeleteButton.ClickAsync();
        await details.Dialog.ConfirmButton.ClickAsync();

        await Expect(Page).ToHaveURLAsync($"{TestSettings.WebBaseUrl}/accounts");
    }

    // ST: the number of an account with expenses is changed only after a question. Cancel leaves the number as it was;
    // confirm changes it and the expenses stay linked to the account. Control: an account without expenses has no question.
    [Test]
    [Property("TestCase", "TC-ACC-053")]
    public async Task Changing_the_number_of_an_account_with_expenses_asks_first()
    {
        var uc = await Accounts.AddBankAccountAsync("UC", AccountsApi.UniCredit);
        await Expenses.AddManyAsync(30, await CategoryIdAsync("Food"), accountId: uc);
        var details = new AccountDetailsPage(Page);
        await details.GotoAsync(uc);
        await details.EditButton.ClickAsync();
        await details.Form.Number.FillAsync(AccountsApi.Intesa);

        await details.Form.SaveButton.ClickAsync();

        await Expect(details.Dialog.Message).ToHaveTextAsync("This account has 30 expenses. The new number applies to all of them.");
        await details.Dialog.CancelButton.ClickAsync();
        await Expect(details.Dialog.Dialog).ToHaveCountAsync(0);
        // The API keeps the number as an IBAN (country and check digits first); the account number of the test is its end.
        Assert.That(await Accounts.NumberOfAsync(uc), Does.EndWith(AccountsApi.UniCredit), "Cancel must leave the number as it was.");

        await details.Form.SaveButton.ClickAsync();
        await details.Dialog.ConfirmButton.ClickAsync();

        await Expect(details.Bank).ToHaveTextAsync("Intesa Sanpaolo Banka");
        Assert.That(await Accounts.NumberOfAsync(uc), Does.EndWith(AccountsApi.Intesa));
        Assert.That((await Expenses.ListAsync()).Count(e => e.AccountId == uc), Is.EqualTo(30), "The expenses stay linked to the account.");
    }

    [Test]
    [Property("TestCase", "TC-ACC-053")]
    public async Task Changing_the_number_of_an_account_without_expenses_does_not_ask()
    {
        var uc = await Accounts.AddBankAccountAsync("UC", AccountsApi.UniCredit);
        var details = new AccountDetailsPage(Page);
        await details.GotoAsync(uc);
        await details.EditButton.ClickAsync();
        await details.Form.Number.FillAsync(AccountsApi.Intesa);

        await details.Form.SaveButton.ClickAsync();

        await Expect(details.Bank).ToHaveTextAsync("Intesa Sanpaolo Banka");
        await Expect(details.Dialog.Dialog).ToHaveCountAsync(0);
        Assert.That(await Accounts.NumberOfAsync(uc), Does.EndWith(AccountsApi.Intesa));
    }

    // US-ACC-04/AC10: an invalid number is reported first; the question comes only when the number is valid. Saving without
    // changing the number (here: only the name) does not ask either, because the expenses are not affected.
    [Test]
    [Property("TestCase", "TC-ACC-053")]
    public async Task An_invalid_number_is_reported_without_a_question_and_a_new_name_alone_does_not_ask()
    {
        var uc = await Accounts.AddBankAccountAsync("UC", AccountsApi.UniCredit);
        await Expenses.AddAsync(10m, await CategoryIdAsync("Food"), accountId: uc);
        var details = new AccountDetailsPage(Page);
        await details.GotoAsync(uc);
        await details.EditButton.ClickAsync();

        await details.Form.Number.FillAsync("12345");
        await details.Form.SaveButton.ClickAsync();

        await Expect(details.Form.NumberError).ToBeVisibleAsync();
        await Expect(details.Dialog.Dialog).ToHaveCountAsync(0);

        await details.Form.Number.FillAsync(AccountsApi.UniCredit);
        await details.Form.Name.FillAsync("Plata");
        await details.Form.SaveButton.ClickAsync();

        await Expect(details.Title).ToHaveTextAsync("Plata");
        await Expect(details.Dialog.Dialog).ToHaveCountAsync(0);
    }

    // A category is renamed: its expenses show the new name in the list and in the form.
    [Test]
    [Property("TestCase", "TC-CAT-014")]
    public async Task Renaming_a_category_shows_the_new_name_on_its_expenses()
    {
        var food = await Categories.FindAsync("Food");
        var first = await Expenses.AddAsync(10m, food.Id, merchant: "Konzum");
        await Expenses.AddAsync(20m, food.Id, merchant: "Bingo");
        var details = new CategoryDetailsPage(Page);
        await details.GotoAsync(food.Id);

        await details.Form.Name.FillAsync("Groceries");
        await details.Form.SaveButton.ClickAsync();
        await Expect(details.Title).ToHaveTextAsync("Groceries");

        var list = new ExpensesPage(Page);
        await list.GotoAsync();
        await Expect(list.Row("Konzum").GetByTestId("expense-category")).ToHaveTextAsync("Groceries");
        await Expect(list.Row("Bingo").GetByTestId("expense-category")).ToHaveTextAsync("Groceries");

        var expense = new ExpenseDetailsPage(Page);
        await expense.GotoAsync(first);
        await Expect(expense.Form.Category.Locator("option:checked")).ToHaveTextAsync("Groceries");
    }

    // The color of a category is changed: its expenses are still in the category.
    [Test]
    [Property("TestCase", "TC-CAT-017")]
    public async Task Changing_the_color_of_a_category_keeps_its_expenses_in_it()
    {
        var food = await Categories.FindAsync("Food");
        await Expenses.AddAsync(10m, food.Id, merchant: "Konzum");
        var details = new CategoryDetailsPage(Page);
        await details.GotoAsync(food.Id);

        await details.Form.Color("Indigo").CheckAsync();
        var saved = Page.WaitForResponseAsync(r => r.Request.Method == "PUT" && r.Url.EndsWith($"/api/categories/{food.Id}"));
        await details.Form.SaveButton.ClickAsync();
        Assert.That((await saved).Status, Is.EqualTo(200));

        var list = new ExpensesPage(Page);
        await list.GotoAsync();
        await Expect(list.Row("Konzum").GetByTestId("expense-category")).ToHaveTextAsync("Food");
    }

    // ST: a category with an expense cannot be deleted, active or archived. The page names the reason; an active category can be
    // archived instead. After the expense is deleted, the category can be deleted.
    [Test]
    [Property("TestCase", "TC-CAT-019")]
    public async Task A_category_with_an_expense_cannot_be_deleted_active_or_archived()
    {
        var travel = await Categories.FindAsync("Travel");
        var expense = await Expenses.AddAsync(10m, travel.Id);
        var details = new CategoryDetailsPage(Page);
        await details.GotoAsync(travel.Id);

        await details.DeleteButton.ClickAsync();
        await details.Dialog.ConfirmButton.ClickAsync();
        await Expect(details.ActionError).ToHaveTextAsync(CategoryHasExpenses);
        await Expect(details.ArchiveButton).ToBeVisibleAsync();

        await details.ArchiveButton.ClickAsync();
        await Expect(details.Archived).ToBeVisibleAsync();
        await details.DeleteButton.ClickAsync();
        await details.Dialog.ConfirmButton.ClickAsync();
        await Expect(details.ActionError).ToHaveTextAsync(CategoryHasExpenses);
        Assert.That((await Expenses.GetAsync(expense)).CategoryId, Is.EqualTo(travel.Id));

        await Expenses.DeleteAsync(expense);
        await details.GotoAsync(travel.Id);
        await details.DeleteButton.ClickAsync();
        await details.Dialog.ConfirmButton.ClickAsync();

        await Expect(Page).ToHaveURLAsync($"{TestSettings.WebBaseUrl}/categories");
    }

    // An archived category stays on its old expenses, and the filter of the list offers it, marked as archived.
    [Test]
    [Property("TestCase", "TC-CAT-021")]
    public async Task An_archived_category_stays_on_old_expenses_and_in_the_filter()
    {
        var travel = await Categories.FindAsync("Travel");
        await Expenses.AddAsync(10m, travel.Id, merchant: "Hotel");
        await Expenses.AddAsync(20m, travel.Id, merchant: "Taxi");
        await Expenses.AddAsync(30m, await CategoryIdAsync("Food"), merchant: "Konzum");
        await Categories.ArchiveAsync(travel.Id);
        var list = new ExpensesPage(Page);
        await list.GotoAsync();
        await Expect(list.Row("Hotel").GetByTestId("expense-category")).ToHaveTextAsync("Travel");
        await Expect(list.Row("Taxi").GetByTestId("expense-category")).ToHaveTextAsync("Travel");

        await list.OpenFiltersAsync();
        await list.FilterOption("Travel (archived)").CheckAsync();
        await list.ApplyFilters.ClickAsync();

        await Expect(list.Rows).ToHaveCountAsync(2);
        await Expect(list.Row("Konzum")).ToHaveCountAsync(0);
    }

    // DT: the last active category cannot be deleted, even with expenses; the last-active rule comes first and the page does not
    // offer to archive it instead (archiving is not allowed either).
    [Test]
    [Property("TestCase", "TC-CAT-028")]
    public async Task The_last_active_category_with_expenses_cannot_be_deleted_for_the_last_active_reason()
    {
        await Categories.ArchiveAllExceptAsync("Food");
        var food = await Categories.FindAsync("Food");
        await Expenses.AddAsync(10m, food.Id);
        var details = new CategoryDetailsPage(Page);
        await details.GotoAsync(food.Id);

        await details.DeleteButton.ClickAsync();
        await details.Dialog.ConfirmButton.ClickAsync();

        await Expect(details.ActionError).ToHaveTextAsync("At least one category must stay active.");
        await Expect(details.ActionError).Not.ToContainTextAsync("Archive it instead");
    }
}
