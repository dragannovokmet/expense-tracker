using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Planned;

/// <summary>Automatic accessibility check of the plan pages (TC-PLN-060, risk R12).</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class PlannedAccessibilityTests : PlannedUiTestBase
{
    // EG: one test goes through every state of the pages, because axe only checks what is on the screen at that moment.
    [Test]
    [Property("TestCase", "TC-PLN-060")]
    public async Task The_plan_pages_have_no_WCAG_2_1_AA_violations()
    {
        var (bills, travel) = (await CategoryIdAsync("Bills"), await CategoryIdAsync("Travel"));
        var account = await Accounts.AddBankAccountAsync("UC", AccountsApi.UniCredit);
        await Planned.AddAsync(new
        {
            month = "2090-12", description = "Rent", amount = 600m, currency = "BAM", categoryId = travel,
            paymentMethod = "Card", accountId = account, note = "flat",
        });
        await Planned.PayAsync(await Planned.AddAsync("2090-12", "Kasko", 122.54m, bills), 124.10m, bills);
        await Planned.SkipAsync(await Planned.AddAsync("2090-12", "Gym", 50m, bills));
        await Planned.AddAsync("2091-01", "Already there", 10m, bills);
        await Budgets.SetAsync("2090-12", 500m);
        await Budgets.SetAsync("2090-12", 100m, travel);
        await Categories.ArchiveAsync(travel);
        var failing = false;
        await Page.RouteAsync("**/api/planned-expenses?**", route => failing
            ? route.FulfillAsync(new() { Status = 500, Body = "{}", ContentType = "application/json" })
            : route.ContinueAsync());

        await Plan.GotoAsync("2090-12");
        await Expect(Plan.Warnings).ToHaveCountAsync(2);
        await Expect(Plan.Row("Rent").State).ToHaveTextAsync("Planned");
        await Expect(Plan.Row("Kasko").State).ToHaveTextAsync("Paid");
        await Expect(Plan.Row("Gym").State).ToHaveTextAsync("Skipped");
        await Page.AssertNoAccessibilityViolationsAsync("plan with items in all three states and both warnings");

        await Plan.DeleteAll.ClickAsync();
        // The check must not run before the dialog has taken the focus.
        await Expect(Plan.Dialog.Dialog).ToBeFocusedAsync();
        await Page.AssertNoAccessibilityViolationsAsync("open question");
        await Plan.Dialog.CancelButton.ClickAsync();

        await Plan.Copy.Open.ClickAsync();
        await Plan.Copy.Item("Rent").CheckAsync();
        await Page.AssertNoAccessibilityViolationsAsync("copy with a chosen item");

        await Plan.Copy.Confirm.ClickAsync();
        await Expect(Plan.Copy.HasPlanMessage).ToBeVisibleAsync();
        await Page.AssertNoAccessibilityViolationsAsync("the next month has a plan");

        await Plan.GotoAsync("2090-06");
        await Expect(Plan.EmptyMessage).ToBeVisibleAsync();
        await Page.AssertNoAccessibilityViolationsAsync("month without items");

        await Form.GotoNewAsync("2090-12");
        await Form.SaveButton.ClickAsync();
        await Expect(Form.DescriptionError).ToBeVisibleAsync();
        await Page.AssertNoAccessibilityViolationsAsync("form with validation messages");

        await Accounts.ArchiveAccountAsync(account);
        var rent = (await Planned.ItemsAsync("2090-12"))
            .Single(i => i.GetProperty("description").GetString() == "Rent").GetProperty("id").GetGuid();
        var pay = new PayPlannedPage(Page);
        await pay.GotoAsync(rent);
        await Expect(Page.GetByText("This account is archived. Choose another one or leave it empty.")).ToBeVisibleAsync();
        await Page.AssertNoAccessibilityViolationsAsync("pay form with an archived account");

        failing = true;
        await Plan.OpenAsync("/planned?month=2090-12");
        await Expect(Plan.LoadError).ToBeVisibleAsync();
        await Page.AssertNoAccessibilityViolationsAsync("plan that could not be loaded");
    }

    // The test plan asks for a usable page on a phone: nothing of the plan or of the copy is off the side of the screen.
    [Test]
    public async Task The_plan_and_the_copy_fit_the_width_of_a_phone()
    {
        await Page.SetViewportSizeAsync(390, 844);
        // The longest texts the app accepts, without a space to break the line at.
        var longText = new string('W', 100);
        var bills = await CategoryIdAsync("Bills");
        var longest = await Categories.AddAsync(new string('W', 30));
        var account = await Accounts.AddBankAccountAsync(new string('W', 50), AccountsApi.UniCredit);
        await Planned.AddAsync(new
        {
            month = "2090-12", description = longText, amount = 12500.50m, currency = "BAM",
            categoryId = longest, paymentMethod = "BankTransfer", accountId = account, note = new string('W', 1000),
        });
        // Under the plan, so the warning with the name of the category is shown.
        await Budgets.SetAsync("2090-12", 100m, longest);
        await Planned.PayAsync(await Planned.AddAsync("2090-12", "Rent", 10000m, bills), 10250.75m, bills);

        await Plan.GotoAsync("2090-12");
        await Expect(Plan.Warnings).ToHaveCountAsync(1);
        await Page.AssertNothingWiderThanTheScreenAsync();
        await Page.AssertNoAccessibilityViolationsAsync("plan on a phone");

        // An item that is not paid has no "Paid" and "Difference" lines: its empty cells take no room on the screen.
        // Control: the cells of the paid item do.
        var (open, paid) = (Plan.Row(longText), Plan.Row("Rent"));
        foreach (var cell in new[] { open.Paid, open.Difference })
        {
            Assert.That((await cell.BoundingBoxAsync())!.Height, Is.LessThanOrEqualTo(1));
        }

        foreach (var cell in new[] { paid.Paid, paid.Difference })
        {
            Assert.That((await cell.BoundingBoxAsync())!.Height, Is.GreaterThan(10));
        }

        await Plan.Copy.Open.ClickAsync();
        await Expect(Plan.Copy.Panel).ToBeVisibleAsync();
        await Page.AssertNothingWiderThanTheScreenAsync();
    }
}
