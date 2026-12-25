using ExpenseTracker.UiTests.Components;
using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

namespace ExpenseTracker.UiTests.Groups;

/// <summary>The list of groups and the page of one group (US-GRP-01, US-GRP-02).</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class GroupPageTests : GroupsUiTestBase
{
    [Test]
    [Property("TestCase", "TC-GRP-006")]
    public async Task A_group_is_deleted_only_after_a_confirmation_and_its_expenses_stay()
    {
        var bingo = await BingoAsync();
        var id = await Groups.AddAsync("Basket");
        await Groups.PutInAsync(id, bingo, await PharmacyAsync());
        var dialog = new ConfirmDialog(Page);
        await Group.GotoAsync(id);

        await Group.DeleteButton.ClickAsync();
        await Expect(dialog.Message).ToHaveTextAsync("Delete the group Basket? Its expenses stay.");
        await dialog.CancelButton.ClickAsync();

        await Expect(dialog.Dialog).ToHaveCountAsync(0);
        await Expect(Group.Expenses).ToHaveCountAsync(2);
        Assert.That(await Groups.ListAsync(), Has.Count.EqualTo(1));

        await Group.DeleteButton.ClickAsync();
        await dialog.ConfirmButton.ClickAsync();

        await Expect(Page).ToHaveURLAsync(Address("/groups"));
        await Expect(List.EmptyMessage).ToBeVisibleAsync();
        Assert.That((await new ExpensesApi(Context.APIRequest).ListAsync()).Count, Is.EqualTo(2));
    }

    [Test]
    [Property("TestCase", "TC-GRP-009")]
    public async Task The_list_shows_groups_by_name_with_period_number_and_totals()
    {
        var zoo = await Groups.AddAsync("zoo");
        await Groups.AddAsync("Čaj", from: "2026-11-01");
        await Groups.AddAsync("Other");
        var banana = await Groups.AddAsync("Banana");
        await Groups.PutInAsync(zoo, await SpendAsync(10m), await SpendAsync(5m, currency: "EUR"));
        await Groups.PutInAsync(banana, await SpendAsync(1234.50m));

        await List.GotoAsync();

        await Expect(List.Names).ToHaveTextAsync(new[] { "Banana", "Čaj", "Other", "zoo" });
        await Expect(List.Count("Banana")).ToHaveTextAsync("1 expense");
        await Expect(List.Totals("Banana")).ToHaveTextAsync("KM 1,234.50");
        await Expect(List.Count("Čaj")).ToHaveTextAsync("0 expenses");
        await Expect(List.Totals("Čaj")).ToHaveTextAsync(string.Empty);
        await Expect(List.Period("Čaj")).ToHaveTextAsync("From 2026-11-01");
        await Expect(List.Count("zoo")).ToHaveTextAsync("2 expenses");
        await Expect(List.Totals("zoo")).ToHaveTextAsync("KM 10.00 · EUR 5.00");
    }

    [Test]
    [Property("TestCase", "TC-GRP-010")]
    public async Task A_new_user_has_no_groups_and_can_add_one()
    {
        await List.GotoAsync();

        await Expect(List.EmptyMessage).ToHaveTextAsync("No groups yet.");
        await Expect(List.AddGroupButton).ToBeVisibleAsync();
    }

    [Test]
    [Property("TestCase", "TC-GRP-010")]
    public async Task A_list_that_cannot_be_loaded_is_not_shown_as_empty()
    {
        await Groups.AddAsync("Basket");
        await Page.RouteAsync("**/api/groups", route => route.FulfillAsync(new() { Status = 500 }));

        await List.GotoAsync();

        await Expect(List.Error).ToContainTextAsync("Could not load the groups. Try again.");
        await Expect(List.EmptyMessage).ToHaveCountAsync(0);

        await Page.UnrouteAsync("**/api/groups");
        await List.RetryButton.ClickAsync();

        await Expect(List.Names).ToHaveTextAsync(new[] { "Basket" });
        await Expect(List.Error).ToHaveCountAsync(0);
    }

    [Test]
    [Property("TestCase", "TC-GRP-010")]
    public async Task A_group_that_cannot_be_loaded_is_not_shown_as_empty()
    {
        var id = await Groups.AddAsync("Basket");
        var request = $"**/api/groups/{id}";
        await Page.RouteAsync(request, route => route.FulfillAsync(new() { Status = 500 }));

        await Page.GotoAsync(GroupPage.AddressOf(id));

        await Expect(Group.Error).ToContainTextAsync("Could not load the group. Try again.", new() { Timeout = Timeouts.AppLoad });
        await Expect(Group.EmptyMessage).ToHaveCountAsync(0);

        await Page.UnrouteAsync(request);
        await Group.RetryButton.ClickAsync();

        await Group.ShownAsync("Basket");
        await Expect(Group.EmptyMessage).ToBeVisibleAsync();
    }

    // AC17: save and delete. Adding is in GroupExpensesTests.
    [Test]
    [Property("TestCase", "TC-GRP-011")]
    public async Task A_group_deleted_in_another_tab_is_reported_on_the_list()
    {
        var edited = await Groups.AddAsync("Edited");
        var removed = await Groups.AddAsync("Removed");
        await Groups.AddAsync("Kept");

        await Form.GotoEditAsync(edited);
        await Groups.DeleteAsync(edited);
        await Form.Name.FillAsync("Edited 2");
        await Form.SaveButton.ClickAsync();

        await Expect(List.Notice).ToHaveTextAsync("This group no longer exists. Your change was not saved.");
        await Expect(List.Names).ToHaveTextAsync(new[] { "Kept", "Removed" });

        await Group.GotoAsync(removed);
        await Groups.DeleteAsync(removed);
        await Group.DeleteButton.ClickAsync();
        await new ConfirmDialog(Page).ConfirmButton.ClickAsync();

        await Expect(List.Notice).ToHaveTextAsync("This group no longer exists.");
        await Expect(List.Names).ToHaveTextAsync(new[] { "Kept" });
    }

    [Test]
    [Property("TestCase", "TC-GRP-014")]
    public async Task Each_currency_has_its_own_total_on_the_page()
    {
        var id = await Groups.AddAsync("Trip");
        await Groups.PutInAsync(id,
            await SpendAsync(10m), await SpendAsync(5.50m),
            await SpendAsync(10m, currency: "EUR"), await SpendAsync(3m, currency: "USD"));

        await Group.GotoAsync(id);

        await Expect(Group.Totals).ToHaveTextAsync("KM 15.50 · EUR 10.00 · USD 3.00");
    }

    [Test]
    [Property("TestCase", "TC-GRP-023")]
    public async Task All_expenses_of_a_group_are_on_one_page_newest_first()
    {
        var id = await Groups.AddAsync("Basket");
        var ids = new List<Guid>();
        foreach (var day in Enumerable.Range(1, 21))
        {
            ids.Add(await SpendAsync(1m, day, merchant: $"Day {day}"));
        }

        await Groups.PutInAsync(id, [.. ids]);

        await Group.GotoAsync(id);

        await Expect(Group.Merchants).ToHaveTextAsync(
            Enumerable.Range(1, 21).Reverse().Select(day => $"Day {day}").ToArray());
        await Expect(Group.Totals).ToHaveTextAsync("KM 21.00");
    }

    // AC1: each expense with its own date, merchant, category and amount; the date opens the expense.
    [Test]
    [Property("TestCase", "TC-GRP-023")]
    public async Task Each_expense_has_its_own_date_merchant_category_and_amount()
    {
        var id = await Groups.AddAsync("Basket");
        var pharmacy = await PharmacyAsync();
        await Groups.PutInAsync(id, await BingoAsync(), pharmacy);

        await Group.GotoAsync(id);

        await Expect(Group.Dates).ToHaveTextAsync(new[] { "2026-11-12 12:00", "2026-11-11 12:00" });
        await Expect(Group.Merchants).ToHaveTextAsync(new[] { "Pharmacy", "Bingo" });
        await Expect(Group.Categories).ToHaveTextAsync(new[] { "Health", "Food" });
        await Expect(Group.Amounts).ToHaveTextAsync(new[] { "KM 25.00", "KM 35.58" });

        await Group.Dates.First.ClickAsync();
        await Expect(Page).ToHaveURLAsync(Address($"/expenses/{pharmacy}"));
    }

    // AC20: the group of another user, a missing one, and the user's own as the control.
    [Test]
    [Property("TestCase", "TC-GRP-027")]
    public async Task The_address_of_a_group_that_cannot_be_shown_says_not_found()
    {
        var other = await Playwright.APIRequest.NewContextAsync(new() { BaseURL = TestSettings.ApiBaseUrl });
        Guid foreign;
        try
        {
            var registered = await other.PostAsync("/api/auth/register", new() { DataObject = new { email = UniqueEmail(), password = Password } });
            Assert.That(registered.Status, Is.EqualTo(201), "Setup: the second user must be registered.");
            foreign = await new GroupsApi(other).AddAsync("Secret group");
        }
        finally
        {
            await other.DisposeAsync();
        }

        var mine = await Groups.AddAsync("Basket");
        foreach (var address in new[]
        {
            GroupPage.AddressOf(foreign), GroupPage.AddressOf(Guid.NewGuid()), GroupFormPage.EditAddress(foreign),
            AddExpensesPage.AddressOf(foreign),
        })
        {
            await Page.GotoAsync(address);

            await Expect(Group.NotFound).ToHaveTextAsync("Group not found.", new() { Timeout = Timeouts.AppLoad });
            await Expect(Page.GetByText("Secret group")).ToHaveCountAsync(0);
        }

        await Group.GotoAsync(mine);
        await Expect(Group.Title).ToHaveTextAsync("Basket");
    }
}
