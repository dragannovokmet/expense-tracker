using System.Text.Json;

namespace ExpenseTracker.ApiTests.Expenses;

/// <summary>
/// What expenses mean for categories, accounts and cards (US-CAT-03, US-ACC-03, US-ACC-04): the test cases of those
/// stories that had to wait until expenses existed.
/// </summary>
public sealed class ExpenseRelationsTests : ExpenseApiTestBase
{
    private const string CategoryHasExpenses = "This category has expenses. Archive it instead.";
    private const string AccountHasExpenses = "This account has expenses. Archive it instead.";
    private const string CardHasExpenses = "This card has expenses. Archive it instead.";
    private const string LastActive = "At least one category must stay active.";

    private string _food = null!;

    [SetUp]
    public async Task FindCategory()
    {
        _food = await CategoryIdAsync(Me, "Food");
    }

    private async Task<(string Name, string Color)> CategoryAsync(string id)
    {
        var response = await Me.Api.GetAsync("/api/categories?status=all");
        using var json = JsonDocument.Parse(await response.TextAsync());
        var category = json.RootElement.EnumerateArray().Single(c => c.GetProperty("id").GetString() == id);

        return (category.GetProperty("name").GetString()!, category.GetProperty("color").GetString()!);
    }

    // TC-CAT-014 (API part): after the rename the expenses still belong to the same category.
    [Test]
    public async Task Renaming_a_category_keeps_its_expenses()
    {
        var first = await AddExpenseOkAsync(Me, Body(_food, date: November(1)));
        var second = await AddExpenseOkAsync(Me, Body(_food, date: November(2)));
        var color = (await CategoryAsync(_food)).Color;

        var response = await Me.Api.PutAsync($"/api/categories/{_food}", new() { DataObject = new { name = "Groceries", color } });

        Assert.That(response.Status, Is.EqualTo(200));
        Assert.That((await CategoryAsync(_food)).Name, Is.EqualTo("Groceries"));
        Assert.That(await ListedIdsAsync(Me, $"categoryId={_food}"), Is.EqualTo(new[] { second, first }));
        Assert.That((await StoredExpenseAsync(first))!.CategoryId.ToString(), Is.EqualTo(_food));
    }

    // TC-CAT-017 (expense part): after the color changes, the expenses stay in the category.
    [Test]
    public async Task Changing_the_color_of_a_category_keeps_its_expenses()
    {
        var id = await AddExpenseOkAsync(Me, Body(_food));

        var response = await Me.Api.PutAsync($"/api/categories/{_food}", new() { DataObject = new { name = "Food", color = "#283593" } });

        Assert.That(response.Status, Is.EqualTo(200));
        Assert.That((await CategoryAsync(_food)).Color, Is.EqualTo("#283593"));
        Assert.That(await ListedIdsAsync(Me, $"categoryId={_food}"), Is.EqualTo(new[] { id }));
    }

    // TC-CAT-019 (API and database part): a category with an expense cannot be deleted, active or archived; after the
    // expense is deleted, it can.
    [Test]
    public async Task A_category_with_an_expense_cannot_be_deleted_active_or_archived()
    {
        var travel = await CategoryIdAsync(Me, "Travel");
        var expense = await AddExpenseOkAsync(Me, Body(travel));

        var active = await Me.Api.DeleteAsync($"/api/categories/{travel}");
        await ArchiveCategoryAsync(Me, travel);
        var archived = await Me.Api.DeleteAsync($"/api/categories/{travel}");

        Assert.That(active.Status, Is.EqualTo(409));
        Assert.That(await DetailAsync(active), Is.EqualTo(CategoryHasExpenses));
        Assert.That(archived.Status, Is.EqualTo(409));
        Assert.That(await DetailAsync(archived), Is.EqualTo(CategoryHasExpenses));
        Assert.That(await StoredExpenseAsync(expense), Is.Not.Null);
        await DeleteExpenseAsync(Me, expense);
        Assert.That((await Me.Api.DeleteAsync($"/api/categories/{travel}")).Status, Is.EqualTo(204));
    }

