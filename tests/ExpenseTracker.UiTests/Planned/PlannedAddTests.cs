
using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Planned;

/// <summary>US-PLN-01 on the page: adding an item with the form.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class PlannedAddTests : PlannedUiTestBase
{
    // TC-PLN-001: the item is added to the month shown, the page stays there, and nothing is spent.
    [Test]
    [Property("TestCase", "TC-PLN-001")]
    public async Task An_item_is_added_to_the_month_shown_and_the_page_stays_there()
    {
        var account = await Accounts.AddBankAccountAsync("UC", AccountsApi.UniCredit);
        await Accounts.AddCardAsync(account, "Visa", "4821");
        await SetLocalNowAsync(2090, 11, 17);
        await Plan.GotoAsync();
        await Plan.Next.ClickAsync();
        await Plan.ShowsAsync("December 2090");

        await Plan.AddLink.ClickAsync();
        await Form.ShownAsync();
        await Expect(Form.Month).ToHaveTextAsync("December 2090");
        await Form.FillAsync("Kasko insurance", "122.54", "Bills");
        await Form.ExpectedDate.FillAsync("2090-12-25");
        await PlannedFormPage.ChooseAsync(Form.PaymentMethod, "Card");
        await PlannedFormPage.ChooseAsync(Form.Account, "UC");
        await PlannedFormPage.ChooseAsync(Form.Card, "Visa (4821)");
        await Form.Note.FillAsync("Mobile banking");
        await Form.SaveButton.ClickAsync();

        await Plan.ShowsAsync("December 2090");
        await Expect(Plan.Descriptions).ToHaveTextAsync(["Kasko insurance"]);
        await Expect(Plan.Row("Kasko insurance").State).ToHaveTextAsync("Planned");
        var item = (await Planned.ItemsAsync("2090-12")).Single();
        Assert.Multiple(() =>
        {
            Assert.That(item.GetProperty("amount").GetDecimal(), Is.EqualTo(122.54m));
            Assert.That(item.GetProperty("currency").GetString(), Is.EqualTo("BAM"));
            Assert.That(item.GetProperty("expectedDate").GetString(), Is.EqualTo("2090-12-25"));
            Assert.That(item.GetProperty("paymentMethod").GetString(), Is.EqualTo("Card"));
            Assert.That(item.GetProperty("accountId").GetGuid(), Is.EqualTo(account));
            Assert.That(item.GetProperty("cardLast4").GetString(), Is.EqualTo("4821"));
            Assert.That(item.GetProperty("note").GetString(), Is.EqualTo("Mobile banking"));
        });
        Assert.That(await Planned.ItemsAsync("2090-11"), Is.Empty);
        Assert.That(await Planned.ItemsAsync("2091-01"), Is.Empty);
        var expenses = await Context.APIRequest.GetAsync($"{TestSettings.ApiBaseUrl}/api/expenses");
        Assert.That((await expenses.JsonAsync())!.Value.GetProperty("items").GetArrayLength(), Is.Zero);
    }

    // TC-PLN-002, equivalence partitions: what is required and what the form starts with.
    [Test]
    [Property("TestCase", "TC-PLN-002")]
    public async Task An_empty_form_names_what_is_missing()
    {
        await Form.GotoNewAsync("2090-12");

        await Expect(Form.Currency.Locator("option:checked")).ToHaveTextAsync("KM");
        await Expect(Form.PaymentMethod).ToHaveValueAsync("");

        await Form.SaveButton.ClickAsync();

        await Expect(Form.DescriptionError).ToHaveTextAsync("Description is required.");
        await Expect(Form.AmountError).ToHaveTextAsync("Amount is required.");
        await Expect(Form.CategoryError).ToHaveTextAsync("Category is required.");

        await Form.Description.FillAsync("   ");
        await Form.SaveButton.ClickAsync();

        await Expect(Form.DescriptionError).ToHaveTextAsync("Description is required.");
        Assert.That(await Planned.ItemsAsync("2090-12"), Is.Empty);

        // Control: the three required fields are enough.
        await Form.FillAsync("Kasko insurance", "122.54", "Bills");
        await Form.SaveButton.ClickAsync();

        await Plan.ShowsAsync("December 2090");
        await Expect(Plan.Descriptions).ToHaveTextAsync(["Kasko insurance"]);
    }

    // TC-PLN-003, boundary values: the first day of the next month is refused, the last day of the month is not.
    [Test]
    [Property("TestCase", "TC-PLN-003")]
    public async Task A_date_outside_the_planned_month_is_refused()
    {
        await Form.GotoNewAsync("2090-12");
        await Form.FillAsync("Kasko insurance", "122.54", "Bills");
        await Form.ExpectedDate.FillAsync("2091-01-01");

        await Form.SaveButton.ClickAsync();

        await Expect(Form.DateError).ToHaveTextAsync("The date must be in the planned month.");
        Assert.That(await Planned.ItemsAsync("2090-12"), Is.Empty);

        await Form.ExpectedDate.FillAsync("2090-12-31");
        await Form.SaveButton.ClickAsync();

        await Plan.ShowsAsync("December 2090");
        Assert.That((await Planned.ItemsAsync("2090-12")).Single().GetProperty("expectedDate").GetString(),
            Is.EqualTo("2090-12-31"));
    }

    // TC-PLN-004, equivalence partitions: a comma and a point are both saved exactly.
    [TestCase("122,54")]
    [TestCase("122.54")]
    [Property("TestCase", "TC-PLN-004")]
    public async Task An_amount_with_a_decimal_comma_or_point_is_saved_exactly(string text)
    {
        await Form.GotoNewAsync("2090-12");
        await Form.FillAsync("Kasko insurance", text, "Bills");

        await Form.SaveButton.ClickAsync();

        await Plan.ShowsAsync("December 2090");
        await Expect(Plan.Row("Kasko insurance").Amount).ToHaveTextAsync("KM 122.54");
    }

    // TC-PLN-004, boundary values and equivalence partitions: a rejected amount is explained and nothing is saved.
    [TestCase("0", "Amount must be greater than 0.")]
    [TestCase("1,000", "Amount can have at most 2 decimals.")]
    [TestCase("abc", "Amount is not a valid number.")]
    [Property("TestCase", "TC-PLN-004")]
    public async Task A_rejected_amount_is_explained(string text, string message)
    {
        await Form.GotoNewAsync("2090-12");
        await Form.FillAsync("Kasko insurance", "1", "Bills");
        await Form.PasteAmountAsync(text);

        await Form.SaveButton.ClickAsync();

        await Expect(Form.AmountError).ToHaveTextAsync(message);
        Assert.That(await Planned.ItemsAsync("2090-12"), Is.Empty);
    }

    // TC-PLN-006, decision table: without a payment method there is no account and no card.
    [Test]
    [Property("TestCase", "TC-PLN-006")]
    public async Task Account_and_card_need_a_payment_method()
    {
        var account = await Accounts.AddBankAccountAsync("UC", AccountsApi.UniCredit);
        await Accounts.AddCardAsync(account, "Visa", "4821");
        await Form.GotoNewAsync("2090-12");

        await Expect(Form.Account).ToBeDisabledAsync();
        await Expect(Form.Card).ToBeDisabledAsync();

        await PlannedFormPage.ChooseAsync(Form.PaymentMethod, "Card");
        await PlannedFormPage.ChooseAsync(Form.Card, "Visa (4821)");

        await Expect(Form.Account).ToHaveValueAsync(account.ToString());

        await PlannedFormPage.ChooseAsync(Form.PaymentMethod, "Not chosen");

        await Expect(Form.Account).ToBeDisabledAsync();
        await Expect(Form.Account).ToHaveValueAsync("");
        await Expect(Form.Card).ToBeDisabledAsync();
        await Expect(Form.Card).ToHaveValueAsync("");
    }

    // TC-PLN-007, decision table: archived values are not offered; the active ones are (control).
    [Test]
    [Property("TestCase", "TC-PLN-007")]
    public async Task Archived_values_are_not_offered_for_a_new_item()
    {
        var active = await Accounts.AddBankAccountAsync("UC", AccountsApi.UniCredit);
        await Accounts.AddCardAsync(active, "Visa", "5000");
        await Accounts.ArchiveCardAsync(await Accounts.AddCardAsync(active, "Visa", "4821"));
        await Accounts.ArchiveAccountAsync(await Accounts.AddBankAccountAsync("IN", AccountsApi.Intesa));
        await Categories.ArchiveAsync(await CategoryIdAsync("Travel"));
        await Form.GotoNewAsync("2090-12");
        await PlannedFormPage.ChooseAsync(Form.PaymentMethod, "Card");

        var categories = await ExpenseFormPage.OptionsOfAsync(Form.Category);

        Assert.That(categories, Does.Contain("Bills").And.None.Contains("Travel"));
        Assert.That(await ExpenseFormPage.OptionsOfAsync(Form.Account), Is.EqualTo(new[] { "Not chosen", "UC" }));
        Assert.That(await ExpenseFormPage.OptionsOfAsync(Form.Card), Is.EqualTo(new[] { "Not chosen", "Visa (5000)" }));
    }

    // TC-PLN-009, error guessing: a double click sends one request and plans one item.
    [Test]
    [Property("TestCase", "TC-PLN-009")]
    public async Task A_double_click_on_Save_plans_one_item()
    {
        await Form.GotoNewAsync("2090-12");
        await Form.FillAsync("Kasko insurance", "122.54", "Bills");
        var held = new TaskCompletionSource<IRoute>(TaskCreationOptions.RunContinuationsAsynchronously);
        var saves = 0;
        await Page.RouteAsync("**/api/planned-expenses", async route =>
        {
            if (route.Request.Method == "POST" && Interlocked.Increment(ref saves) == 1)
            {
                held.SetResult(route);
            }
            else
            {
                await route.ContinueAsync();
            }
        });

        await Form.SaveButton.DblClickAsync();
        // With a limit: a page that sends no request must fail the test, not hang it.
        var first = await held.Task.WaitAsync(TimeSpan.FromMilliseconds(Timeouts.AppLoad));
        await Expect(Form.SaveButton).ToBeDisabledAsync();
        await first.ContinueAsync();

        await Plan.ShowsAsync("December 2090");
        Assert.That(Volatile.Read(ref saves), Is.EqualTo(1), "The second click must not send a request.");
        Assert.That(await Planned.ItemsAsync("2090-12"), Has.Count.EqualTo(1));
    }

    // Not a test case of its own: the form needs the lists, and a failure to load them is not an empty form.
    [Test]
    public async Task A_form_that_cannot_be_loaded_says_so_and_Try_again_shows_it()
    {
        var failing = true;
        await Page.RouteAsync("**/api/categories?**", route => failing
            ? route.FulfillAsync(new() { Status = 500, Body = "{}", ContentType = "application/json" })
            : route.ContinueAsync());

        await Page.GotoAsync(PlannedFormPage.NewAddress("2090-12"));

        await Expect(Form.LoadError)
            .ToContainTextAsync("Could not load the data for the form. Try again.", new() { Timeout = Timeouts.AppLoad });
        await Expect(Form.Form).ToHaveCountAsync(0);

        failing = false;
        await Form.RetryButton.ClickAsync();

        await Form.ShownAsync();
    }

    // Not a test case of its own: the browser reports a half-typed date as empty, and the item must not be saved
    // without the date the user believes is there.
    [Test]
    public async Task A_half_typed_date_is_not_saved_as_no_date()
    {
        await Form.GotoNewAsync("2090-12");
        await Form.FillAsync("Kasko insurance", "122.54", "Bills");
        await Form.ExpectedDate.FocusAsync();
        await Page.Keyboard.TypeAsync("12");
        Assert.That(await Form.ExpectedDate.EvaluateAsync<bool>("e => e.validity.badInput"), Is.True,
            "Setup: the date must be half typed.");

        await Form.SaveButton.ClickAsync();

        await Expect(Form.DateError).ToHaveTextAsync("Expected date is not a valid date.");
        Assert.That(await Planned.ItemsAsync("2090-12"), Is.Empty);

        // Control: the whole date is accepted.
        await Form.ExpectedDate.FillAsync("2090-12-25");
        await Form.SaveButton.ClickAsync();

        await Plan.ShowsAsync("December 2090");
        Assert.That((await Planned.ItemsAsync("2090-12")).Single().GetProperty("expectedDate").GetString(),
            Is.EqualTo("2090-12-25"));
    }

    // US-PLN-05/AC3: the plan offers no Add in a past month, but the address can still be typed.
    [Test]
    public async Task Adding_to_a_past_month_by_its_address_is_refused()
    {
        await Form.GotoNewAsync("2020-01");
        await Form.FillAsync("Kasko insurance", "122.54", "Bills");

        await Form.SaveButton.ClickAsync();

        await Expect(Form.FormError).ToHaveTextAsync("This month is closed.");
        Assert.That(await Planned.ItemsAsync("2020-01"), Is.Empty);
    }
}
