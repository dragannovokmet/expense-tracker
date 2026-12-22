using System.Globalization;
using System.Text.Json;

using Dapper;

namespace ExpenseTracker.ApiTests.Planned;

/// <summary>US-PLN-02: paying and skipping, and what happens to the link.</summary>
public sealed class PayPlannedTests : PlannedApiTestBase
{
    [Test] // TC-PLN-014 and TC-PLN-024
    public async Task Paying_makes_one_linked_expense()
    {
        var bills = await CategoryIdAsync(Me, "Bills");
        var item = await AddItemAsync(Me, PlanBody(CurrentMonth, bills));
        var other = await AddItemAsync(Me, PlanBody(CurrentMonth, bills));
        var yesterday = Today.AddDays(-1).ToString("yyyy-MM-dd'T'12:00", CultureInfo.InvariantCulture);

        var expenseId = await PayAsync(Me, item, 124.10m);
        await PayAsync(Me, await AddItemAsync(Me, PlanBody(CurrentMonth, bills)), date: yesterday);

        var paid = await ItemAsync(Me, CurrentMonth, item.Id);
        Assert.That(
            (paid.State, paid.ExpenseId, paid.Amount, paid.PaidAmount, paid.Difference),
            Is.EqualTo(("Paid", expenseId, 122.54m, 124.10m, 1.56m)));
        Assert.That((await ItemAsync(Me, CurrentMonth, other.Id)).State, Is.EqualTo("Planned"));
        Assert.That(await CountExpensesAsync(Me), Is.EqualTo(2));
        using var json = JsonDocument.Parse(await (await GetExpenseAsync(Me, expenseId)).TextAsync());
        var link = json.RootElement.GetProperty("plannedItem");
        Assert.That(
            (link.GetProperty("id").GetString(), link.GetProperty("description").GetString(), link.GetProperty("month").GetString()),
            Is.EqualTo((item.Id, "Kasko insurance", CurrentMonth)));
    }

    [Test] // TC-PLN-024, the control
    public async Task An_expense_without_a_plan_has_no_planned_item()
    {
        var id = await AddExpenseOkAsync(Me, Body(await CategoryIdAsync(Me, "Bills")));

        using var json = JsonDocument.Parse(await (await GetExpenseAsync(Me, id)).TextAsync());

        Assert.That(json.RootElement.GetProperty("plannedItem").ValueKind, Is.EqualTo(JsonValueKind.Null));
    }

    [Test] // TC-PLN-015
    public async Task A_payment_that_is_not_finished_changes_nothing()
    {
        var bills = await CategoryIdAsync(Me, "Bills");
        var item = await AddItemAsync(Me, PlanBody(December, bills));
        var dayAfterTomorrow = Today.AddDays(2).ToString("yyyy-MM-dd'T'00:00", CultureInfo.InvariantCulture);

        await AssertRejectedAsync(await PayRawAsync(Me, item.Id, Body(bills, 0m, date: TodayNoon)), "amount", AmountNotPositiveMessage);
        await AssertRejectedAsync(await PayRawAsync(Me, item.Id, Body(bills, 10m, date: dayAfterTomorrow)), "date", DateInFutureMessage);

        Assert.That((await ItemAsync(Me, December, item.Id)).State, Is.EqualTo("Planned"));
        Assert.That(await CountExpensesAsync(Me), Is.Zero);
        await PayAsync(Me, item);
        Assert.That((await ItemAsync(Me, December, item.Id)).State, Is.EqualTo("Paid"));
    }

