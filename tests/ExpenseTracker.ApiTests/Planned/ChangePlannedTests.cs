using Dapper;

namespace ExpenseTracker.ApiTests.Planned;

/// <summary>US-PLN-05: changing and deleting.</summary>
public sealed class ChangePlannedTests : PlannedApiTestBase
{
    // TC-PLN-049 (API with the real clock): one cell for each different answer of the operation table.
    [Test]
    public async Task One_cell_for_each_answer_of_the_operation_table()
    {
        var bills = await CategoryIdAsync(Me, "Bills");
        var paid = await AddItemAsync(Me, PlanBody(CurrentMonth, bills));
        await PayAsync(Me, paid);
        var past = await SeedAsync(Me, Past);

        await AssertConflictAsync(await AddItemRawAsync(Me, PlanBody(Past, bills)), Closed);
        await AssertConflictAsync(await DeleteItemAsync(Me, past.Id), Closed);
        await AssertConflictAsync(await DeleteItemAsync(Me, paid.Id), PaidCurrent);
        await AssertConflictAsync(await DeleteMonthAsync(Me, CurrentMonth), FutureOnly);
        await AssertConflictAsync(await DeleteMonthAsync(Me, Past), FutureOnly);
        Assert.That(await CountItemsAsync(Me), Is.EqualTo(2));
    }

    [Test] // TC-PLN-051
    public async Task In_a_past_month_only_the_note_can_be_changed()
    {
        var uc = await AddOkAsync(Me, Bank("UC", UcDomestic));
        var card = await AddCardOkAsync(Me, uc, Card("Visa", "4821"));
        var inAccount = await AddOkAsync(Me, Bank("IN", InDomestic));
        var item = await SeedAsync(Me, Past, PlanBody(
            Past, await CategoryIdAsync(Me, "Bills"), expectedDate: "2025-11-25", paymentMethod: "Card",
            accountId: uc, cardId: card));

        var control = await ChangeItemAsync(Me, item.Id, With(BodyOf(item), "note", "new note"));
        Assert.That(control.Status, Is.EqualTo(200), await control.TextAsync());
        item = await ItemAsync(Me, Past, item.Id);
        Assert.That(item.Note, Is.EqualTo("new note"));

        // The card alone means its account, so this is also a change of the note only.
        var cardOnly = await ChangeItemAsync(Me, item.Id, With(With(BodyOf(item), "accountId", null), "note", "card only"));
        Assert.That(cardOnly.Status, Is.EqualTo(200), await cardOnly.TextAsync());
        item = await ItemAsync(Me, Past, item.Id);
        Assert.That((item.Note, item.AccountId, item.CardId), Is.EqualTo(("card only", uc, card)));

        foreach (var (field, value) in new (string, object?)[]
                 {
                     ("description", "other"), ("amount", 1m), ("currency", "EUR"),
                     ("categoryId", await CategoryIdAsync(Me, "Food")), ("expectedDate", "2025-11-26"),
                     ("paymentMethod", "Cash"), ("accountId", inAccount), ("cardId", null), ("amount", 0m),
                 })
        {
            await AssertConflictAsync(await ChangeItemAsync(Me, item.Id, With(BodyOf(item), field, value)), Closed);
        }

        await AssertConflictAsync(
            await ChangeItemAsync(Me, item.Id, With(With(BodyOf(item), "note", "lost"), "amount", 1m)), Closed);
        Assert.That(await ItemAsync(Me, Past, item.Id), Is.EqualTo(item));
    }

    [Test] // TC-PLN-054
    public async Task Delete_all_touches_one_month_of_one_user()
    {
        var bills = await CategoryIdAsync(Me, "Bills");
        var other = await NewUserAsync();
        await AddItemAsync(Me, PlanBody(December, bills));
        var mine = await AddItemAsync(Me, PlanBody(January, bills));
        await AddItemAsync(Me, PlanBody("2091-02", bills));

        await AddItemAsync(other, PlanBody(January, await CategoryIdAsync(other, "Bills")));

        Assert.That((await DeleteMonthAsync(Me, January, mine.Id)).Status, Is.EqualTo(204));
        Assert.That((await DeleteMonthAsync(Me, January)).Status, Is.EqualTo(204));

        Assert.That((await PlanAsync(Me, January)).Items, Is.Empty);
        Assert.That(await CountItemsAsync(Me), Is.EqualTo(2));
        Assert.That(await CountItemsAsync(other), Is.EqualTo(1));
    }

