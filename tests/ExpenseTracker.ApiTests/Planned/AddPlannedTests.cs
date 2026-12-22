using Dapper;

namespace ExpenseTracker.ApiTests.Planned;

/// <summary>US-PLN-01: adding a planned item.</summary>
public sealed class AddPlannedTests : PlannedApiTestBase
{
    [Test] // TC-PLN-001
    public async Task A_planned_item_is_saved_in_the_month_shown_and_only_there()
    {
        var bills = await CategoryIdAsync(Me, "Bills");
        var uc = await AddOkAsync(Me, Bank("UC", UcDomestic));
        var card = await AddCardOkAsync(Me, uc, Card("Visa", "4821"));

        var item = await AddItemAsync(Me, PlanBody(
            December, bills, expectedDate: "2090-12-25", paymentMethod: "Card", accountId: uc, cardId: card,
            note: "Mobile banking"));

        var stored = (await PlanAsync(Me, December)).Items.Single();
        Assert.That(
            (stored.Id, stored.State, stored.Amount, stored.ExpectedDate, stored.Note, stored.AccountId, stored.CardId),
            Is.EqualTo((item.Id, "Planned", 122.54m, "2090-12-25", "Mobile banking", uc, card)));
        Assert.That((stored.CardName, stored.CardLast4), Is.EqualTo(("Visa", "4821")));
        Assert.That((await PlanAsync(Me, "2090-11")).Items, Is.Empty);
        Assert.That((await PlanAsync(Me, January)).Items, Is.Empty);
        Assert.That(await CountExpensesAsync(Me), Is.Zero);
        await using var db = await OpenDatabaseAsync();
        Assert.That(
            await db.QuerySingleAsync<decimal>("SELECT Amount FROM PlannedExpenses WHERE Id = @Id", new { item.Id }),
            Is.EqualTo(122.54m));
    }

    [Test] // TC-PLN-002, equivalence partitioning
    public async Task Required_and_optional_fields()
    {
        var bills = await CategoryIdAsync(Me, "Bills");
        var full = PlanBody(December, bills);

        var control = await AddItemAsync(Me, full);

        Assert.That(
            (control.ExpectedDate, control.PaymentMethod, control.AccountId, control.CardId, control.Note),
            Is.EqualTo(((string?)null, (string?)null, (string?)null, (string?)null, "")));
        Assert.That((control.CardName, control.CardLast4), Is.EqualTo(((string?)null, (string?)null)));
        await AssertRejectedAsync(await AddItemRawAsync(Me, With(full, "description", null)), "description", "Description is required.");
        await AssertRejectedAsync(await AddItemRawAsync(Me, With(full, "description", "   ")), "description", "Description is required.");
        await AssertRejectedAsync(await AddItemRawAsync(Me, With(full, "amount", null)), "amount", "Amount is required.");
        await AssertRejectedAsync(await AddItemRawAsync(Me, With(full, "categoryId", null)), "categoryId", "Category is required.");
        await AssertRejectedAsync(await AddItemRawAsync(Me, With(full, "currency", null)), "currency", "Currency is required.");
        Assert.That(await CountItemsAsync(Me), Is.EqualTo(1));
    }

    // TC-PLN-004, boundary values of the amount.
    [TestCase("0.01", null)]
    [TestCase("999999.99", null)]
    [TestCase("122.54", null)]
    [TestCase("0", "Amount must be greater than 0.")]
    [TestCase("1000000.00", "Amount can be at most 999,999.99.")]
    [TestCase("10.555", "Amount can have at most 2 decimals.")]
    public async Task The_amount_follows_the_rules_of_an_expense(string amount, string? message)
    {
        var value = decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture);

        var response = await AddItemRawAsync(Me, PlanBody(December, await CategoryIdAsync(Me, "Bills"), value));

