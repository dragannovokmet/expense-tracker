using System.Globalization;

namespace ExpenseTracker.ApiTests.Budgets;

/// <summary>US-BUD-01: which requests are rejected, with which message, and that nothing is saved then.</summary>
public sealed class BudgetValidationTests : BudgetApiTestBase
{
    private static decimal M(string text) => decimal.Parse(text, CultureInfo.InvariantCulture);

    // TC-BUD-007 (AC7), boundary values: the rules of an expense amount.
    [TestCase("0", "Amount must be greater than 0.")]
    [TestCase("1000000.00", "Amount can be at most 999,999.99.")]
    [TestCase("10.555", "Amount can have at most 2 decimals.")]
    [TestCase(null, "Amount is required.")]
    public async Task An_invalid_amount_is_rejected_and_the_old_budget_stays(string? amount, string message)
    {
        await SetOkAsync(Me, "2026-10", 1700m);

        var response = await SetAsync(Me, "2026-10", amount is null ? null : M(amount));

        await AssertRejectedAsync(response, "amount", message);
        Assert.That(await StoredAmountsAsync(Me), Is.EqualTo(new decimal?[] { 1700m }));
    }

    // TC-BUD-007 (AC7), the accepted boundaries.
    [TestCase("0.01")]
    [TestCase("999999.99")]
    [TestCase("1700.50")]
    public async Task A_valid_amount_is_saved_exactly(string amount)
    {
        await SetOkAsync(Me, "2026-10", M(amount));

        Assert.That(await StoredAmountsAsync(Me), Is.EqualTo(new decimal?[] { M(amount) }));
    }

    // TC-BUD-013 (AC13), equivalence partitions, and TC-BUD-031 (AC20), boundary values: GET, PUT and DELETE alike.
    [TestCase(null, "Month is required.")]
    [TestCase("", "Month is required.")]
    [TestCase("2026-00", "Month is not valid.")]
    [TestCase("2026-13", "Month is not valid.")]
    [TestCase("2026-1", "Month is not valid.")]
    [TestCase("2026-10-05", "Month is not valid.")]
    [TestCase("abc", "Month is not valid.")]
    [TestCase("0001-01", "Month is not valid.")]
    [TestCase("1999-12", "Month is not valid.")]
    [TestCase("2101-01", "Month is not valid.")]
    [TestCase("9999-12", "Month is not valid.")]
    public async Task A_missing_or_invalid_month_is_rejected(string? month, string message)
    {
        var query = month is null ? string.Empty : "month=" + month;

        await AssertRejectedAsync(await GetRawAsync(Me, query), "month", message);
        await AssertRejectedAsync(await SetAsync(Me, month, 100m), "month", message);
        await AssertRejectedAsync(await RemoveAsync(Me, query), "month", message);
        Assert.That(await StoredAmountsAsync(Me), Is.Empty);
    }

    // TC-BUD-031 (AC20), the first and the last month.
    [TestCase("2000-01")]
    [TestCase("2100-12")]
    public async Task The_first_and_the_last_month_are_accepted(string month)
    {
        await SetOkAsync(Me, month, 100m);
        Assert.That((await BudgetAsync(Me, month)).Overall.Amount, Is.EqualTo(100m));
        await RemoveOkAsync(Me, month);
    }

    // TC-BUD-011 (AC11): a category of another user is answered like one that does not exist, for PUT and DELETE.
    [Test]
    public async Task A_category_that_is_not_the_users_own_is_not_valid()
    {
        var other = await NewUserAsync();
        var otherFood = await CategoryIdAsync(other, "Food");
        await SetOkAsync(other, "2026-10", 900m, otherFood);
        await SetOkAsync(Me, "2026-10", 1700m);

        foreach (var id in new[] { otherFood, Guid.NewGuid().ToString() })
        {
            await AssertRejectedAsync(await SetAsync(Me, "2026-10", 100m, id), "categoryId", CategoryNotValidMessage);
            await AssertRejectedAsync(
                await RemoveAsync(Me, $"month=2026-10&categoryId={id}"), "categoryId", CategoryNotValidMessage);
        }

        // Not an ID at all: the same answer, and it is never taken for the overall budget.
        await AssertRejectedAsync(await SetAsync(Me, "2026-10", 100m, "abc"), "categoryId", CategoryNotValidMessage);
        await AssertRejectedAsync(
            await RemoveAsync(Me, "month=2026-10&categoryId=abc"), "categoryId", CategoryNotValidMessage);

        Assert.That(await StoredAmountsAsync(Me), Is.EqualTo(new decimal?[] { 1700m }));
        Assert.That((await BudgetAsync(other, "2026-10"))["Food"].Amount, Is.EqualTo(900m));
    }