    // TC-CAT-021 (API part): an archived category stays on old expenses and in the filter.
    [Test]
    public async Task An_archived_category_stays_on_old_expenses_and_in_the_filter()
    {
        var travel = await CategoryIdAsync(Me, "Travel");
        var first = await AddExpenseOkAsync(Me, Body(travel, date: November(1)));
        var second = await AddExpenseOkAsync(Me, Body(travel, date: November(2)));
        await AddExpenseOkAsync(Me, Body(_food));

        await ArchiveCategoryAsync(Me, travel);

        Assert.That(await ListedIdsAsync(Me, $"categoryId={travel}"), Is.EqualTo(new[] { second, first }));
        Assert.That((await StoredExpenseAsync(first))!.CategoryId.ToString(), Is.EqualTo(travel));
    }

    // TC-CAT-022 (API part): editing keeps the archived category; a change to another archived category is rejected.
    [Test]
    public async Task Editing_an_expense_keeps_its_archived_category()
    {
        var travel = await CategoryIdAsync(Me, "Travel");
        var fuel = await CategoryIdAsync(Me, "Fuel");
        var response = await AddExpenseAsync(Me, Body(travel));
        var id = await IdAsync(response);
        await ArchiveCategoryAsync(Me, travel);
        await ArchiveCategoryAsync(Me, fuel);

        var kept = await ChangeExpenseAsync(Me, id, ChangeBody(travel, await VersionAsync(response), amount: 20m));
        var changed = await ChangeExpenseAsync(Me, id, ChangeBody(fuel, await CurrentVersionAsync(Me, id)));

        Assert.That(kept.Status, Is.EqualTo(200), await kept.TextAsync());
        Assert.That((await StoredExpenseAsync(id))!.CategoryId.ToString(), Is.EqualTo(travel));
        await AssertRejectedAsync(changed, "categoryId", "This category is archived.");
    }

    // TC-CAT-028 (API part): the last active category with expenses: the last-active rule is checked first.
    [Test]
    public async Task The_last_active_category_with_expenses_cannot_be_deleted_for_the_last_active_reason()
    {
        await AddExpenseOkAsync(Me, Body(_food));
        foreach (var name in new[] { "Bills", "Clothing", "Entertainment", "Fuel", "Health", "Housing", "Travel", "Other" })
        {
            await ArchiveCategoryAsync(Me, await CategoryIdAsync(Me, name));
        }

        var response = await Me.Api.DeleteAsync($"/api/categories/{_food}");

        Assert.That(response.Status, Is.EqualTo(409));
        Assert.That(await DetailAsync(response), Is.EqualTo(LastActive));
    }

    // TC-ACC-053 (API part): the details of an account say how many expenses it has, so the web app can ask before the number
    // is changed. Only the expenses of this account are counted, and it counts again after a delete.
    [Test]
    public async Task The_account_details_say_how_many_expenses_the_account_has()
    {
        var account = await AddOkAsync(Me, Bank(UniqueName(), UcDomestic));
        var other = await AddOkAsync(Me, Bank(UniqueName(), "1540001234567810"));
        await AddExpenseOkAsync(Me, Body(_food, accountId: account));
        var second = await AddExpenseOkAsync(Me, Body(_food, accountId: account));
        await AddExpenseOkAsync(Me, Body(_food, accountId: other));

        Assert.That(await ExpenseCountOfAsync(account), Is.EqualTo(2));
        Assert.That(await ExpenseCountOfAsync(other), Is.EqualTo(1));

        await DeleteExpenseAsync(Me, second);

        Assert.That(await ExpenseCountOfAsync(account), Is.EqualTo(1));
    }

    private async Task<int> ExpenseCountOfAsync(string account)
    {
        var response = await Me.Api.GetAsync($"/api/accounts/{account}");
        using var json = JsonDocument.Parse(await response.TextAsync());

        return json.RootElement.GetProperty("expenseCount").GetInt32();
    }

    // TC-ACC-046 (API and database part): a card with an expense cannot be deleted; after the expense is deleted, it can.
    [Test]
    public async Task A_card_with_an_expense_cannot_be_deleted()
    {
        var account = await AddOkAsync(Me, Bank(UniqueName(), UcDomestic));
        var card = await AddCardOkAsync(Me, account, Card("Visa", "4821"));
        var expense = await AddExpenseOkAsync(Me, Body(_food, accountId: account, cardId: card));

        var blocked = await Me.Api.DeleteAsync($"/api/cards/{card}");

        Assert.That(blocked.Status, Is.EqualTo(409));
        Assert.That(await DetailAsync(blocked), Is.EqualTo(CardHasExpenses));
        Assert.That(await StoredCardAsync(card), Is.Not.Null);
        Assert.That(await StoredExpenseAsync(expense), Is.Not.Null);
        await DeleteExpenseAsync(Me, expense);
        Assert.That((await Me.Api.DeleteAsync($"/api/cards/{card}")).Status, Is.EqualTo(204));
    }