    // TC-PLN-016, state transitions, in the current month and in a past one.
    [TestCase(false)]
    [TestCase(true)]
    public async Task State_transitions(bool past)
    {
        var month = past ? Past : CurrentMonth;
        var item = await SeedAsync(Me, month);
        var expense = Body(item.CategoryId, 10m, date: TodayNoon);
        async Task<string> StateAsync() => (await ItemAsync(Me, month, item.Id)).State;

        Assert.That((await UndoSkipAsync(Me, item.Id)).Status, Is.EqualTo(204));
        Assert.That(await StateAsync(), Is.EqualTo("Planned"));
        Assert.That((await SkipAsync(Me, item.Id)).Status, Is.EqualTo(204));
        Assert.That((await SkipAsync(Me, item.Id)).Status, Is.EqualTo(204));
        Assert.That(await StateAsync(), Is.EqualTo("Skipped"));
        await AssertConflictAsync(await PayRawAsync(Me, item.Id, expense), Skipped);
        Assert.That((await UndoSkipAsync(Me, item.Id)).Status, Is.EqualTo(204));
        Assert.That(await StateAsync(), Is.EqualTo("Planned"));
        Assert.That(await CountExpensesAsync(Me), Is.Zero);

        await PayAsync(Me, item);
        await AssertConflictAsync(await PayRawAsync(Me, item.Id, expense), AlreadyPaid);
        await AssertConflictAsync(await SkipAsync(Me, item.Id), AlreadyPaid);
        await AssertConflictAsync(await UndoSkipAsync(Me, item.Id), AlreadyPaid);
        Assert.That(await StateAsync(), Is.EqualTo("Paid"));
        Assert.That(await CountExpensesAsync(Me), Is.EqualTo(1));
    }

    [Test] // TC-PLN-017, with the real clock: a past and a future item.
    public async Task Paying_an_item_of_another_month_makes_an_expense_of_today()
    {
        var bills = await CategoryIdAsync(Me, "Bills");
        var past = await SeedAsync(Me, Past);
        var skipped = await SeedAsync(Me, Past);
        var future = await AddItemAsync(Me, PlanBody(January, bills));

        var pastExpense = await PayAsync(Me, past);
        var futureExpense = await PayAsync(Me, future);
        Assert.That((await SkipAsync(Me, skipped.Id)).Status, Is.EqualTo(204));

        Assert.That(await DateOfAsync(pastExpense), Does.StartWith(TodayNoon[..10]));
        Assert.That(await DateOfAsync(futureExpense), Does.StartWith(TodayNoon[..10]));
        Assert.That((await ItemAsync(Me, Past, past.Id)).State, Is.EqualTo("Paid"));
        Assert.That((await ItemAsync(Me, Past, skipped.Id)).State, Is.EqualTo("Skipped"));
        Assert.That((await ItemAsync(Me, January, future.Id)).State, Is.EqualTo("Paid"));
        Assert.That((await PlanAsync(Me, CurrentMonth)).Items, Is.Empty);
    }

    private async Task<string> DateOfAsync(string expenseId)
    {
        using var json = JsonDocument.Parse(await (await GetExpenseAsync(Me, expenseId)).TextAsync());

        return json.RootElement.GetProperty("date").GetString()!;
    }

    // TC-PLN-018, in the current month and in a past one.
    [TestCase(false)]
    [TestCase(true)]
    public async Task Deleting_the_expense_returns_the_item_to_planned(bool past)
    {
        var month = past ? Past : CurrentMonth;
        var item = await SeedAsync(Me, month);
        var expenseId = await PayAsync(Me, item);
        var control = await AddExpenseOkAsync(Me, Body(item.CategoryId));

        Assert.That((await DeleteExpenseAsync(Me, control)).Status, Is.EqualTo(204));
        Assert.That((await ItemAsync(Me, month, item.Id)).State, Is.EqualTo("Paid"));
        Assert.That((await DeleteExpenseAsync(Me, expenseId)).Status, Is.EqualTo(204));

        var after = await ItemAsync(Me, month, item.Id);
        Assert.That((after.State, after.ExpenseId), Is.EqualTo(("Planned", (string?)null)));
        Assert.That(await CountExpensesAsync(Me), Is.Zero);
        await PayAsync(Me, item);
    }

