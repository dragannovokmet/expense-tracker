using System.Globalization;

using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Planned;

/// <summary>Paying a planned item through the expense form, and what the expense then shows (US-PLN-02).</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class PlannedPayTests : PlannedUiTestBase
{
    private PayPlannedPage pay = null!;
    private ExpenseDetailsPage details = null!;

    [SetUp]
    public void CreatePages()
    {
        pay = new PayPlannedPage(Page);
        details = new ExpenseDetailsPage(Page);
    }

    // TC-PLN-014, state transitions: the form has the values of the item, and saving makes one linked expense.
    [Test]
    [Property("TestCase", "TC-PLN-014")]
    public Task Paying_makes_one_linked_expense() => InTheCurrentMonthAsync(async month =>
    {
        var bills = await CategoryIdAsync("Bills");
        var account = await Accounts.AddBankAccountAsync("UC", AccountsApi.UniCredit);
        var card = await Accounts.AddCardAsync(account, "Visa", "4821");
        var kasko = await Planned.AddAsync(new
        {
            month,
            description = "Kasko insurance",
            amount = 122.54m,
            currency = "BAM",
            categoryId = bills,
            paymentMethod = "Card",
            accountId = account,
            cardId = card,
            note = "Mobile banking",
        });
        await Planned.AddAsync(month, "Rent", 500m, bills);
        await Planned.AddAsync(month, "Gym", 40m, bills);
        await Plan.GotoAsync(month);

        var before = LocalNow();
        await Plan.Row("Kasko insurance").Pay.ClickAsync();
        await pay.ShownAsync();

        await Expect(pay.Form.Amount).ToHaveValueAsync("122.54");
        await Expect(pay.Form.Currency).ToHaveValueAsync("BAM");
        await Expect(pay.Form.Category).ToHaveValueAsync(bills.ToString());
        await Expect(pay.Form.PaymentMethod).ToHaveValueAsync("Card");
        await Expect(pay.Form.Account).ToHaveValueAsync(account.ToString());
        await Expect(pay.Form.Card).ToHaveValueAsync(card.ToString());
        await Expect(pay.Form.Description).ToHaveValueAsync("Kasko insurance");
        await Expect(pay.Form.Note).ToHaveValueAsync("Mobile banking");
        await Expect(pay.Form.Merchant).ToHaveValueAsync("");
        var shownDate = DateTime.Parse(await pay.Form.DateAndTime.InputValueAsync(), CultureInfo.InvariantCulture);
        Assert.That(shownDate, Is.InRange(before.AddMinutes(-1), LocalNow().AddMinutes(1)), "The date is now.");

        await pay.Form.Amount.FillAsync("124.10");
        await pay.Form.SaveButton.ClickAsync();

        // The plan of the month of the item opens.
        await Expect(Page).ToHaveURLAsync($"{TestSettings.WebBaseUrl}/planned?month={month}");
        await Plan.ShownAsync();
        var row = Plan.Row("Kasko insurance");
        await Expect(row.State).ToHaveTextAsync("Paid");
        await Expect(row.Amount).ToHaveTextAsync("KM 122.54");
        await Expect(row.Paid).ToHaveTextAsync("KM 124.10");
        await Expect(Plan.Row("Rent").State).ToHaveTextAsync("Planned");
        var expense = (await Expenses.ListAsync()).Single();
        Assert.That(expense.Amount, Is.EqualTo(124.10m));
        Assert.That(expense.CardId, Is.EqualTo(card));

        // The date of yesterday is accepted (US-PLN-02/AC21).
        var yesterday = LocalNow().AddDays(-1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        await Plan.Row("Gym").Pay.ClickAsync();
        await pay.ShownAsync();
        await pay.Form.DateAndTime.FillAsync($"{yesterday}T12:00");
        await pay.Form.SaveButton.ClickAsync();

        await Plan.ShownAsync();
        await Expect(Plan.Row("Gym").State).ToHaveTextAsync("Paid");
        Assert.That((await Expenses.ListAsync()).Single(e => e.Description == "Gym").Date, Does.StartWith(yesterday));
    });

    // TC-PLN-014 and TC-PLN-015: the plan of the month of the item opens, also when it is not the current one.
    [Test]
    [Property("TestCase", "TC-PLN-014")]
    public async Task After_paying_an_item_of_another_month_its_plan_opens()
    {
        await Planned.AddAsync("2090-12", "Kasko insurance", 122.54m, await CategoryIdAsync("Bills"));
        await Plan.GotoAsync("2090-12");

        await Plan.Row("Kasko insurance").Pay.ClickAsync();
        await pay.ShownAsync();
        await Expect(pay.Month).ToHaveTextAsync("December 2090");
        await pay.Form.SaveButton.ClickAsync();

        await Plan.ShowsAsync("December 2090");
        await Expect(Plan.Row("Kasko insurance").State).ToHaveTextAsync("Paid");
    }

    // TC-PLN-015, state transitions: Cancel pays nothing, in the current and in a future month.
    [TestCase(false)]
    [TestCase(true)]
    [Property("TestCase", "TC-PLN-015")]
    public Task Cancel_pays_nothing_and_returns_to_the_plan(bool future) => InTheCurrentMonthAsync(async current =>
    {
        var month = future ? "2090-12" : current;
        await Planned.AddAsync(month, "Gym", 40m, await CategoryIdAsync("Bills"));
        await Plan.GotoAsync(month);
        await Plan.Row("Gym").Pay.ClickAsync();
        await pay.ShownAsync();

        await pay.Form.CancelButton.ClickAsync();

        await Expect(Page).ToHaveURLAsync($"{TestSettings.WebBaseUrl}/planned?month={month}");
        await Plan.ShownAsync();
        await Expect(Plan.Row("Gym").State).ToHaveTextAsync("Planned");
        Assert.That(await Expenses.ListAsync(), Is.Empty);
    });

    // TC-PLN-015, error guessing: a refused save keeps the form; today is the control.
    [Test]
    [Property("TestCase", "TC-PLN-015")]
    public async Task A_date_in_the_future_is_refused_and_the_form_stays_open()
    {
        var id = await Planned.AddAsync("2090-12", "Gym", 40m, await CategoryIdAsync("Bills"));
        await pay.GotoAsync(id);
        // Not tomorrow, so the test cannot fail around midnight.
        var later = LocalNow().AddDays(2).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        await pay.Form.DateAndTime.FillAsync($"{later}T12:00");

        await pay.Form.SaveButton.ClickAsync();

        await Expect(pay.Form.DateError).ToHaveTextAsync("Date cannot be in the future.");
        await Expect(Page).ToHaveURLAsync($"{TestSettings.WebBaseUrl}/planned/{id}/pay");
        Assert.That(await Expenses.ListAsync(), Is.Empty);

        await pay.Form.DateAndTime.FillAsync(LocalNow().AddMinutes(-1).ToString("yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture));
        await pay.Form.SaveButton.ClickAsync();

        await Plan.ShowsAsync("December 2090");
        await Expect(Plan.Row("Gym").State).ToHaveTextAsync("Paid");
    }

    // TC-PLN-016: the address of a paid or a skipped item (Back, a bookmark) offers no form.
    [TestCase(true, "This item is already paid.")]
    [TestCase(false, "This item is skipped.")]
    [Property("TestCase", "TC-PLN-016")]
    public async Task The_pay_address_of_an_item_that_cannot_be_paid_says_why(bool paid, string message)
    {
        var bills = await CategoryIdAsync("Bills");
        var id = await Planned.AddAsync("2090-12", "Gym", 40m, bills);
        await (paid ? Planned.PayAsync(id, 40m, bills) : Planned.SkipAsync(id));

        await Page.GotoAsync(PayPlannedPage.PathOf(id));

        await Expect(pay.Unavailable).ToHaveTextAsync(message, new() { Timeout = Timeouts.AppLoad });
        await Expect(pay.Form.Form).ToHaveCountAsync(0);
        await pay.BackLink.ClickAsync();
        await Plan.ShowsAsync("December 2090");
    }

    // TC-PLN-018, state transitions: deleting the expense returns the item to planned, also in a past month.
    [TestCase(false)]
    [TestCase(true)]
    [Property("TestCase", "TC-PLN-018")]
    public Task Deleting_the_expense_of_an_item_asks_and_returns_it_to_planned(bool past) =>
        InTheCurrentMonthAsync(async current =>
        {
            var month = past ? "2020-01" : current;
            var monthName = DateOnly.ParseExact($"{month}-01", "yyyy-MM-dd", CultureInfo.InvariantCulture)
                .ToString("MMMM yyyy", CultureInfo.InvariantCulture);
            var bills = await CategoryIdAsync("Bills");
            await Planned.PayAsync(await Planned.SeedAsync(month, "Kasko insurance", 122.54m, bills), 122.54m, bills);
            var expense = (await Expenses.ListAsync()).Single().Id;
            await details.GotoAsync(expense);

            await details.DeleteButton.ClickAsync();
            await Expect(details.Dialog.Message).ToHaveTextAsync(
                $"Delete this expense? Kasko insurance in the plan of {monthName} will be planned again.");
            await details.Dialog.CancelButton.ClickAsync();

            var items = await Planned.ItemsAsync(month);
            Assert.That(items.Single().GetProperty("state").GetString(), Is.EqualTo("Paid"));

            await details.DeleteButton.ClickAsync();
            await details.Dialog.ConfirmButton.ClickAsync();
            await Expect(Page).ToHaveURLAsync($"{TestSettings.WebBaseUrl}/expenses");
            Assert.That(await Expenses.StatusOfAsync(expense), Is.EqualTo(404));

            // Planned again, without a link, and it can be paid again.
            await Plan.GotoAsync(month);
            var row = Plan.Row("Kasko insurance");
            await Expect(row.State).ToHaveTextAsync("Planned");
            await Expect(row.Paid).ToHaveTextAsync("");
            await row.Pay.ClickAsync();
            await pay.ShownAsync();
            await pay.Form.SaveButton.ClickAsync();
            await Plan.ShownAsync();
            await Expect(row.State).ToHaveTextAsync("Paid");
        });

    // TC-PLN-018, control: an expense without a plan.
    [Test]
    [Property("TestCase", "TC-PLN-018")]
    public async Task Deleting_an_expense_without_a_plan_asks_the_usual_question()
    {
        var expense = await Expenses.AddAsync(10m, await CategoryIdAsync("Bills"));
        await details.GotoAsync(expense);

        await details.DeleteButton.ClickAsync();

        await Expect(details.Dialog.Message).ToHaveTextAsync("Delete this expense? This cannot be undone.");
    }

    // TC-PLN-020, error guessing: the pay form in two tabs.
    [Test]
    [Property("TestCase", "TC-PLN-020")]
    public async Task Paying_in_two_tabs_makes_one_expense()
    {
        var id = await Planned.AddAsync("2090-12", "Gym", 40m, await CategoryIdAsync("Bills"));
        await pay.GotoAsync(id);
        var secondTab = await Context.NewPageAsync();
        var second = new PayPlannedPage(secondTab);
        await second.GotoAsync(id);

        await pay.Form.SaveButton.ClickAsync();
        await Plan.ShowsAsync("December 2090");
        await second.Form.SaveButton.ClickAsync();

        await Expect(second.Form.FormError).ToHaveTextAsync("This item is already paid.");
        await Expect(second.Form.Form).ToBeVisibleAsync();
        Assert.That(await Expenses.ListAsync(), Has.Count.EqualTo(1));
    }

    // TC-PLN-021, decision table: what is archived is left out, with its message.
    [TestCase("category")]
    [TestCase("account")]
    [TestCase("card")]
    [TestCase("nothing")]
    [Property("TestCase", "TC-PLN-021")]
    public async Task An_archived_value_is_left_empty_with_a_message(string archived)
    {
        var travel = await CategoryIdAsync("Travel");
        var account = await Accounts.AddBankAccountAsync("UC", AccountsApi.UniCredit);
        var card = await Accounts.AddCardAsync(account, "Visa", "4821");
        var id = await Planned.AddAsync(new
        {
            month = "2090-12",
            description = "Flight",
            amount = 300m,
            currency = "BAM",
            categoryId = travel,
            paymentMethod = "Card",
            accountId = account,
            cardId = card,
        });
        await (archived switch
        {
            "category" => Categories.ArchiveAsync(travel),
            "account" => Accounts.ArchiveAccountAsync(account),
            "card" => Accounts.ArchiveCardAsync(card),
            _ => Task.CompletedTask,
        });

        await pay.GotoAsync(id);

        var form = pay.Form;
        await Expect(form.Category).ToHaveValueAsync(archived == "category" ? "" : travel.ToString());
        await Expect(form.Account).ToHaveValueAsync(archived == "account" ? "" : account.ToString());
        await Expect(form.Card).ToHaveValueAsync(archived is "account" or "card" ? "" : card.ToString());
        await ExpectMessageAsync(form.CategoryError,
            archived == "category" ? "This category is archived. Choose another one." : null);
        await ExpectMessageAsync(form.AccountError,
            archived == "account" ? "This account is archived. Choose another one or leave it empty." : null);
        await ExpectMessageAsync(form.CardError,
            archived == "card" ? "This card is archived. Choose another one or leave it empty." : null);

        // Only an empty required field is invalid. An empty account or card can be saved, so its message only
        // describes it.
        await ExpectInvalidAsync(form.Category, archived == "category");
        await ExpectInvalidAsync(form.Account, false);
        await ExpectInvalidAsync(form.Card, false);
        if (archived is "account" or "card")
        {
            await Expect(archived == "account" ? form.Account : form.Card).ToHaveAccessibleDescriptionAsync(
                $"This {archived} is archived. Choose another one or leave it empty.");
        }

        if (archived == "category")
        {
            await form.SaveButton.ClickAsync();
            await Expect(form.CategoryError).ToHaveTextAsync("Category is required.");
            await form.Category.SelectOptionAsync(new SelectOptionValue { Label = "Bills" });
        }
        else
        {
            // A save that fails for another reason does not take the message of an empty field with it.
            await form.Amount.FillAsync("0");
            await form.SaveButton.ClickAsync();
            await Expect(form.AmountError).ToHaveTextAsync("Amount must be greater than 0.");
            await ExpectMessageAsync(form.AccountError,
                archived == "account" ? "This account is archived. Choose another one or leave it empty." : null);
            await ExpectMessageAsync(form.CardError,
                archived == "card" ? "This card is archived. Choose another one or leave it empty." : null);
            await form.Amount.FillAsync("300");
        }

        await form.SaveButton.ClickAsync();

        await Plan.ShowsAsync("December 2090");
        await Expect(Plan.Row("Flight").State).ToHaveTextAsync("Paid");
        var expense = (await Expenses.ListAsync()).Single();
        Assert.That(expense.AccountId, Is.EqualTo(archived == "account" ? (Guid?)null : account));
        Assert.That(expense.CardId, Is.EqualTo(archived is "account" or "card" ? (Guid?)null : card));

        Task ExpectInvalidAsync(ILocator field, bool invalid) => invalid
            ? Expect(field).ToHaveAttributeAsync("aria-invalid", "true")
            : Expect(field).Not.ToHaveAttributeAsync("aria-invalid", "true");

        Task ExpectMessageAsync(ILocator field, string? message) =>
            message is null ? Expect(field).ToHaveCountAsync(0) : Expect(field).ToHaveTextAsync(message);
    }

    // TC-PLN-021: the message goes when another value is chosen.
    [Test]
    [Property("TestCase", "TC-PLN-021")]
    public async Task Choosing_another_account_removes_the_message()
    {
        var bills = await CategoryIdAsync("Bills");
        var archived = await Accounts.AddBankAccountAsync("UC", AccountsApi.UniCredit);
        var other = await Accounts.AddBankAccountAsync("Intesa", AccountsApi.Intesa);
        var id = await Planned.AddAsync(new
        {
            month = "2090-12",
            description = "Gym",
            amount = 40m,
            currency = "BAM",
            categoryId = bills,
            paymentMethod = "Card",
            accountId = archived,
        });
        await Accounts.ArchiveAccountAsync(archived);
        await pay.GotoAsync(id);
        await Expect(pay.Form.AccountError).ToBeVisibleAsync();

        await pay.Form.Account.SelectOptionAsync(other.ToString());

        await Expect(pay.Form.AccountError).ToHaveCountAsync(0);
    }

    // TC-PLN-022, equivalence partitions: the payment method of the form.
    [TestCase(null, "Card")]
    [TestCase("Cash", "Cash")]
    [TestCase("BankTransfer", "BankTransfer")]
    [Property("TestCase", "TC-PLN-022")]
    public async Task The_pay_form_takes_the_payment_method_of_the_item_or_Card(string? method, string shown)
    {
        var account = await Accounts.AddBankAccountAsync("UC", AccountsApi.UniCredit);
        var id = await Planned.AddAsync(new
        {
            month = "2090-12",
            description = "Gym",
            amount = 40m,
            currency = "BAM",
            categoryId = await CategoryIdAsync("Bills"),
            paymentMethod = method,
            accountId = method == "BankTransfer" ? account : (Guid?)null,
        });

        await pay.GotoAsync(id);

        await Expect(pay.Form.PaymentMethod).ToHaveValueAsync(shown);
        await Expect(pay.Form.Account).ToHaveValueAsync(method == "BankTransfer" ? account.ToString() : "");
        if (method == "BankTransfer")
        {
            await Expect(pay.Form.Card).ToHaveCountAsync(0);
        }
        else
        {
            await Expect(pay.Form.Card).ToHaveValueAsync("");
        }

        await Expect(pay.Form.Account).ToBeEnabledAsync(new() { Enabled = method != "Cash" });
    }

    // TC-PLN-023, error guessing: deleted while the pay form is open.
    [Test]
    [Property("TestCase", "TC-PLN-023")]
    public async Task Paying_an_item_that_was_deleted_says_so_and_links_to_the_plan()
    {
        var bills = await CategoryIdAsync("Bills");
        var id = await Planned.AddAsync("2090-12", "Gym", 10m, bills);
        await Planned.AddAsync("2090-12", "Rent", 20m, bills);
        await pay.GotoAsync(id);
        await Planned.DeleteAsync(id);

        await pay.Form.SaveButton.ClickAsync();

        await Expect(pay.Unavailable).ToHaveTextAsync("This planned item no longer exists. No expense was saved.");
        await Expect(pay.Form.Form).ToHaveCountAsync(0);
        await pay.BackLink.ClickAsync();
        await Plan.ShowsAsync("December 2090");
        await Expect(Plan.Descriptions).ToHaveTextAsync(["Rent"]);
        Assert.That(await Expenses.ListAsync(), Is.Empty);

        // Control: an item that exists.
        await Plan.Row("Rent").Pay.ClickAsync();
        await pay.ShownAsync();
        await pay.Form.SaveButton.ClickAsync();
        await Plan.ShownAsync();
        await Expect(Plan.Row("Rent").State).ToHaveTextAsync("Paid");
    }

    // TC-PLN-023: an address of an item that is not there.
    [Test]
    [Property("TestCase", "TC-PLN-023")]
    public async Task The_pay_address_of_an_item_that_is_not_there_says_so()
    {
        await Page.GotoAsync(PayPlannedPage.PathOf(Guid.NewGuid()));

        await Expect(pay.Unavailable)
            .ToHaveTextAsync("This planned item no longer exists.", new() { Timeout = Timeouts.AppLoad });
        await Expect(pay.Form.Form).ToHaveCountAsync(0);
    }

    // TC-PLN-024: the expense shows the item it paid.
    [Test]
    [Property("TestCase", "TC-PLN-024")]
    public async Task The_expense_shows_the_planned_item_it_paid()
    {
        var bills = await CategoryIdAsync("Bills");
        await Planned.PayAsync(await Planned.AddAsync("2090-12", "Kasko insurance", 122.54m, bills), 122.54m, bills);
        var paid = (await Expenses.ListAsync()).Single().Id;
        var other = await Expenses.AddAsync(10m, bills);

        // Control: an expense without a plan.
        await details.GotoAsync(other);
        await Expect(details.Planned).ToHaveCountAsync(0);

        await details.GotoAsync(paid);
        await Expect(details.Planned).ToHaveTextAsync("Planned: Kasko insurance (December 2090)");
        await details.PlannedLink.ClickAsync();

        await Plan.ShowsAsync("December 2090");
        await Expect(Plan.Row("Kasko insurance").State).ToHaveTextAsync("Paid");
    }

    // Not a test case of its own: the expense form is shared with paying, and Cancel of an expense still leads to the list.
    [TestCase(false)]
    [TestCase(true)]
    public async Task Cancel_of_an_ordinary_expense_leads_to_the_list(bool existing)
    {
        if (existing)
        {
            await details.GotoAsync(await Expenses.AddAsync(10m, await CategoryIdAsync("Bills")));
        }
        else
        {
            await pay.Form.GotoAsync();
        }

        await pay.Form.CancelButton.ClickAsync();

        await Expect(Page).ToHaveURLAsync($"{TestSettings.WebBaseUrl}/expenses");
    }

    private static DateTime LocalNow() =>
        TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow, "Europe/Sarajevo");
}
