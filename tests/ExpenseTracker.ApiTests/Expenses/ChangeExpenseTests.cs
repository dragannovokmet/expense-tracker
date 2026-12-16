namespace ExpenseTracker.ApiTests.Expenses;

/// <summary>US-EXP-03: change and delete an expense through the API.</summary>
public sealed class ChangeExpenseTests : ExpenseApiTestBase
{
    private const string ChangedMessage = "This expense was changed in the meantime. Reload it.";

    private string _food = null!;

    [SetUp]
    public async Task FindCategory()
    {
        _food = await CategoryIdAsync(Me, "Food");
    }

    private async Task<(string Id, string Version)> AddAsync(object body)
    {
        var response = await AddExpenseAsync(Me, body);
        Assert.That(response.Status, Is.EqualTo(201), await response.TextAsync());

        return (await IdAsync(response), await VersionAsync(response));
    }

    // TC-EXP-032 (API and database part): the amount is changed, and the answer has a new version.
    [Test]
    public async Task Changing_the_amount_stores_it_and_gives_a_new_version()
    {
        var (id, version) = await AddAsync(Body(_food, amount: 35.58m));

        var response = await ChangeExpenseAsync(Me, id, ChangeBody(_food, version, amount: 36.58m));

        Assert.That(response.Status, Is.EqualTo(200), await response.TextAsync());
        Assert.That((await StoredExpenseAsync(id))!.Amount, Is.EqualTo(36.58m));
        Assert.That(await VersionAsync(response), Is.Not.EqualTo(version));
        Assert.That((await ReadListAsync(await ListAsync(Me))).Items.Single().Amount, Is.EqualTo(36.58m));
    }

    // TC-EXP-032: every field can be changed, and the search follows the new text.
    [Test]
    public async Task Changing_the_texts_changes_what_the_search_finds()
    {
        var (id, version) = await AddAsync(Body(_food, merchant: "Bingo"));

        var response = await ChangeExpenseAsync(Me, id, ChangeBody(_food, version, merchant: "Konzum", note: "čaj"));

        Assert.That(response.Status, Is.EqualTo(200), await response.TextAsync());
        Assert.That(await ListedIdsAsync(Me, "search=bingo"), Is.Empty);
        Assert.That(await ListedIdsAsync(Me, "search=konzum"), Is.EqualTo(new[] { id }));
        Assert.That(await ListedIdsAsync(Me, "search=caj"), Is.EqualTo(new[] { id }));
    }

    // TC-EXP-033 (API part): editing follows the create rules, one value per rule; the expense is unchanged.
    [TestCase("amount-zero", "amount", AmountNotPositiveMessage)]
    [TestCase("amount-three-decimals", "amount", AmountDecimalsMessage)]
    [TestCase("future-date", "date", DateInFutureMessage)]
    [TestCase("no-category", "categoryId", "Category is required.")]
    [TestCase("long-merchant", "merchant", "Merchant can have at most 100 characters.")]
    public async Task Editing_follows_the_create_rules_and_leaves_the_expense_unchanged(string rule, string field, string message)
    {
        var (id, version) = await AddAsync(Body(_food, amount: 35.58m));
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Sarajevo");
        var inTwoDays = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, zone).Date.AddDays(2).AddHours(12);
        var body = ChangeBody(_food, version, amount: 35.58m);
        switch (rule)
        {
            case "amount-zero": body["amount"] = 0m; break;
            case "amount-three-decimals": body["amount"] = 10.555m; break;
            case "future-date": body["date"] = inTwoDays.ToString("yyyy-MM-dd'T'HH:mm"); break;
            case "no-category": body.Remove("categoryId"); break;
            default: body["merchant"] = new string('m', 101); break;
        }

        var response = await ChangeExpenseAsync(Me, id, body);

