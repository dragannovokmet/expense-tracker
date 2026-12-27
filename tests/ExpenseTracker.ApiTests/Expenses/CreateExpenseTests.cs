using System.Text.Json;

namespace ExpenseTracker.ApiTests.Expenses;

/// <summary>US-EXP-01: add an expense through the API (the rules are tested in detail as unit tests).</summary>
public sealed class CreateExpenseTests : ExpenseApiTestBase
{
    // TC-EXP-001 (API and database part): exactly 35.58 is stored, with the defaults of the API request.
    [Test]
    [Category("Smoke")]
    public async Task Added_expense_is_stored_with_exactly_the_amount_sent()
    {
        var food = await CategoryIdAsync(Me, "Food");

        var response = await AddExpenseAsync(Me, Body(food, amount: 35.58m));

        Assert.That(response.Status, Is.EqualTo(201), await response.TextAsync());
        var stored = (await StoredExpenseAsync(await IdAsync(response)))!;
        Assert.That(stored.Amount, Is.EqualTo(35.58m));
        Assert.That(stored, Has.Property(nameof(StoredExpense.Currency)).EqualTo("BAM")
            .And.Property(nameof(StoredExpense.CategoryId)).EqualTo(Guid.Parse(food))
            .And.Property(nameof(StoredExpense.Source)).EqualTo("Manual")
            .And.Property(nameof(StoredExpense.Status)).EqualTo("Confirmed"));
        // The answer carries the date with its offset and the version.
        using var json = JsonDocument.Parse(await response.TextAsync());
        Assert.That(json.RootElement.GetProperty("date").GetString(), Is.EqualTo("2026-11-30T12:00:00+01:00"));
        Assert.That(json.RootElement.GetProperty("version").GetString(), Is.Not.Empty);
        Assert.That(response.Headers["location"], Does.EndWith("/api/expenses/" + await IdAsync(response)));
    }

    // TC-EXP-003 (API and database part): every field is stored exactly, line breaks in the note are kept.
    [Test]
    public async Task All_fields_are_stored_exactly()
    {
        var food = await CategoryIdAsync(Me, "Food");
        var account = await AddOkAsync(Me, Bank(UniqueName(), UcDomestic));
        var card = await AddCardOkAsync(Me, account, Card("Visa", "4821"));
        var note = "Prvi red\nDrugi red čšžćđ" + new string('n', 1000 - "Prvi red\nDrugi red čšžćđ".Length);

        var id = await AddExpenseOkAsync(Me, Body(
            food, amount: 12.5m, paymentMethod: "Card", accountId: account, cardId: card,
            merchant: "Bingo", description: "Kasko osiguranje – Golf", note: note));

        var stored = (await StoredExpenseAsync(id))!;
        Assert.That(stored, Has.Property(nameof(StoredExpense.Merchant)).EqualTo("Bingo")
            .And.Property(nameof(StoredExpense.Description)).EqualTo("Kasko osiguranje – Golf")
            .And.Property(nameof(StoredExpense.Note)).EqualTo(note)
            .And.Property(nameof(StoredExpense.PaymentMethod)).EqualTo("Card")
            .And.Property(nameof(StoredExpense.AccountId)).EqualTo(Guid.Parse(account))
            .And.Property(nameof(StoredExpense.CardId)).EqualTo(Guid.Parse(card)));
        Assert.That((await GetExpenseAsync(Me, id)).Status, Is.EqualTo(200));
    }

    // TC-EXP-004, boundary values (API): 0.01 and 999999.99 are accepted, the rest is rejected, nothing is stored.
    [TestCase("0.01")]
    [TestCase("999999.99")]
    public async Task Amount_at_the_limits_is_accepted_and_stored_exactly(string amount)
    {
        var food = await CategoryIdAsync(Me, "Food");

        var id = await AddExpenseOkAsync(Me, Body(food, amount: decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture)));