    // TC-ACC-048 (API part): an archived card stays on old expenses.
    [Test]
    public async Task An_archived_card_stays_on_old_expenses()
    {
        var account = await AddOkAsync(Me, Bank(UniqueName(), UcDomestic));
        var card = await AddCardOkAsync(Me, account, Card("Visa", "4821"));
        var first = await AddExpenseOkAsync(Me, Body(_food, accountId: account, cardId: card, date: November(1)));
        var second = await AddExpenseOkAsync(Me, Body(_food, accountId: account, cardId: card, date: November(2)));

        Assert.That((await CardActionAsync(Me, card, "archive")).Status, Is.EqualTo(204));

        Assert.That((await StoredExpenseAsync(first))!.CardId.ToString(), Is.EqualTo(card));
        Assert.That((await StoredExpenseAsync(second))!.CardId.ToString(), Is.EqualTo(card));
        Assert.That((await GetExpenseAsync(Me, first)).Status, Is.EqualTo(200));
    }

    // TC-ACC-051 (expense part): after a rename, the expense is still paid from the same account.
    [Test]
    public async Task Renaming_an_account_keeps_the_expenses_on_it()
    {
        var account = await AddOkAsync(Me, Bank("Tekući račun", UcDomestic));
        var expense = await AddExpenseOkAsync(Me, Body(_food, accountId: account));

        var response = await ChangeAsync(Me, account, Bank("Plata", UcDomestic));

        Assert.That(response.Status, Is.EqualTo(200));
        Assert.That((await StoredAsync(account))!.Name, Is.EqualTo("Plata"));
        Assert.That(await ListedIdsAsync(Me, $"accountId={account}"), Is.EqualTo(new[] { expense }));
    }

    // TC-ACC-057 (API and database part): an account with an expense cannot be deleted; after the expense is deleted, it can.
    [Test]
    public async Task An_account_with_an_expense_cannot_be_deleted()
    {
        var account = await AddOkAsync(Me, Bank(UniqueName(), UcDomestic));
        var expense = await AddExpenseOkAsync(Me, Body(_food, accountId: account));

        var blocked = await Me.Api.DeleteAsync($"/api/accounts/{account}");

        Assert.That(blocked.Status, Is.EqualTo(409));
        Assert.That(await DetailAsync(blocked), Is.EqualTo(AccountHasExpenses));
        Assert.That(await StoredAsync(account), Is.Not.Null);
        Assert.That(await StoredExpenseAsync(expense), Is.Not.Null);
        await DeleteExpenseAsync(Me, expense);
        Assert.That((await Me.Api.DeleteAsync($"/api/accounts/{account}")).Status, Is.EqualTo(204));
    }

    // TC-ACC-061 (API and database part): with an expense the currency cannot change; without one it can (TC-ACC-061 control).
    [Test]
    public async Task The_currency_of_an_account_with_an_expense_cannot_change()
    {
        var withExpense = await AddOkAsync(Me, Bank(UniqueName(), UcDomestic));
        var without = await AddOkAsync(Me, Bank(UniqueName(), InDomestic));
        await AddExpenseOkAsync(Me, Body(_food, accountId: withExpense));

        var control = await ChangeAsync(Me, without, Bank("Other", InDomestic, "EUR"));
        var blocked = await ChangeAsync(Me, withExpense, Bank((await StoredAsync(withExpense))!.Name, UcDomestic, "EUR"));

        Assert.That(control.Status, Is.EqualTo(200));
        Assert.That(blocked.Status, Is.EqualTo(409));
        Assert.That(await DetailAsync(blocked) ?? await blocked.TextAsync(), Does.Contain("Currency cannot be changed for an account with expenses."));
        Assert.That((await StoredAsync(withExpense))!.Currency, Is.EqualTo("BAM"));
    }
}