        await AssertRejectedAsync(response, field, message);
        var stored = (await StoredExpenseAsync(id))!;
        Assert.That(stored.Amount, Is.EqualTo(35.58m));
        Assert.That(stored.Merchant, Is.Empty);
        Assert.That(await CurrentVersionAsync(Me, id), Is.EqualTo(version), "A rejected change does not change the version");
    }

    // TC-EXP-024 (API part): a change without account and card keeps it that way; nothing is guessed.
    [Test]
    public async Task Changing_only_the_amount_of_an_expense_without_account_keeps_it_without_account()
    {
        var (id, version) = await AddAsync(Body(_food, paymentMethod: "Card"));

        await ChangeExpenseAsync(Me, id, ChangeBody(_food, version, amount: 99m));

        var stored = (await StoredExpenseAsync(id))!;
        Assert.That(stored.AccountId, Is.Null);
        Assert.That(stored.CardId, Is.Null);
    }

    // TC-EXP-035 (API part): an archived account and card stay when the amount is edited; a change to an archived one is rejected.
    [Test]
    public async Task Editing_keeps_an_archived_account_and_card_and_rejects_a_change_to_another_archived_one()
    {
        var uc = await AddOkAsync(Me, Bank(UniqueName(), UcDomestic));
        var ucCard = await AddCardOkAsync(Me, uc, Card("Visa", "4821"));
        var inAccount = await AddOkAsync(Me, Bank(UniqueName(), InDomestic));
        var inCard = await AddCardOkAsync(Me, inAccount, Card("IN card", "1234"));
        var (first, firstVersion) = await AddAsync(Body(_food, accountId: uc, cardId: ucCard));
        var (second, secondVersion) = await AddAsync(Body(_food, accountId: inAccount));
        Assert.That((await PostActionAsync(Me, uc, "archive")).Status, Is.EqualTo(204));
        Assert.That((await PostActionAsync(Me, inAccount, "archive")).Status, Is.EqualTo(204));
        Assert.That((await CardActionAsync(Me, ucCard, "archive")).Status, Is.EqualTo(204));
        Assert.That((await CardActionAsync(Me, inCard, "archive")).Status, Is.EqualTo(204));

        var kept = await ChangeExpenseAsync(Me, first, ChangeBody(_food, firstVersion, amount: 20m, accountId: uc, cardId: ucCard));
        var otherAccount = await ChangeExpenseAsync(Me, first, ChangeBody(_food, await CurrentVersionAsync(Me, first), accountId: inAccount));
        var otherCard = await ChangeExpenseAsync(Me, second, ChangeBody(_food, secondVersion, accountId: inAccount, cardId: inCard));

        Assert.That(kept.Status, Is.EqualTo(200), await kept.TextAsync());
        var stored = (await StoredExpenseAsync(first))!;
        Assert.That(stored.AccountId?.ToString(), Is.EqualTo(uc));
        Assert.That(stored.CardId?.ToString(), Is.EqualTo(ucCard));
        await AssertRejectedAsync(otherAccount, "accountId", "This account is archived.");
        await AssertRejectedAsync(otherCard, "cardId", "This card is archived.");
        Assert.That((await StoredExpenseAsync(second))!.CardId, Is.Null);
    }

    // TC-EXP-030 (change part): a card of another account is rejected on change too; nothing changes.
    [Test]
    public async Task A_card_of_another_account_is_rejected_when_changing_an_expense()
    {
        var uc = await AddOkAsync(Me, Bank(UniqueName(), UcDomestic));
        var inAccount = await AddOkAsync(Me, Bank(UniqueName(), InDomestic));
        var inCard = await AddCardOkAsync(Me, inAccount, Card("IN card", "1234"));
        var (id, version) = await AddAsync(Body(_food, accountId: uc));

        var response = await ChangeExpenseAsync(Me, id, ChangeBody(_food, version, accountId: uc, cardId: inCard));

        await AssertRejectedAsync(response, "paymentMethod", CardMismatchMessage);
        var stored = (await StoredExpenseAsync(id))!;
        Assert.That(stored.CardId, Is.Null);
        Assert.That(stored.AccountId?.ToString(), Is.EqualTo(uc));
    }

    // TC-EXP-036 (API and database part): the second save with the old version is refused and the first change is kept.
    [Test]
    public async Task A_save_with_an_old_version_is_refused_and_the_first_change_is_kept()
    {
        var (id, version) = await AddAsync(Body(_food, amount: 35.58m, description: "Kasko"));
        var first = await ChangeExpenseAsync(Me, id, ChangeBody(_food, version, amount: 36.58m, description: "Kasko"));
        Assert.That(first.Status, Is.EqualTo(200), await first.TextAsync());

        var second = await ChangeExpenseAsync(Me, id, ChangeBody(_food, version, amount: 35.58m, description: "Kasa"));

        Assert.That(second.Status, Is.EqualTo(409));
        Assert.That(await DetailAsync(second), Is.EqualTo(ChangedMessage));
        var stored = (await StoredExpenseAsync(id))!;
        Assert.That(stored.Amount, Is.EqualTo(36.58m));
        Assert.That(stored.Description, Is.EqualTo("Kasko"));
        // Control: after reloading, the version is current and the change works.
        var again = await ChangeExpenseAsync(Me, id, ChangeBody(_food, await CurrentVersionAsync(Me, id), amount: 35.58m, description: "Kasa"));
        Assert.That(again.Status, Is.EqualTo(200));
    }

    // TC-EXP-033, TC-EXP-036: when a request is both invalid and made with an old version, the answer is 400, not 409.
    // The values are checked before anything is saved, so the user fixes them first; the conflict shows up on the
    // next try, with the values that are valid.
    [Test]
    public async Task An_invalid_change_with_an_old_version_is_rejected_as_invalid_not_as_a_conflict()
    {
        var (id, version) = await AddAsync(Body(_food, amount: 35.58m));
        await ChangeExpenseAsync(Me, id, ChangeBody(_food, version, amount: 36.58m));

        var response = await ChangeExpenseAsync(Me, id, ChangeBody(_food, version, amount: 0m));

        await AssertRejectedAsync(response, "amount", AmountNotPositiveMessage);
        Assert.That((await StoredExpenseAsync(id))!.Amount, Is.EqualTo(36.58m));
    }

    // TC-EXP-036: a version that is empty is a missing version; one that is not a version at all is rejected too,
    // and in both cases nothing changes and the server does not fail. The message of the second one comes from the
    // framework (it cannot read the value), so it is not asserted.
    [TestCase("")]
    [TestCase("not base64 !!")]
    public async Task An_empty_or_unreadable_version_is_rejected_and_nothing_changes(string version)
    {
        var (id, current) = await AddAsync(Body(_food, amount: 35.58m));

        var response = await ChangeExpenseAsync(Me, id, ChangeBody(_food, version, amount: 40m));

        Assert.That(response.Status, Is.EqualTo(400), await response.TextAsync());
        if (version.Length == 0)
        {
            Assert.That((await ErrorsAsync(response)).GetValueOrDefault("version"), Is.EqualTo(new[] { "Version is required." }));
        }

        Assert.That((await StoredExpenseAsync(id))!.Amount, Is.EqualTo(35.58m));
        Assert.That(await CurrentVersionAsync(Me, id), Is.EqualTo(current));
    }

    // TC-EXP-036 (API part): a change without a version is rejected, nothing changes.
    [Test]
    public async Task A_change_without_a_version_is_rejected()
    {
        var (id, version) = await AddAsync(Body(_food, amount: 35.58m));

        var response = await ChangeExpenseAsync(Me, id, ChangeBody(_food, version: null, amount: 40m));

        await AssertRejectedAsync(response, "version", "Version is required.");
        Assert.That((await StoredExpenseAsync(id))!.Amount, Is.EqualTo(35.58m));
        Assert.That(await CurrentVersionAsync(Me, id), Is.EqualTo(version));
    }

    // TC-EXP-034 (API and database part): the expense is gone from the list and the database after the delete.
    [Test]
    public async Task A_deleted_expense_is_gone_from_the_list_and_the_database()
    {
        var (id, _) = await AddAsync(Body(_food));
        var (kept, _) = await AddAsync(Body(_food));

        var response = await DeleteExpenseAsync(Me, id);

        Assert.That(response.Status, Is.EqualTo(204));
        Assert.That(await StoredExpenseAsync(id), Is.Null);
        Assert.That(await ListedIdsAsync(Me, string.Empty), Is.EqualTo(new[] { kept }));
        Assert.That((await GetExpenseAsync(Me, id)).Status, Is.EqualTo(404));
    }

    // TC-EXP-037 (API part): a second delete is 404, never a server error.
    [Test]
    public async Task Deleting_an_expense_twice_gives_204_and_then_404()
    {
        var (id, _) = await AddAsync(Body(_food));

        var first = await DeleteExpenseAsync(Me, id);
        var second = await DeleteExpenseAsync(Me, id);

        Assert.That(first.Status, Is.EqualTo(204));
        Assert.That(second.Status, Is.EqualTo(404));
    }

    // TC-EXP-037: changing an expense that was deleted in the meantime is 404, not a conflict and not a server error.
    [Test]
    public async Task Changing_a_deleted_expense_is_404()
    {
        var (id, version) = await AddAsync(Body(_food));
        await DeleteExpenseAsync(Me, id);

        var response = await ChangeExpenseAsync(Me, id, ChangeBody(_food, version, amount: 20m));

        Assert.That(response.Status, Is.EqualTo(404));
    }

    // TC-EXP-039: delete does not check the version, so it works after the expense was changed elsewhere.
    [Test]
    public async Task An_expense_is_deleted_even_if_it_was_changed_in_the_meantime()
    {
        var (id, version) = await AddAsync(Body(_food));
        await ChangeExpenseAsync(Me, id, ChangeBody(_food, version, amount: 20m));

        var response = await DeleteExpenseAsync(Me, id);

        Assert.That(response.Status, Is.EqualTo(204));
        Assert.That(await StoredExpenseAsync(id), Is.Null);
    }

    // TC-EXP-038 (API and database part): after the last expense is deleted, its category and account can be deleted.
    [Test]
    public async Task After_the_last_expense_is_deleted_its_category_and_account_can_be_deleted()
    {
        var created = await Me.Api.PostAsync("/api/categories", new() { DataObject = new { name = "Kindergarten" } });
        var category = await IdAsync(created);
        var account = await AddOkAsync(Me, Bank(UniqueName(), InDomestic));
        var (id, _) = await AddAsync(Body(category, accountId: account));

        var categoryBlocked = await Me.Api.DeleteAsync($"/api/categories/{category}");
        var accountBlocked = await Me.Api.DeleteAsync($"/api/accounts/{account}");
        Assert.That(categoryBlocked.Status, Is.EqualTo(409));
        Assert.That(accountBlocked.Status, Is.EqualTo(409));
        await DeleteExpenseAsync(Me, id);

        Assert.That((await Me.Api.DeleteAsync($"/api/categories/{category}")).Status, Is.EqualTo(204));
        Assert.That((await Me.Api.DeleteAsync($"/api/accounts/{account}")).Status, Is.EqualTo(204));
    }

    // TC-AUTH-031 (change and delete part): another user's expense is 404 for change and delete, and stays as it was.
    [Test]
    public async Task Another_users_expense_cannot_be_changed_or_deleted()
    {
        var other = await NewUserAsync();
        var otherFood = await CategoryIdAsync(other, "Food");
        var response = await AddExpenseAsync(other, Body(otherFood, amount: 20m));
        var otherId = await IdAsync(response);
        var otherVersion = await VersionAsync(response);
        var (own, ownVersion) = await AddAsync(Body(_food, amount: 35.58m));

        var changed = await ChangeExpenseAsync(Me, otherId, ChangeBody(_food, otherVersion, amount: 1m));
        var deleted = await DeleteExpenseAsync(Me, otherId);
        var ownChanged = await ChangeExpenseAsync(Me, own, ChangeBody(_food, ownVersion, amount: 36.58m));

        Assert.That(changed.Status, Is.EqualTo(404));
        Assert.That(deleted.Status, Is.EqualTo(404));
        Assert.That(ownChanged.Status, Is.EqualTo(200));
        var stored = (await StoredExpenseAsync(otherId))!;
        Assert.That(stored.Amount, Is.EqualTo(20m));
        Assert.That(await CurrentVersionAsync(other, otherId), Is.EqualTo(otherVersion));
        Assert.That((await DeleteExpenseAsync(Me, own)).Status, Is.EqualTo(204));
    }

    // TC-AUTH-032 (change part): an expense cannot be moved to another user's category, account or card.
    [Test]
    public async Task An_expense_cannot_be_changed_to_use_another_users_records()
    {
        var other = await NewUserAsync();
        var otherCategory = await CategoryIdAsync(other, "Food");
        var otherAccount = await AddOkAsync(other, Bank(UniqueName(), UcDomestic));
        var (id, version) = await AddAsync(Body(_food));

        var category = await ChangeExpenseAsync(Me, id, ChangeBody(otherCategory, version));
        var account = await ChangeExpenseAsync(Me, id, ChangeBody(_food, version, accountId: otherAccount));

        await AssertRejectedAsync(category, "categoryId", "Category is not valid.");
        await AssertRejectedAsync(account, "accountId", "Account is not valid.");
        Assert.That((await StoredExpenseAsync(id))!.CategoryId.ToString(), Is.EqualTo(_food));
    }
}