        if (message is null)
        {
            Assert.That(response.Status, Is.EqualTo(201), await response.TextAsync());
            Assert.That((await ReadAsync<Item>(response)).Amount, Is.EqualTo(value));
        }
        else
        {
            await AssertRejectedAsync(response, "amount", message);
        }
    }

    // TC-PLN-005, boundary values of the lengths.
    [TestCase("description", 100, null)]
    [TestCase("description", 101, "Description can have at most 100 characters.")]
    [TestCase("note", 1000, null)]
    [TestCase("note", 1001, "Note can have at most 1000 characters.")]
    public async Task Maximum_lengths(string field, int length, string? message)
    {
        var body = With(PlanBody(December, await CategoryIdAsync(Me, "Bills")), field, new string('x', length));

        var response = await AddItemRawAsync(Me, body);

        if (message is null)
        {
            Assert.That(response.Status, Is.EqualTo(201), await response.TextAsync());
        }
        else
        {
            await AssertRejectedAsync(response, field, message);
        }
    }

    [Test] // TC-PLN-006, decision table: the payment table of the test cases.
    public async Task Payment_method_account_and_card()
    {
        var bills = await CategoryIdAsync(Me, "Bills");
        var uc = await AddOkAsync(Me, Bank("UC", UcDomestic));
        var card = await AddCardOkAsync(Me, uc, Card("Visa", "4821"));
        var inAccount = await AddOkAsync(Me, Bank("IN", InDomestic));
        var inCard = await AddCardOkAsync(Me, inAccount, Card("IN card", "1234"));
        var online = await AddOkAsync(Me, Online("AirCash - KM", "AirCash", "BAM"));
        Task<Microsoft.Playwright.IAPIResponse> Add(string? method, string? account, string? cardId) =>
            AddItemRawAsync(Me, PlanBody(December, bills, paymentMethod: method, accountId: account, cardId: cardId));
        const string NeedsMethod = "An account or a card needs a payment method.";

        Assert.That((await Add(null, null, null)).Status, Is.EqualTo(201));
        await AssertRejectedAsync(await Add(null, uc, null), "paymentMethod", NeedsMethod);
        await AssertRejectedAsync(await Add(null, null, card), "paymentMethod", NeedsMethod);
        var cardOnly = await ReadAsync<Item>(await Add("Card", null, card));
        Assert.That((cardOnly.AccountId, cardOnly.CardId), Is.EqualTo((uc, card)));
        await AssertRejectedAsync(await Add("Card", uc, inCard), "paymentMethod", CardMismatchMessage);
        await AssertRejectedAsync(await Add("Cash", uc, null), "paymentMethod", CashMessage);
        await AssertRejectedAsync(await Add("BankTransfer", online, null), "paymentMethod", BankTransferMessage);
    }

    [Test] // TC-PLN-007
    public async Task A_new_item_cannot_use_an_archived_category_account_or_card()
    {
        var travel = await NewCategoryAsync(Me, "Trips");
        var bills = await CategoryIdAsync(Me, "Bills");
        var uc = await AddOkAsync(Me, Bank("UC", UcDomestic));
        var card = await AddCardOkAsync(Me, uc, Card("Visa", "4821"));
        var inAccount = await AddOkAsync(Me, Bank("IN", InDomestic));
        Assert.That((await AddItemRawAsync(Me, PlanBody(December, travel, paymentMethod: "Card", accountId: inAccount))).Status, Is.EqualTo(201));
        Assert.That((await AddItemRawAsync(Me, PlanBody(December, bills, paymentMethod: "Card", cardId: card))).Status, Is.EqualTo(201));
        await ArchiveCategoryAsync(Me, travel);
        Assert.That((await PostActionAsync(Me, inAccount, "archive")).Status, Is.EqualTo(204));
        Assert.That((await CardActionAsync(Me, card, "archive")).Status, Is.EqualTo(204));

        await AssertRejectedAsync(await AddItemRawAsync(Me, PlanBody(December, travel)), "categoryId", "This category is archived.");
        await AssertRejectedAsync(
            await AddItemRawAsync(Me, PlanBody(December, bills, paymentMethod: "Card", accountId: inAccount)),
            "accountId", "This account is archived.");
        await AssertRejectedAsync(
            await AddItemRawAsync(Me, PlanBody(December, bills, paymentMethod: "Card", accountId: uc, cardId: card)),
            "cardId", "This card is archived.");
        Assert.That(await CountItemsAsync(Me), Is.EqualTo(2));
    }

    [Test] // TC-PLN-008
    public async Task Items_in_different_currencies_and_from_different_accounts()
    {
        var bills = await CategoryIdAsync(Me, "Bills");
        var uc = await AddOkAsync(Me, Bank("UC", UcDomestic));
        var online = await AddOkAsync(Me, Online("AirCash - KM", "AirCash", "BAM"));

        await AddItemAsync(Me, PlanBody(December, bills, 100m, paymentMethod: "Card", accountId: uc));
        await AddItemAsync(Me, PlanBody(December, bills, 15m, "EUR", paymentMethod: "Card", accountId: uc));
        await AddItemAsync(Me, PlanBody(December, bills, 20m, "USD", paymentMethod: "OnlineAccount", accountId: online));
        await AddItemAsync(Me, PlanBody(December, bills, 30m, "CAD"));

        Assert.That(
            (await PlanAsync(Me, December)).Items.Select(i => (i.Amount, i.Currency)),
            Is.EqualTo(new[] { (100m, "BAM"), (15m, "EUR"), (20m, "USD"), (30m, "CAD") }));
        await using var db = await OpenDatabaseAsync();
        var rows = await db.QueryAsync<(decimal, string)>(
            """
            SELECT p.Amount, p.Currency FROM PlannedExpenses p JOIN AspNetUsers u ON u.Id = p.UserId
            WHERE u.NormalizedEmail = UPPER(@Email) ORDER BY p.Sequence
            """, new { Me.Email });
        Assert.That(rows, Is.EqualTo(new[] { (100m, "BAM"), (15m, "EUR"), (20m, "USD"), (30m, "CAD") }));
        await AssertRejectedAsync(await AddItemRawAsync(Me, PlanBody(December, bills, currency: "GBP")), "currency", CurrencyMessage);
    }

    [Test] // TC-PLN-010
    public async Task Items_of_another_user()
    {
        var other = await NewUserAsync();
        var mine = await AddItemAsync(Me, PlanBody(December, await CategoryIdAsync(Me, "Bills"), 10m));
        var theirs = await AddItemAsync(other, PlanBody(December, await CategoryIdAsync(other, "Bills"), 20m));
        var theirCategory = await CategoryIdAsync(other, "Food");
        var theirAccount = await AddOkAsync(other, Bank("UC", UcDomestic));
        var theirCard = await AddCardOkAsync(other, theirAccount, Card("Visa", "4821"));

        var plan = await PlanAsync(Me, December);
        Assert.That(plan.Items.Select(i => i.Id), Is.EqualTo(new[] { mine.Id }));
        Assert.That(plan.Totals.Single().Planned, Is.EqualTo(10m));

        // Reading one item: my own is the control; another user's answers as one that does not exist.
        var read = await ReadItemAsync(Me, mine.Id);
        Assert.That(read.Status, Is.EqualTo(200), await read.TextAsync());
        Assert.That((await ReadAsync<ItemDetails>(read)).Item.Id, Is.EqualTo(mine.Id));
        Assert.That((await ReadItemAsync(Me, theirs.Id)).Status, Is.EqualTo(404));
        Assert.That((await ReadItemAsync(Me, Guid.NewGuid().ToString())).Status, Is.EqualTo(404));

        var body = BodyOf(theirs);
        var expense = Body(await CategoryIdAsync(Me, "Bills"), 10m, date: TodayNoon);
        Assert.That((await SkipAsync(Me, mine.Id)).Status, Is.EqualTo(204));
        Assert.That((await UndoSkipAsync(Me, mine.Id)).Status, Is.EqualTo(204));
        Assert.That((await ChangeItemAsync(Me, mine.Id, BodyOf(await ItemAsync(Me, December, mine.Id)))).Status, Is.EqualTo(200));
        Assert.That((await PayRawAsync(Me, mine.Id, expense)).Status, Is.EqualTo(201));
        Assert.That((await DeleteItemAsync(Me, mine.Id)).Status, Is.EqualTo(204));
        Assert.That((await SkipAsync(Me, theirs.Id)).Status, Is.EqualTo(404));
        Assert.That((await UndoSkipAsync(Me, theirs.Id)).Status, Is.EqualTo(404));
        Assert.That((await ChangeItemAsync(Me, theirs.Id, body)).Status, Is.EqualTo(404));
        Assert.That((await PayRawAsync(Me, theirs.Id, expense)).Status, Is.EqualTo(404));
        Assert.That((await DeleteItemAsync(Me, theirs.Id)).Status, Is.EqualTo(404));

        var stored = await ItemAsync(other, December, theirs.Id);
        Assert.That((stored.State, stored.Version), Is.EqualTo(("Planned", theirs.Version)));
        Assert.That(await CountExpensesAsync(other), Is.Zero);
        var bills = await CategoryIdAsync(Me, "Bills");
        await AssertRejectedAsync(await AddItemRawAsync(Me, PlanBody(December, theirCategory)), "categoryId", "Category is not valid.");
        await AssertRejectedAsync(
            await AddItemRawAsync(Me, PlanBody(December, bills, paymentMethod: "Card", accountId: theirAccount)),
            "accountId", "Account is not valid.");
        await AssertRejectedAsync(
            await AddItemRawAsync(Me, PlanBody(December, bills, paymentMethod: "Card", cardId: theirCard)),
            "cardId", "Card is not valid.");
    }

    [Test] // TC-PLN-011, AC9 and AC10
    public async Task A_category_account_or_card_used_by_the_plan_cannot_be_deleted()
    {
        var hobby = await NewCategoryAsync(Me, "Hobby");
        var uc = await AddOkAsync(Me, Bank("UC", UcDomestic));
        var card = await AddCardOkAsync(Me, uc, Card("Visa", "4821"));
        var item = await AddItemAsync(Me, PlanBody(December, hobby, paymentMethod: "Card", cardId: card));

        await AssertConflictAsync(
            await Me.Api.DeleteAsync($"/api/categories/{hobby}"),
            "This category is used by planned expenses. Change them first, or archive it instead.");
        await AssertConflictAsync(
            await Me.Api.DeleteAsync($"/api/accounts/{uc}"),
            "This account is used by planned expenses. Change them first, or archive it instead.");
        await AssertConflictAsync(
            await Me.Api.DeleteAsync($"/api/cards/{card}"),
            "This card is used by planned expenses. Change them first, or archive it instead.");

        var body = BodyOf(item);
        body["categoryId"] = await CategoryIdAsync(Me, "Bills");
        body["paymentMethod"] = null;
        body["accountId"] = null;
        body["cardId"] = null;
        Assert.That((await ChangeItemAsync(Me, item.Id, body)).Status, Is.EqualTo(200));
        Assert.That((await Me.Api.DeleteAsync($"/api/categories/{hobby}")).Status, Is.EqualTo(204));
        Assert.That((await Me.Api.DeleteAsync($"/api/cards/{card}")).Status, Is.EqualTo(204));
        Assert.That((await Me.Api.DeleteAsync($"/api/accounts/{uc}")).Status, Is.EqualTo(204));
    }

    // TC-PLN-013, months that are not valid, for every endpoint that takes one.
    [TestCase("", "Month is required.")]
    [TestCase("2090-13", "Month is not valid.")]
    [TestCase("2090-1", "Month is not valid.")]
    [TestCase("abc", "Month is not valid.")]
    [TestCase("1999-12", "Month is not valid.")]
    [TestCase("2101-01", "Month is not valid.")]
    public async Task A_month_that_is_not_valid(string month, string message)
    {
        var bills = await CategoryIdAsync(Me, "Bills");

        await AssertRejectedAsync(await Me.Api.GetAsync($"/api/planned-expenses?month={month}"), "month", message);
        await AssertRejectedAsync(await AddItemRawAsync(Me, PlanBody(month, bills)), "month", message);
        await AssertRejectedAsync(await CopyRawAsync(Me, month, [Guid.NewGuid().ToString()]), "month", message);
        await AssertRejectedAsync(await DeleteMonthAsync(Me, month), "month", message);
    }

    // TC-PLN-013, dates that are not valid; the first and the last month and a leap day are.
    [TestCase("2090-02-29")]
    [TestCase("2090-02-25T10:00")]
    [TestCase("abc")]
    public async Task A_date_that_is_not_valid(string date)
    {
        var body = PlanBody("2090-02", await CategoryIdAsync(Me, "Bills"), expectedDate: date);

        await AssertRejectedAsync(await AddItemRawAsync(Me, body), "expectedDate", DateNotValidMessage);
    }

    [Test] // TC-PLN-013, the controls, and TC-PLN-003: the date is in the planned month.
    public async Task The_first_and_the_last_month_and_the_dates_of_the_month_are_accepted()
    {
        var bills = await CategoryIdAsync(Me, "Bills");

        Assert.That((await PlanAsync(Me, "2000-01")).Items, Is.Empty);
        Assert.That((await PlanAsync(Me, "2100-12")).Items, Is.Empty);
        await AddItemAsync(Me, PlanBody("2092-02", bills, expectedDate: "2092-02-29"));
        await AddItemAsync(Me, PlanBody(December, bills, expectedDate: "2090-12-01"));
        await AddItemAsync(Me, PlanBody(December, bills, expectedDate: "2090-12-31"));
        foreach (var date in new[] { "2090-11-30", "2091-01-01" })
        {
            await AssertRejectedAsync(
                await AddItemRawAsync(Me, PlanBody(December, bills, expectedDate: date)),
                "expectedDate", "The date must be in the planned month.");
        }
    }
}
