using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Planned;

/// <summary>US-PLN-05 on the page: changing an item with the form.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class PlannedChangeTests : PlannedUiTestBase
{
    // TC-PLN-051, equivalence partitions: in a past month only the note is open, and it is saved.
    [Test]
    [Property("TestCase", "TC-PLN-051")]
    public async Task In_a_past_month_only_the_note_can_be_changed()
    {
        await Planned.SeedAsync("2020-01", "Kasko insurance", 122.54m, await CategoryIdAsync("Bills"));
        await Plan.GotoAsync("2020-01");
        await Expect(Plan.AddLink).ToHaveCountAsync(0);

        await Plan.EditLink("Kasko insurance").ClickAsync();
        await Form.ShownAsync();

        foreach (var field in new[]
        {
            Form.Description, Form.Amount, Form.Currency, Form.Category, Form.ExpectedDate, Form.PaymentMethod,
            Form.Account, Form.Card,
        })
        {
            await Expect(field).ToBeDisabledAsync();
        }

        await Form.Note.FillAsync("Paid at the counter");
        await Form.SaveButton.ClickAsync();

        await Plan.ShowsAsync("January 2020");
        var item = (await Planned.ItemsAsync("2020-01")).Single();
        Assert.That(item.GetProperty("note").GetString(), Is.EqualTo("Paid at the counter"));
        Assert.That(item.GetProperty("amount").GetDecimal(), Is.EqualTo(122.54m));
    }

    // TC-PLN-055, error guessing: the second of two tabs cannot overwrite the first; after Reload it can save.
    [Test]
    [Property("TestCase", "TC-PLN-055")]
    public async Task The_second_save_from_two_tabs_is_rejected()
    {
        var id = await Planned.AddAsync("2090-12", "Kasko insurance", 122.54m, await CategoryIdAsync("Bills"));
        await Form.GotoAsync(id);
        var secondPage = await Context.NewPageAsync();
        var second = new PlannedFormPage(secondPage);
        await second.GotoAsync(id);

        await Form.Amount.FillAsync("130.00");
        await Form.SaveButton.ClickAsync();
        await Plan.ShowsAsync("December 2090");
        await second.Note.FillAsync("x");
        await second.SaveButton.ClickAsync();

        await Expect(second.FormError).ToContainTextAsync("This item was changed in the meantime. Reload it.");
        var item = (await Planned.ItemsAsync("2090-12")).Single();
        Assert.That(item.GetProperty("amount").GetDecimal(), Is.EqualTo(130.00m));
        Assert.That(item.GetProperty("note").GetString(), Is.Empty);

        await second.ReloadButton.ClickAsync();
        await Expect(second.Amount).ToHaveValueAsync("130.00");
        await second.Note.FillAsync("x");
        await second.SaveButton.ClickAsync();

        await new PlannedPage(secondPage).ShowsAsync("December 2090");
        Assert.That((await Planned.ItemsAsync("2090-12")).Single().GetProperty("note").GetString(), Is.EqualTo("x"));
    }

    // TC-PLN-056 (the change; the delete comes with the actions of the list), error guessing.
    [Test]
    [Property("TestCase", "TC-PLN-056")]
    public async Task Saving_an_item_that_was_deleted_says_so_and_shows_the_plan()
    {
        var bills = await CategoryIdAsync("Bills");
        var id = await Planned.AddAsync("2090-12", "Kasko insurance", 122.54m, bills);
        await Planned.AddAsync("2090-12", "Rent", 500m, bills);
        await Form.GotoAsync(id);
        await Planned.DeleteAsync(id);

        await Form.Amount.FillAsync("130.00");
        await Form.SaveButton.ClickAsync();

        await Plan.ShowsAsync("December 2090");
        await Expect(Plan.Notice).ToHaveTextAsync("This planned item no longer exists. Your change was not saved.");
        await Expect(Plan.Descriptions).ToHaveTextAsync(["Rent"]);

        // The message belongs to that visit: it is gone on the next month.
        await Plan.Next.ClickAsync();
        await Plan.ShowsAsync("January 2091");
        await Expect(Plan.Notice).ToHaveCountAsync(0);
    }

    // TC-PLN-057, decision table: archived values of the item stay shown and are saved with another change.
    [Test]
    [Property("TestCase", "TC-PLN-057")]
    public async Task Archived_values_stay_on_the_item_when_it_is_changed()
    {
        var travel = await CategoryIdAsync("Travel");
        var account = await Accounts.AddBankAccountAsync("UC", AccountsApi.UniCredit);
        var card = await Accounts.AddCardAsync(account, "Visa", "4821");
        var id = await Planned.AddAsync(new
        {
            month = "2090-12", description = "Tickets", amount = 100m, currency = "BAM", categoryId = travel,
            paymentMethod = "Card", accountId = account, cardId = card,
        });
        await Accounts.ArchiveCardAsync(card);
        await Accounts.ArchiveAccountAsync(account);
        await Categories.ArchiveAsync(travel);
        await Form.GotoAsync(id);

        await Expect(Form.Category.Locator("option:checked")).ToHaveTextAsync("Travel (archived)");
        await Expect(Form.Account.Locator("option:checked")).ToHaveTextAsync("UC (archived)");
        await Expect(Form.Card.Locator("option:checked")).ToHaveTextAsync("Visa (4821) (archived)");

        await Form.Amount.FillAsync("110.00");
        await Form.SaveButton.ClickAsync();

        await Plan.ShowsAsync("December 2090");
        var item = (await Planned.ItemsAsync("2090-12")).Single();
        Assert.Multiple(() =>
        {
            Assert.That(item.GetProperty("amount").GetDecimal(), Is.EqualTo(110m));
            Assert.That(item.GetProperty("categoryId").GetGuid(), Is.EqualTo(travel));
            Assert.That(item.GetProperty("accountId").GetGuid(), Is.EqualTo(account));
            Assert.That(item.GetProperty("cardId").GetGuid(), Is.EqualTo(card));
        });
    }

    // TC-PLN-058 (UI part), equivalence partitions: a refused change keeps the old values. Control: a valid change.
    // Cancel leads to the plan of the month of the item.
    [Test]
    [Property("TestCase", "TC-PLN-058")]
    public async Task A_refused_change_keeps_the_old_values()
    {
        var id = await Planned.AddAsync("2090-12", "Kasko insurance", 122.54m, await CategoryIdAsync("Bills"));
        await Form.GotoAsync(id);
        await Form.Amount.FillAsync("0");

        await Form.SaveButton.ClickAsync();

        await Expect(Form.AmountError).ToHaveTextAsync("Amount must be greater than 0.");
        await Form.CancelButton.ClickAsync();
        await Plan.ShowsAsync("December 2090");
        await Expect(Plan.Row("Kasko insurance").Amount).ToHaveTextAsync("KM 122.54");

        await Plan.EditLink("Kasko insurance").ClickAsync();
        await Form.ShownAsync();
        await Form.Amount.FillAsync("130.00");
        await Form.SaveButton.ClickAsync();

        await Plan.ShowsAsync("December 2090");
        await Expect(Plan.Row("Kasko insurance").Amount).ToHaveTextAsync("KM 130.00");
    }

    // TC-PLN-059, state transition: the planned amount of a paid item changes, its expense does not.
    [Test]
    [Property("TestCase", "TC-PLN-059")]
    public Task A_change_of_a_paid_item_does_not_change_its_expense() => InTheCurrentMonthAsync(async month =>
    {
        var bills = await CategoryIdAsync("Bills");
        var id = await Planned.AddAsync(month, "Kasko insurance", 122.54m, bills);
        await Planned.PayAsync(id, 124.10m, bills);
        await Form.GotoAsync(id);

        await Form.Amount.FillAsync("130.00");
        await Form.SaveButton.ClickAsync();

        await Plan.ShownAsync();
        var row = Plan.Row("Kasko insurance");
        await Expect(row.State).ToHaveTextAsync("Paid");
        await Expect(row.Amount).ToHaveTextAsync("KM 130.00");
        await Expect(row.Paid).ToHaveTextAsync("KM 124.10");
        await Expect(row.Difference).ToHaveTextAsync("-5.90");
        var response = await Context.APIRequest.GetAsync($"{TestSettings.ApiBaseUrl}/api/expenses");
        var expense = (await response.JsonAsync())!.Value.GetProperty("items").EnumerateArray().Single();
        Assert.That(expense.GetProperty("amount").GetDecimal(), Is.EqualTo(124.10m));
    });

    // TC-PLN-011 (UI part), decision table: a category used only by the plan cannot be deleted, and can be archived.
    [Test]
    [Property("TestCase", "TC-PLN-011")]
    public async Task A_category_used_by_the_plan_cannot_be_deleted()
    {
        var hobby = await Categories.AddAsync("Hobby");
        await Planned.AddAsync("2090-12", "Paint", 20m, hobby);
        var details = new CategoryDetailsPage(Page);
        await details.GotoAsync(hobby);

        await details.DeleteButton.ClickAsync();
        await details.Dialog.ConfirmButton.ClickAsync();

        await Expect(details.ActionError)
            .ToHaveTextAsync("This category is used by planned expenses. Change them first, or archive it instead.");
        await Expect(details.ArchiveButton).ToBeEnabledAsync();
        Assert.That((await Categories.FindAsync("Hobby")).Id, Is.EqualTo(hobby));
    }

    // Not a test case of its own: a part of a saved date is deleted. The rest must stay on the screen, and saving must
    // not remove the date without saying so.
    [Test]
    public async Task A_date_with_a_deleted_part_is_not_saved_as_no_date()
    {
        var id = await Planned.AddAsync(
            "2090-12", "Kasko insurance", 122.54m, await CategoryIdAsync("Bills"), date: "2090-12-25");
        await Form.GotoAsync(id);
        await Form.ExpectedDate.FocusAsync();
        await Page.Keyboard.PressAsync("Delete");
        await Expect(Form.ExpectedDate).ToHaveValueAsync("");

        await Form.SaveButton.ClickAsync();

        await Expect(Form.DateError).ToHaveTextAsync("Expected date is not a valid date.");
        Assert.That((await Planned.ItemsAsync("2090-12")).Single().GetProperty("expectedDate").GetString(),
            Is.EqualTo("2090-12-25"));
    }

    // US-PLN-05/AC12: the item is deleted after the second tab was already told to reload it.
    [Test]
    public async Task Reload_of_an_item_that_was_deleted_says_so_and_shows_the_plan()
    {
        var id = await Planned.AddAsync("2090-12", "Kasko insurance", 122.54m, await CategoryIdAsync("Bills"));
        await Form.GotoAsync(id);
        await Planned.SkipAsync(id); // gives the item a new version
        await Form.SaveButton.ClickAsync();
        await Expect(Form.ReloadButton).ToBeVisibleAsync();
        await Planned.DeleteAsync(id);

        await Form.ReloadButton.ClickAsync();

        await Plan.ShowsAsync("December 2090");
        await Expect(Plan.Notice).ToHaveTextAsync("This planned item no longer exists.");
        await Expect(Plan.EmptyMessage).ToBeVisibleAsync();
    }
}