    // TC-PLN-067, error guessing: an item the user was not asked about stops the delete; one that is gone does not.
    [Test]
    public async Task Delete_all_deletes_nothing_when_an_item_was_added_in_the_meantime()
    {
        const string added = "An item was added to January 2091 in the meantime. Nothing was deleted.";
        var bills = await CategoryIdAsync(Me, "Bills");
        var first = await AddItemAsync(Me, PlanBody(January, bills));
        var gone = await AddItemAsync(Me, PlanBody(January, bills));
        Assert.That((await DeleteItemAsync(Me, gone.Id)).Status, Is.EqualTo(204));
        // As many items as in the question, but not the same ones.
        var late = await AddItemAsync(Me, PlanBody(January, bills));

        await AssertConflictAsync(await DeleteMonthAsync(Me, January, first.Id, gone.Id), added);
        await AssertConflictAsync(await DeleteMonthAsync(Me, January), added);
        await AssertConflictAsync(await Me.Api.DeleteAsync($"/api/planned-expenses?month={January}"), added);
        Assert.That(await CountItemsAsync(Me), Is.EqualTo(2));

        // Control, with an item that was paid after the question: its expense stays.
        await PayAsync(Me, first);
        Assert.That((await DeleteMonthAsync(Me, January, first.Id, gone.Id, late.Id)).Status, Is.EqualTo(204));
        Assert.That(await CountItemsAsync(Me), Is.Zero);
        Assert.That(await CountExpensesAsync(Me), Is.EqualTo(1));
    }

    [Test] // TC-PLN-055
    public async Task A_change_with_an_old_version_is_rejected()
    {
        var item = await AddItemAsync(Me, PlanBody(December, await CategoryIdAsync(Me, "Bills")));
        Assert.That((await ChangeItemAsync(Me, item.Id, With(BodyOf(item), "amount", 130m))).Status, Is.EqualTo(200));

        await AssertConflictAsync(await ChangeItemAsync(Me, item.Id, With(BodyOf(item), "note", "x")), Changed);
        // Also a change that changes nothing.
        await AssertConflictAsync(await ChangeItemAsync(Me, item.Id, With(BodyOf(item), "amount", 130m)), Changed);
        var current = await ItemAsync(Me, December, item.Id);
        Assert.That((current.Amount, current.Note), Is.EqualTo((130m, "")));

        await PayAsync(Me, current);
        await AssertConflictAsync(await ChangeItemAsync(Me, item.Id, With(BodyOf(current), "note", "x")), Changed);

        var skipped = await AddItemAsync(Me, PlanBody(December, current.CategoryId));
        Assert.That((await SkipAsync(Me, skipped.Id)).Status, Is.EqualTo(204));
        await AssertConflictAsync(await ChangeItemAsync(Me, skipped.Id, With(BodyOf(skipped), "note", "x")), Changed);
        var fresh = await ItemAsync(Me, December, skipped.Id);
        Assert.That((await ChangeItemAsync(Me, fresh.Id, With(BodyOf(fresh), "note", "x"))).Status, Is.EqualTo(200));
    }

    [Test] // TC-PLN-056
    public async Task Changing_or_deleting_a_deleted_item()
    {
        var item = await AddItemAsync(Me, PlanBody(December, await CategoryIdAsync(Me, "Bills")));
        Assert.That((await DeleteItemAsync(Me, item.Id)).Status, Is.EqualTo(204));

        Assert.That((await ChangeItemAsync(Me, item.Id, BodyOf(item))).Status, Is.EqualTo(404));
        Assert.That((await DeleteItemAsync(Me, item.Id)).Status, Is.EqualTo(404));
    }