    [Test] // TC-PLN-019
    public async Task A_change_of_the_expense_keeps_the_link()
    {
        var item = await AddItemAsync(Me, PlanBody(CurrentMonth, await CategoryIdAsync(Me, "Bills")));
        var expenseId = await PayAsync(Me, item, 124.10m);
        var fuel = await CategoryIdAsync(Me, "Fuel");
        var monthBefore = Today.AddMonths(-1).ToString("yyyy-MM-dd'T'12:00", CultureInfo.InvariantCulture);

        async Task<Item> ChangeAsync(string categoryId, decimal amount, string currency)
        {
            var body = Body(categoryId, amount, currency, monthBefore);
            body["version"] = await CurrentVersionAsync(Me, expenseId);
            Assert.That((await ChangeExpenseAsync(Me, expenseId, body)).Status, Is.EqualTo(200));

            return await ItemAsync(Me, CurrentMonth, item.Id);
        }

        var more = await ChangeAsync(item.CategoryId, 130m, "BAM");
        var other = await ChangeAsync(fuel, 130m, "BAM");
        var euro = await ChangeAsync(fuel, 130m, "EUR");

        Assert.That((more.State, more.PaidAmount, more.Difference), Is.EqualTo(("Paid", 130m, 7.46m)));
        Assert.That((other.State, other.Amount, other.CategoryId), Is.EqualTo(("Paid", 122.54m, item.CategoryId)));
        Assert.That((euro.PaidAmount, euro.PaidCurrency, euro.Difference), Is.EqualTo((130m, "EUR", (decimal?)null)));
        Assert.That(euro.ExpenseId, Is.EqualTo(expenseId));
    }

    [Test] // TC-PLN-021
    public async Task Paying_with_an_archived_category_account_or_card()
    {
        var travel = await NewCategoryAsync(Me, "Trips");
        var uc = await AddOkAsync(Me, Bank("UC", UcDomestic));
        var card = await AddCardOkAsync(Me, uc, Card("Visa", "4821"));
        var item = await AddItemAsync(Me, PlanBody(CurrentMonth, travel, paymentMethod: "Card", cardId: card));
        var expense = Body(travel, 10m, date: TodayNoon, accountId: uc, cardId: card);
        await ArchiveCategoryAsync(Me, travel);
        Assert.That((await CardActionAsync(Me, card, "archive")).Status, Is.EqualTo(204));
        Assert.That((await PostActionAsync(Me, uc, "archive")).Status, Is.EqualTo(204));

        var errors = await ErrorsAsync(await PayRawAsync(Me, item.Id, expense));

        Assert.That(errors["categoryId"], Is.EqualTo(new[] { "This category is archived." }));
        Assert.That(errors["accountId"], Is.EqualTo(new[] { "This account is archived." }));
        Assert.That(errors["cardId"], Is.EqualTo(new[] { "This card is archived." }));
        Assert.That((await ItemAsync(Me, CurrentMonth, item.Id)).State, Is.EqualTo("Planned"));
        Assert.That(await CountExpensesAsync(Me), Is.Zero);
    }

    [Test] // TC-PLN-023
    public async Task A_deleted_item_cannot_be_paid_or_skipped()
    {
        var bills = await CategoryIdAsync(Me, "Bills");
        var item = await AddItemAsync(Me, PlanBody(December, bills));
        var control = await AddItemAsync(Me, PlanBody(December, bills));
        Assert.That((await DeleteItemAsync(Me, item.Id)).Status, Is.EqualTo(204));

        Assert.That((await PayRawAsync(Me, item.Id, Body(bills, date: TodayNoon))).Status, Is.EqualTo(404));
        Assert.That((await SkipAsync(Me, item.Id)).Status, Is.EqualTo(404));
        Assert.That((await UndoSkipAsync(Me, item.Id)).Status, Is.EqualTo(404));
        Assert.That(await CountExpensesAsync(Me), Is.Zero);
        Assert.That((await SkipAsync(Me, control.Id)).Status, Is.EqualTo(204));
        Assert.That((await UndoSkipAsync(Me, control.Id)).Status, Is.EqualTo(204));
        await PayAsync(Me, control);
    }
}
