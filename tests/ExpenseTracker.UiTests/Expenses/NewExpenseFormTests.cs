using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Expenses;

/// <summary>The new expense form: defaults, amount, texts, currency and saving (US-EXP-01).</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class NewExpenseFormTests : ExpensesUiTestBase
{
    private const string AmountTooManyDecimals = "Amount can have at most 2 decimals.";
    private const string AmountNotValid = "Amount is not a valid number.";

    private static readonly string ExpensesUrl = $"{TestSettings.WebBaseUrl}/expenses";

    // Smoke: the whole way of a user: open the form, fill the minimum, save, find the expense at the top of the list.
    [Test]
    [Category("Smoke")]
    [Property("TestCase", "TC-EXP-001")]
    public async Task A_new_expense_is_saved_and_is_the_first_row_of_the_list()
    {
        var food = await CategoryIdAsync("Food");
        await Expenses.AddAsync(10.00m, food, date: "2026-01-10T12:00");
        await Expenses.AddAsync(20.00m, food, date: "2026-01-11T12:00");
        var form = new ExpenseFormPage(Page);
        var list = new ExpensesPage(Page);
        await form.GotoAsync();

        await form.FillAsync("35.58", "Food");
        await form.SaveButton.ClickAsync();

        await Expect(Page).ToHaveURLAsync(ExpensesUrl);
        await Expect(list.Rows).ToHaveCountAsync(3);
        await Expect(list.Rows.First.GetByTestId("expense-amount")).ToHaveTextAsync("KM 35.58");
        await Expect(list.Rows.First.GetByTestId("expense-category")).ToHaveTextAsync("Food");
        var saved = (await Expenses.ListAsync()).First();
        Assert.That(saved.Amount, Is.EqualTo(35.58m));
        Assert.That(saved.CategoryId, Is.EqualTo(food));
    }

    // The default date is "now" in the user's time zone, computed by the test itself before and after opening the form,
    // so the test cannot fail at midnight or at the change of a minute.
    [Test]
    [Property("TestCase", "TC-EXP-002")]
    public async Task The_form_starts_with_todays_date_and_time_in_KM_paid_by_card()
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Sarajevo");
        var form = new ExpenseFormPage(Page);

        var before = TimeZoneInfo.ConvertTime(DateTime.UtcNow, TimeZoneInfo.Utc, zone);
        await form.GotoAsync();
        var after = TimeZoneInfo.ConvertTime(DateTime.UtcNow, TimeZoneInfo.Utc, zone);

        var shown = DateTime.ParseExact(await form.DateAndTime.InputValueAsync(), "yyyy-MM-ddTHH:mm", System.Globalization.CultureInfo.InvariantCulture);
        Assert.That(shown, Is.InRange(new DateTime(before.Year, before.Month, before.Day, before.Hour, before.Minute, 0), after));
        await Expect(form.Currency).ToHaveValueAsync("BAM");
        await Expect(form.Currency.Locator("option:checked")).ToHaveTextAsync("KM");
        await Expect(form.PaymentMethod.Locator("option:checked")).ToHaveTextAsync("Card");
    }

    // Every field is saved and shown again. The note has 1000 characters, line breaks and local letters.
    [Test]
    [Property("TestCase", "TC-EXP-003")]
    public async Task All_fields_are_saved_and_shown_in_the_details()
    {
        var food = await CategoryIdAsync("Food");
        var account = await Accounts.AddBankAccountAsync("UC", AccountsApi.UniCredit);
        await Accounts.AddCardAsync(account, "Visa", "4821");
        // 99 lines of 10 characters and a last line of 10: 1000 characters, not ending in a line break (the API trims the ends).
        var note = string.Concat(Enumerable.Repeat("Šđčćž abc\n", 99)) + "Šđčćž abc!";
        var form = new ExpenseFormPage(Page);
        await form.GotoAsync();

        await form.FillAsync("35.58", "Food");
        await form.Merchant.FillAsync("Bingo");
        await form.Description.FillAsync("Kasko osiguranje – Golf");
        await form.Note.FillAsync(note);
        await form.PaymentMethod.SelectOptionAsync("Card");
        await form.Account.SelectOptionAsync(new SelectOptionValue { Label = "UC" });
        await form.Card.SelectOptionAsync(new SelectOptionValue { Label = "Visa (4821)" });
        await form.SaveButton.ClickAsync();
        await Expect(Page).ToHaveURLAsync(ExpensesUrl);

        var saved = (await Expenses.ListAsync()).Single();
        Assert.That(saved.CategoryId, Is.EqualTo(food));
        Assert.That(saved.Merchant, Is.EqualTo("Bingo"));
        Assert.That(saved.Description, Is.EqualTo("Kasko osiguranje – Golf"));
        Assert.That(saved.Note, Is.EqualTo(note));
        Assert.That(saved.AccountId, Is.EqualTo(account));
        Assert.That(saved.CardId, Is.Not.Null);

        var details = new ExpenseDetailsPage(Page);
        await details.GotoAsync(saved.Id);
        await Expect(details.Form.Amount).ToHaveValueAsync("35.58");
        await Expect(details.Form.Merchant).ToHaveValueAsync("Bingo");
        await Expect(details.Form.Description).ToHaveValueAsync("Kasko osiguranje – Golf");
        await Expect(details.Form.Note).ToHaveValueAsync(note);
        await Expect(details.Form.Account.Locator("option:checked")).ToHaveTextAsync("UC");
        await Expect(details.Form.Card.Locator("option:checked")).ToHaveTextAsync("Visa (4821)");
    }

    // BVA: the form says why a value outside the limits is rejected.
    [TestCase("0", "Amount must be greater than 0.")]
    [TestCase("-0.01", "Amount must be greater than 0.")]
    [TestCase("1000000.00", "Amount can be at most 999,999.99.")]
    [Property("TestCase", "TC-EXP-004")]
    public async Task An_amount_outside_the_limits_is_rejected_and_nothing_is_saved(string amount, string message)
    {
        var form = new ExpenseFormPage(Page);
        await form.GotoAsync();

        await form.FillAsync(amount, "Food");
        await form.SaveButton.ClickAsync();

        await Expect(form.AmountError).ToHaveTextAsync(message);
        Assert.That(await Expenses.ListAsync(), Is.Empty);
    }

    // BVA: a value on the limit is accepted and kept exactly.
    [TestCase("0.01")]
    [TestCase("999999.99")]
    [Property("TestCase", "TC-EXP-004")]
    public async Task An_amount_on_the_limit_is_accepted_and_kept_exactly(string amount)
    {
        var form = new ExpenseFormPage(Page);
        await form.GotoAsync();

        await form.FillAsync(amount, "Food");
        await form.SaveButton.ClickAsync();

        await Expect(Page).ToHaveURLAsync(ExpensesUrl);
        Assert.That((await Expenses.ListAsync()).Single().Amount, Is.EqualTo(decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture)));
    }

    // Positive control of the same level: with a category the same form is saved.
    [Test]
    [Property("TestCase", "TC-EXP-011")]
    public async Task Category_is_required_and_the_form_is_saved_when_one_is_chosen()
    {
        var form = new ExpenseFormPage(Page);
        await form.GotoAsync();
        await form.Amount.FillAsync("10");

        await form.SaveButton.ClickAsync();

        await Expect(form.CategoryError).ToHaveTextAsync("Category is required.");
        Assert.That(await Expenses.ListAsync(), Is.Empty);

        await form.Category.SelectOptionAsync(new SelectOptionValue { Label = "Food" });
        await form.SaveButton.ClickAsync();

        await Expect(Page).ToHaveURLAsync(ExpensesUrl);
        Assert.That(await Expenses.ListAsync(), Has.Count.EqualTo(1));
    }

    // BVA: the field stops accepting characters at the limit, so a longer text cannot be typed. The character at the limit is a
    // local letter, which is one character, not two.
    [Test]
    [Property("TestCase", "TC-EXP-012")]
    public async Task Texts_stop_at_their_limits_and_the_text_at_the_limit_is_saved()
    {
        var merchant = new string('a', 99) + "č";
        var description = new string('b', 99) + "š";
        var note = new string('c', 999) + "ž";
        var form = new ExpenseFormPage(Page);
        await form.GotoAsync();
        await form.FillAsync("10", "Food");

        await form.Merchant.PressSequentiallyAsync(merchant + "x");
        await form.Description.PressSequentiallyAsync(description + "x");
        await form.Note.FillAsync(note);
        await form.Note.PressSequentiallyAsync("x");

        await Expect(form.Merchant).ToHaveValueAsync(merchant);
        await Expect(form.Description).ToHaveValueAsync(description);
        await Expect(form.Note).ToHaveValueAsync(note);

        await form.SaveButton.ClickAsync();
        await Expect(Page).ToHaveURLAsync(ExpensesUrl);
        var saved = (await Expenses.ListAsync()).Single();
        Assert.That(saved.Merchant, Is.EqualTo(merchant));
        Assert.That(saved.Description, Is.EqualTo(description));
        Assert.That(saved.Note, Is.EqualTo(note));
    }

    // A merchant of spaces only means no merchant.
    [Test]
    [Property("TestCase", "TC-EXP-012")]
    public async Task A_merchant_of_spaces_only_is_saved_as_no_merchant()
    {
        var form = new ExpenseFormPage(Page);
        await form.GotoAsync();
        await form.FillAsync("10", "Food");

        await form.Merchant.FillAsync("     ");
        await form.SaveButton.ClickAsync();

        await Expect(Page).ToHaveURLAsync(ExpensesUrl);
        Assert.That((await Expenses.ListAsync()).Single().Merchant, Is.Null.Or.Empty);
    }

    // EG: a double click on Save must not create two expenses. The API cannot tell (two coffees of 2 KM are two expenses),
    // so the form is the only protection. The answer of the server is slowed down, so the second click comes while it saves.
    [Test]
    [Property("TestCase", "TC-EXP-013")]
    public async Task A_double_click_on_Save_creates_one_expense()
    {
        var form = new ExpenseFormPage(Page);
        await form.GotoAsync();
        await form.FillAsync("35.58", "Food");
        await Page.RouteAsync(new Regex(@"/api/expenses$"), async route =>
        {
            await Task.Delay(1000);
            await route.ContinueAsync();
        });

        await form.SaveButton.DblClickAsync();

        await Expect(Page).ToHaveURLAsync(ExpensesUrl);
        await Expect(new ExpensesPage(Page).Rows).ToHaveCountAsync(1);
        Assert.That(await Expenses.ListAsync(), Has.Count.EqualTo(1));
    }

    // EP: an expense in a foreign currency stays in that currency, also on an account in another currency (a card abroad).
    [Test]
    [Property("TestCase", "TC-EXP-014")]
    public async Task An_expense_in_EUR_is_saved_and_shown_in_EUR_also_from_a_KM_account()
    {
        var account = await Accounts.AddBankAccountAsync("UC", AccountsApi.UniCredit);
        var form = new ExpenseFormPage(Page);
        var list = new ExpensesPage(Page);
        await form.GotoAsync();

        await form.FillAsync("15", "Food");
        await form.Currency.SelectOptionAsync("EUR");
        await form.Account.SelectOptionAsync(new SelectOptionValue { Label = "UC" });
        await form.SaveButton.ClickAsync();

        await Expect(Page).ToHaveURLAsync(ExpensesUrl);
        await Expect(list.Rows.First.GetByTestId("expense-amount")).ToHaveTextAsync("EUR 15.00");
        var saved = (await Expenses.ListAsync()).Single();
        Assert.That(saved.Currency, Is.EqualTo("EUR"));
        Assert.That(saved.Amount, Is.EqualTo(15m));
        Assert.That(saved.AccountId, Is.EqualTo(account));
    }

    // EP: a decimal comma and a decimal point are both accepted; the stored value is the same.
    [TestCase("35,58", "35.58")]
    [TestCase("35.58", "35.58")]
    [TestCase(" 35,58 ", "35.58")]
    [TestCase("35,5", "35.5")]
    [TestCase("35", "35")]
    [Property("TestCase", "TC-EXP-015")]
    public async Task A_decimal_comma_and_a_decimal_point_are_both_accepted(string text, string stored)
    {
        var form = new ExpenseFormPage(Page);
        await form.GotoAsync();

        await form.FillAsync(text, "Food");
        await form.SaveButton.ClickAsync();

        await Expect(Page).ToHaveURLAsync(ExpensesUrl);
        Assert.That((await Expenses.ListAsync()).Single().Amount, Is.EqualTo(decimal.Parse(stored, System.Globalization.CultureInfo.InvariantCulture)));
    }

    // BVA: a third decimal cannot be typed, with a point or a comma.
    [TestCase("10.55")]
    [TestCase("10,55")]
    [Property("TestCase", "TC-EXP-016")]
    public async Task A_third_decimal_cannot_be_typed(string text)
    {
        var form = new ExpenseFormPage(Page);
        await form.GotoAsync();

        await form.Amount.PressSequentiallyAsync(text + "9");

        await Expect(form.Amount).ToHaveValueAsync(text);
    }

    // EG: a pasted value is not cut (that would hide a typo): it is reported and nothing is saved. The paste is a real
    // one (clipboard and Ctrl+V), because typing and pasting are different events in the browser.
    [Test]
    [Property("TestCase", "TC-EXP-017")]
    public async Task A_pasted_third_decimal_is_reported_and_not_cut()
    {
        var form = new ExpenseFormPage(Page);
        await form.GotoAsync();
        await form.Category.SelectOptionAsync(new SelectOptionValue { Label = "Food" });

        await form.PasteAmountAsync("10.555");
        await form.SaveButton.ClickAsync();

        await Expect(form.AmountError).ToHaveTextAsync(AmountTooManyDecimals);
        Assert.That(await Expenses.ListAsync(), Is.Empty);

        await form.Amount.FillAsync("10.55");
        await form.SaveButton.ClickAsync();

        await Expect(Page).ToHaveURLAsync(ExpensesUrl);
        Assert.That((await Expenses.ListAsync()).Single().Amount, Is.EqualTo(10.55m));
    }

    // EG: a thousands separator is never misread (never saved as 1234, 1.23 or 1.00). Only the digits are accepted.
    [TestCase("1.234", AmountTooManyDecimals)]
    [TestCase("1,234", AmountTooManyDecimals)]
    [TestCase("1.000", AmountTooManyDecimals)]
    [TestCase("1,000", AmountTooManyDecimals)]
    [TestCase("1 000", AmountNotValid)]
    [TestCase("1.234,56", AmountNotValid)]
    [TestCase("1,234.56", AmountNotValid)]
    [TestCase("1 234,56", AmountNotValid)]
    [Property("TestCase", "TC-EXP-018")]
    public async Task A_thousands_separator_is_rejected_and_never_misread(string text, string message)
    {
        var form = new ExpenseFormPage(Page);
        await form.GotoAsync();

        await form.Category.SelectOptionAsync(new SelectOptionValue { Label = "Food" });
        await form.PasteAmountAsync(text);
        await form.SaveButton.ClickAsync();

        await Expect(form.AmountError).ToHaveTextAsync(message);
        Assert.That(await Expenses.ListAsync(), Is.Empty);
    }

    // The control of TC-EXP-018: a thousand written without a separator is accepted.
    [Test]
    [Property("TestCase", "TC-EXP-018")]
    public async Task A_thousand_written_without_a_separator_is_accepted()
    {
        var form = new ExpenseFormPage(Page);
        await form.GotoAsync();

        await form.FillAsync("1000", "Food");
        await form.SaveButton.ClickAsync();

        await Expect(Page).ToHaveURLAsync(ExpensesUrl);
        Assert.That((await Expenses.ListAsync()).Single().Amount, Is.EqualTo(1000m));
    }

    // EG: text that is not an amount. Empty is "required", the rest "not a valid number" (Arabic digits are not digits here).
    [TestCase("", "Amount is required.")]
    [TestCase("abc", AmountNotValid)]
    [TestCase("35..5", AmountNotValid)]
    [TestCase("35,5,1", AmountNotValid)]
    [TestCase("1e3", AmountNotValid)]
    [TestCase("+5", AmountNotValid)]
    [TestCase("٣٥", AmountNotValid)]
    [TestCase(".5", AmountNotValid)]
    [TestCase("35.", AmountNotValid)]
    [Property("TestCase", "TC-EXP-019")]
    public async Task Text_that_is_not_an_amount_is_rejected(string text, string message)
    {
        var form = new ExpenseFormPage(Page);
        await form.GotoAsync();

        await form.FillAsync(text, "Food");
        await form.SaveButton.ClickAsync();

        await Expect(form.AmountError).ToHaveTextAsync(message);
        Assert.That(await Expenses.ListAsync(), Is.Empty);
    }
}