    [Test] // TC-PLN-057
    public async Task An_archived_record_stays_on_the_item_but_another_one_cannot_be_chosen()
    {
        var travel = await NewCategoryAsync(Me, "Trips");
        var hobby = await NewCategoryAsync(Me, "Hobby");
        var uc = await AddOkAsync(Me, Bank("UC", UcDomestic));
        var card = await AddCardOkAsync(Me, uc, Card("Visa", "4821"));
        var inAccount = await AddOkAsync(Me, Bank("IN", InDomestic));
        var inCard = await AddCardOkAsync(Me, inAccount, Card("IN card", "1234"));
        var item = await AddItemAsync(Me, PlanBody(December, travel, paymentMethod: "Card", cardId: card));
        await ArchiveCategoryAsync(Me, travel);
        await ArchiveCategoryAsync(Me, hobby);
        Assert.That((await CardActionAsync(Me, card, "archive")).Status, Is.EqualTo(204));
        Assert.That((await CardActionAsync(Me, inCard, "archive")).Status, Is.EqualTo(204));
        Assert.That((await PostActionAsync(Me, uc, "archive")).Status, Is.EqualTo(204));
        Assert.That((await PostActionAsync(Me, inAccount, "archive")).Status, Is.EqualTo(204));

        var response = await ChangeItemAsync(Me, item.Id, With(BodyOf(item), "amount", 5m));

        Assert.That(response.Status, Is.EqualTo(200), await response.TextAsync());
        var kept = await ReadAsync<Item>(response);
        Assert.That((kept.CategoryId, kept.AccountId, kept.CardId), Is.EqualTo((travel, uc, card)));
        await AssertRejectedAsync(
            await ChangeItemAsync(Me, item.Id, With(BodyOf(kept), "categoryId", hobby)), "categoryId", "This category is archived.");
        await AssertRejectedAsync(
            await ChangeItemAsync(Me, item.Id, With(With(BodyOf(kept), "accountId", inAccount), "cardId", null)),
            "accountId", "This account is archived.");
        var other = With(With(BodyOf(kept), "accountId", inAccount), "cardId", inCard);
        Assert.That((await ErrorsAsync(await ChangeItemAsync(Me, item.Id, other)))["cardId"], Is.EqualTo(new[] { "This card is archived." }));
    }

    // TC-PLN-058, one value for each rule.
    [TestCase("description", "", "Description is required.")]
    [TestCase("amount", 0, "Amount must be greater than 0.")]
    [TestCase("expectedDate", "2091-01-01", "The date must be in the planned month.")]
    [TestCase("accountId", "account", "An account or a card needs a payment method.")]
    [TestCase("version", null, "Version is required.")]
    [TestCase("month", January, "Month cannot be changed.")]
    public async Task A_change_follows_the_rules_of_a_new_item(string field, object? value, string message)
    {
        var item = await AddItemAsync(Me, PlanBody(December, await CategoryIdAsync(Me, "Bills")));
        if (value is "account")
        {
            value = await AddOkAsync(Me, Bank("UC", UcDomestic));
        }

        var response = await ChangeItemAsync(Me, item.Id, With(BodyOf(item), field, value));

        await AssertRejectedAsync(response, field == "accountId" ? "paymentMethod" : field, message);
        Assert.That(await ItemAsync(Me, December, item.Id), Is.EqualTo(item));
        Assert.That((await ChangeItemAsync(Me, item.Id, BodyOf(item))).Status, Is.EqualTo(200));
    }

    [Test] // TC-PLN-059
    public async Task A_change_of_a_paid_item_does_not_change_its_expense()
    {
        var item = await AddItemAsync(Me, PlanBody(CurrentMonth, await CategoryIdAsync(Me, "Bills")));
        var expenseId = await PayAsync(Me, item, 124.10m);
        var paid = await ItemAsync(Me, CurrentMonth, item.Id);
        var fuel = await CategoryIdAsync(Me, "Fuel");

        var response = await ChangeItemAsync(Me, item.Id, With(With(BodyOf(paid), "amount", 130m), "categoryId", fuel));

        Assert.That(response.Status, Is.EqualTo(200), await response.TextAsync());
        var changed = await ReadAsync<Item>(response);
        Assert.That(
            (changed.State, changed.ExpenseId, changed.Amount, changed.PaidAmount, changed.Difference),
            Is.EqualTo(("Paid", expenseId, 130m, 124.10m, -5.90m)));
        var expense = await StoredExpenseAsync(expenseId);
        Assert.That((expense!.Amount, expense.CategoryId.ToString()), Is.EqualTo((124.10m, item.CategoryId)));
    }
}