        Assert.That((await StoredExpenseAsync(id))!.Amount.ToString(System.Globalization.CultureInfo.InvariantCulture), Is.EqualTo(amount));
    }

    [TestCase("0", AmountNotPositiveMessage)]
    [TestCase("-0.01", AmountNotPositiveMessage)]
    [TestCase("1000000.00", AmountTooLargeMessage)]
    public async Task Amount_outside_the_limits_is_rejected_and_nothing_is_stored(string amount, string message)
    {
        var food = await CategoryIdAsync(Me, "Food");

        var response = await AddExpenseAsync(Me, Body(food, amount: decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture)));

        await AssertRejectedAsync(response, "amount", message);
        Assert.That(await CountExpensesAsync(Me), Is.Zero);
    }

    // TC-EXP-005 (API and database part): a third decimal is rejected whichever way it would round; no row.
    [TestCase("10.555")]
    [TestCase("10.554")]
    [TestCase("10.556")]
    public async Task A_third_decimal_is_rejected_never_rounded(string amount)
    {
        var food = await CategoryIdAsync(Me, "Food");

        var response = await AddExpenseAsync(Me, Body(food, amount: decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture)));

        await AssertRejectedAsync(response, "amount", AmountDecimalsMessage);
        Assert.That(await CountExpensesAsync(Me), Is.Zero);
    }

    // TC-EXP-005 controls: 10.55, and the JSON number 35.580 (a trailing zero is not a third decimal) is stored as 35.58.
    [Test]
    public async Task Two_decimals_and_a_trailing_zero_are_accepted()
    {
        var food = await CategoryIdAsync(Me, "Food");

        var first = await AddExpenseOkAsync(Me, Body(food, amount: 10.55m));
        var second = await AddExpenseOkAsync(Me, Body(food, amount: 35.580m));

        Assert.That((await StoredExpenseAsync(first))!.Amount, Is.EqualTo(10.55m));
        Assert.That((await StoredExpenseAsync(second))!.Amount, Is.EqualTo(35.58m));
    }

    // TC-EXP-009 (API and database part): a time that does not exist, a time that happens twice, and the control.
    [Test]
    public async Task A_local_time_that_does_not_exist_is_rejected()
    {
        var food = await CategoryIdAsync(Me, "Food");

        var response = await AddExpenseAsync(Me, Body(food, date: "2026-03-29T02:30"));

        await AssertRejectedAsync(response, "date", TimeDoesNotExistMessage);
        Assert.That(await CountExpensesAsync(Me), Is.Zero);
    }

    [Test]
    public async Task A_local_time_that_happens_twice_is_stored_as_the_first_one_with_the_summer_offset()
    {
        var food = await CategoryIdAsync(Me, "Food");

        var id = await AddExpenseOkAsync(Me, Body(food, date: "2026-10-25T02:30"));

        var stored = (await StoredExpenseAsync(id))!;
        Assert.That(stored.LocalTime, Is.EqualTo("2026-10-25T02:30:00"));
        Assert.That(stored.OffsetMinutes, Is.EqualTo(120));
    }

    [Test]
    public async Task The_time_after_the_skipped_hour_is_accepted_with_the_summer_offset()
    {
        var food = await CategoryIdAsync(Me, "Food");

        var id = await AddExpenseOkAsync(Me, Body(food, date: "2026-03-29T03:00"));

        var stored = (await StoredExpenseAsync(id))!;
        Assert.That(stored.LocalTime, Is.EqualTo("2026-03-29T03:00:00"));
        Assert.That(stored.OffsetMinutes, Is.EqualTo(120));
    }

    // TC-EXP-009 (API only): the API date is local time without an offset.
    [TestCase("2026-03-29T03:00+02:00")]
    [TestCase("2026-03-29T01:00Z")]
    [TestCase("not a date")]
    public async Task A_date_with_an_offset_or_not_a_date_is_not_valid(string date)
    {
        var food = await CategoryIdAsync(Me, "Food");

        var response = await AddExpenseAsync(Me, Body(food, date: date));

        await AssertRejectedAsync(response, "date", DateNotValidMessage);
        Assert.That(await CountExpensesAsync(Me), Is.Zero);
    }

    // TC-EXP-010: a future date through the API with the real clock. Two days ahead, not one, so it cannot
    // fail around midnight. The local date comes from the time zone database, not from the application.
    [Test]
    public async Task A_date_two_days_ahead_is_rejected_and_yesterday_is_accepted()
    {
        var food = await CategoryIdAsync(Me, "Food");
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Sarajevo");
        var today = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, zone).Date;

        var yesterday = await AddExpenseAsync(Me, Body(food, date: today.AddDays(-1).AddHours(12).ToString("yyyy-MM-dd'T'HH:mm")));
        var future = await AddExpenseAsync(Me, Body(food, date: today.AddDays(2).AddHours(12).ToString("yyyy-MM-dd'T'HH:mm")));

        Assert.That(yesterday.Status, Is.EqualTo(201));
        await AssertRejectedAsync(future, "date", DateInFutureMessage);
        Assert.That(await CountExpensesAsync(Me), Is.EqualTo(1));
    }

    // TC-EXP-011 (API part): the category is required.
    [Test]
    public async Task Category_is_required()
    {
        var food = await CategoryIdAsync(Me, "Food");
        var body = Body(food);
        body.Remove("categoryId");

        var response = await AddExpenseAsync(Me, body);

        await AssertRejectedAsync(response, "categoryId", "Category is required.");
        Assert.That(await CountExpensesAsync(Me), Is.Zero);
        Assert.That((await AddExpenseAsync(Me, Body(food))).Status, Is.EqualTo(201));
    }

    // TC-EXP-012 (API part), boundary values: 100 and 101 characters, 1000 and 1001, a letter with a diacritic at the limit.
    [Test]
    public async Task Texts_at_the_limit_are_accepted_and_longer_ones_are_rejected()
    {
        var food = await CategoryIdAsync(Me, "Food");
        var at100 = new string('a', 99) + "č";

        await AddExpenseOkAsync(Me, Body(food, merchant: at100, description: at100, note: new string('n', 1000)));
        var merchant = await AddExpenseAsync(Me, Body(food, merchant: at100 + "a"));
        var description = await AddExpenseAsync(Me, Body(food, description: at100 + "a"));
        var note = await AddExpenseAsync(Me, Body(food, note: new string('n', 1001)));

        await AssertRejectedAsync(merchant, "merchant", "Merchant can have at most 100 characters.");
        await AssertRejectedAsync(description, "description", "Description can have at most 100 characters.");
        await AssertRejectedAsync(note, "note", "Note can have at most 1000 characters.");
        Assert.That(await CountExpensesAsync(Me), Is.EqualTo(1));
    }

    // TC-EXP-012: spaces only is stored as empty; merchant and description may have line breaks and tabs.
    [Test]
    public async Task A_merchant_of_spaces_is_stored_empty_and_line_breaks_are_allowed()
    {
        var food = await CategoryIdAsync(Me, "Food");

        var spaces = await AddExpenseOkAsync(Me, Body(food, merchant: "     "));
        var breaks = await AddExpenseOkAsync(Me, Body(food, merchant: "Kon\nzum\t1"));

        Assert.That((await StoredExpenseAsync(spaces))!.Merchant, Is.Empty);
        Assert.That((await StoredExpenseAsync(breaks))!.Merchant, Is.EqualTo("Kon\nzum\t1"));
    }

    // TC-EXP-014 (API and database part): every currency is stored as sent; GBP is rejected; EUR on a KM account is fine.
    [TestCase("BAM")]
    [TestCase("EUR")]
    [TestCase("USD")]
    [TestCase("CAD")]
    public async Task Every_supported_currency_is_stored_as_sent(string currency)
    {
        var food = await CategoryIdAsync(Me, "Food");

        var id = await AddExpenseOkAsync(Me, Body(food, amount: 15m, currency: currency));

        var stored = (await StoredExpenseAsync(id))!;
        Assert.That(stored.Currency, Is.EqualTo(currency));
        Assert.That(stored.Amount, Is.EqualTo(15m));
    }

    [Test]
    public async Task An_unsupported_currency_is_rejected_and_a_foreign_currency_is_allowed_on_a_km_account()
    {
        var food = await CategoryIdAsync(Me, "Food");
        var account = await AddOkAsync(Me, Bank(UniqueName(), UcDomestic));

        var gbp = await AddExpenseAsync(Me, Body(food, currency: "GBP"));
        var euroOnKm = await AddExpenseAsync(Me, Body(food, currency: "EUR", paymentMethod: "Card", accountId: account));

        await AssertRejectedAsync(gbp, "currency", CurrencyMessage);
        Assert.That(euroOnKm.Status, Is.EqualTo(201));
        Assert.That(await CountExpensesAsync(Me), Is.EqualTo(1));
    }

    // TC-EXP-014 (API part): a currency is exactly one of the upper-case ISO codes. A lower-case or padded code
    // is not silently fixed, so the grouping of totals per currency never meets "bam" next to "BAM".
    [TestCase("bam", CurrencyMessage)]
    [TestCase("Eur", CurrencyMessage)]
    [TestCase(" BAM", CurrencyMessage)]
    [TestCase("BAM ", CurrencyMessage)]
    [TestCase("", "Currency is required.")] // nothing was sent, which is a missing field (AC22), not an unknown code
    public async Task A_currency_that_is_not_exactly_a_supported_code_is_rejected(string currency, string message)
    {
        var food = await CategoryIdAsync(Me, "Food");

        var response = await AddExpenseAsync(Me, Body(food, currency: currency));

        await AssertRejectedAsync(response, "currency", message);
        Assert.That(await CountExpensesAsync(Me), Is.Zero);
    }

    // TC-EXP-020: the API has no defaults. Each required field missing, one at a time; a control first.
    [TestCase("amount", "Amount is required.")]
    [TestCase("currency", "Currency is required.")]
    [TestCase("date", "Date is required.")]
    [TestCase("categoryId", "Category is required.")]
    [TestCase("paymentMethod", "Payment method is required.")]
    public async Task A_missing_required_field_is_rejected(string field, string message)
    {
        var food = await CategoryIdAsync(Me, "Food");
        Assert.That((await AddExpenseAsync(Me, Body(food))).Status, Is.EqualTo(201), "Control: the complete request works");
        var body = Body(food);
        body.Remove(field);

        var response = await AddExpenseAsync(Me, body);

        await AssertRejectedAsync(response, field, message);
        Assert.That(await CountExpensesAsync(Me), Is.EqualTo(1));
    }

    [Test]
    public async Task An_unknown_payment_method_is_rejected()
    {
        var food = await CategoryIdAsync(Me, "Food");

        var response = await AddExpenseAsync(Me, Body(food, paymentMethod: "Crypto"));

        await AssertRejectedAsync(response, "paymentMethod", PaymentMethodMessage);
        Assert.That(await CountExpensesAsync(Me), Is.Zero);
    }

    // TC-EXP-021: an archived category, account or card cannot be used; the active ones can.
    [Test]
    public async Task An_archived_category_account_or_card_is_rejected_and_the_active_ones_are_accepted()
    {
        var travel = await CategoryIdAsync(Me, "Travel");
        var food = await CategoryIdAsync(Me, "Food");
        var uc = await AddOkAsync(Me, Bank(UniqueName(), UcDomestic));
        var inAccount = await AddOkAsync(Me, Bank(UniqueName(), InDomestic));
        var card = await AddCardOkAsync(Me, uc, Card("Visa", "4821"));
        Assert.That((await AddExpenseAsync(Me, Body(food, accountId: uc, cardId: card))).Status, Is.EqualTo(201), "Control: active ones");
        await ArchiveCategoryAsync(Me, travel);
        Assert.That((await PostActionAsync(Me, inAccount, "archive")).Status, Is.EqualTo(204));
        Assert.That((await CardActionAsync(Me, card, "archive")).Status, Is.EqualTo(204));

        var category = await AddExpenseAsync(Me, Body(travel));
        var account = await AddExpenseAsync(Me, Body(food, accountId: inAccount));
        var archivedCard = await AddExpenseAsync(Me, Body(food, accountId: uc, cardId: card));

        await AssertRejectedAsync(category, "categoryId", "This category is archived.");
        await AssertRejectedAsync(account, "accountId", "This account is archived.");
        await AssertRejectedAsync(archivedCard, "cardId", "This card is archived.");
        Assert.That(await CountExpensesAsync(Me), Is.EqualTo(1));
    }
}
