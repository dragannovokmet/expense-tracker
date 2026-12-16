namespace ExpenseTracker.ApiTests.Expenses;

/// <summary>
/// US-AUTH-04/AC4 and AC5 for expenses (TC-AUTH-031, TC-AUTH-032). The tests of the list, the change and the
/// delete extend these when those endpoints exist.
/// </summary>
public sealed class ExpenseAccessTests : ExpenseApiTestBase
{
    // TC-AUTH-031 (read part): the user reads their own expense; the expense of another user is 404, like one that
    // does not exist.
    [Test]
    public async Task Another_users_expense_is_not_found_and_the_own_one_is_read()
    {
        var other = await NewUserAsync();
        var id = await AddExpenseOkAsync(Me, Body(await CategoryIdAsync(Me, "Food"), amount: 35.58m));
        var otherId = await AddExpenseOkAsync(other, Body(await CategoryIdAsync(other, "Food"), amount: 20m));

        var own = await GetExpenseAsync(Me, id);
        var foreign = await GetExpenseAsync(Me, otherId);
        var missing = await GetExpenseAsync(Me, Guid.NewGuid().ToString());
        var notAnId = await GetExpenseAsync(Me, "abc");

        Assert.That(own.Status, Is.EqualTo(200));
        Assert.That(foreign.Status, Is.EqualTo(404));
        Assert.That(missing.Status, Is.EqualTo(404));
        Assert.That(notAnId.Status, Is.EqualTo(404));
        Assert.That((await StoredExpenseAsync(otherId))!.Amount, Is.EqualTo(20m));
    }

    // TC-AUTH-032: an expense can use only the user's own category, account and card. A record of another user is
    // answered like one that does not exist.
    [Test]
    public async Task Another_users_category_account_and_card_are_rejected_and_nothing_is_stored()
    {
        var other = await NewUserAsync();
        var otherCategory = await CategoryIdAsync(other, "Food");
        var otherAccount = await AddOkAsync(other, Bank(UniqueName(), UcDomestic));
        var otherCard = await AddCardOkAsync(other, otherAccount, Card("Visa", "4821"));
        var food = await CategoryIdAsync(Me, "Food");
        var myAccount = await AddOkAsync(Me, Bank(UniqueName(), InDomestic));
        var myCard = await AddCardOkAsync(Me, myAccount, Card("Mine", "1234"));
        Assert.That(
            (await AddExpenseAsync(Me, Body(food, accountId: myAccount, cardId: myCard))).Status,
            Is.EqualTo(201),
            "Control: own records work");

        var category = await AddExpenseAsync(Me, Body(otherCategory));
        var account = await AddExpenseAsync(Me, Body(food, accountId: otherAccount));
        var card = await AddExpenseAsync(Me, Body(food, cardId: otherCard));

        await AssertRejectedAsync(category, "categoryId", "Category is not valid.");
        await AssertRejectedAsync(account, "accountId", "Account is not valid.");
        await AssertRejectedAsync(card, "cardId", "Card is not valid.");
        Assert.That(await CountExpensesAsync(Me), Is.EqualTo(1));
        // The answer for a record that does not exist at all is the same, so it does not tell that it exists.
        var missing = await AddExpenseAsync(Me, Body(Guid.NewGuid().ToString()));
        await AssertRejectedAsync(missing, "categoryId", "Category is not valid.");
    }
}