    // US-BUD-01, notes: an empty category is the overall budget, for PUT and DELETE.
    [Test]
    public async Task An_empty_category_is_the_overall_budget()
    {
        await SetOkAsync(Me, "2026-10", 1700m, string.Empty);
        Assert.That((await BudgetAsync(Me, "2026-10")).Overall.Amount, Is.EqualTo(1700m));

        Assert.That((await RemoveAsync(Me, "month=2026-10&categoryId=")).Status, Is.EqualTo(204));
        Assert.That((await BudgetAsync(Me, "2026-10")).Overall.Amount, Is.Null);

        // Only spaces count as empty, in both calls.
        await SetOkAsync(Me, "2026-11", 1800m, "  ");
        Assert.That((await BudgetAsync(Me, "2026-11")).Overall.Amount, Is.EqualTo(1800m));

        Assert.That((await RemoveAsync(Me, "month=2026-11&categoryId=%20%20")).Status, Is.EqualTo(204));
        Assert.That((await BudgetAsync(Me, "2026-11")).Overall.Amount, Is.Null);
    }

    // Every problem is reported at once, also the category of a request with a bad month.
    [Test]
    public async Task A_bad_month_and_a_bad_category_are_both_reported()
    {
        var errors = await ErrorsAsync(await SetAsync(Me, "2026-13", 100m, Guid.NewGuid().ToString()));

        Assert.That(errors["month"], Is.EqualTo(new[] { "Month is not valid." }));
        Assert.That(errors["categoryId"], Is.EqualTo(new[] { CategoryNotValidMessage }));
    }

    // TC-BUD-009 (AC9), decision table: no new budget for an archived category, but the old one can be removed.
    [Test]
    public async Task An_archived_category_gets_no_new_budget_but_its_budget_can_be_removed()
    {
        var travel = await CategoryIdAsync(Me, "Travel");
        var food = await CategoryIdAsync(Me, "Food");
        await SetOkAsync(Me, "2026-10", 300m, travel);
        await ArchiveCategoryAsync(Me, travel);

        await AssertRejectedAsync(await SetAsync(Me, "2026-11", 400m, travel), "categoryId", CategoryArchivedMessage);

        var november = await BudgetAsync(Me, "2026-11");
        Assert.That(november["Travel"].Amount, Is.EqualTo(300m));
        Assert.That(november["Travel"].IsArchived, Is.True);

        await RemoveOkAsync(Me, "2026-11", travel);
        Assert.That((await BudgetAsync(Me, "2026-11")).Categories, Is.Empty);

        // The control: an active category accepts both.
        await SetOkAsync(Me, "2026-11", 400m, food);
        await RemoveOkAsync(Me, "2026-11", food);
    }

    // TC-BUD-010 (AC10): deleting a category deletes its budgets; a category with expenses keeps them.
    [Test]
    public async Task Deleting_a_category_deletes_its_budgets()
    {
        var hobby = await NewCategoryAsync(Me, "Hobby");
        var food = await CategoryIdAsync(Me, "Food");
        await SetOkAsync(Me, "2026-10", 100m, hobby);
        await SetOkAsync(Me, "2026-11", 120m, hobby);
        await SetOkAsync(Me, "2026-10", 300m, food);
        await SetOkAsync(Me, "2026-10", 1700m);
        await SpendAsync(Me, food, 10m);

        Assert.That((await Me.Api.DeleteAsync($"/api/categories/{hobby}")).Status, Is.EqualTo(204));
        var kept = await Me.Api.DeleteAsync($"/api/categories/{food}");

        Assert.That(kept.Status, Is.EqualTo(409));
        Assert.That(await DetailAsync(kept), Is.EqualTo("This category has expenses. Archive it instead."));
        Assert.That(await StoredAmountsAsync(Me), Is.EquivalentTo(new decimal?[] { 300m, 1700m }));
    }
}
