using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

namespace ExpenseTracker.UiTests.Groups;

/// <summary>Adding expenses to a group, removing them, and the group on the page of an expense (US-GRP-02).</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class GroupExpensesTests : GroupsUiTestBase
{
    [Test]
    [Property("TestCase", "TC-GRP-012")]
    public async Task Chosen_expenses_are_added_to_the_group_with_their_total()
    {
        var id = await Groups.AddAsync("Basket");
        await BingoAsync();
        await PharmacyAsync();
        await SpendAsync(100m, 13, merchant: "Taxi");
        await Group.GotoAsync(id);

        await Group.AddExpensesButton.ClickAsync();
        await Choose.Choice("Bingo").CheckAsync();
        await Choose.Choice("Pharmacy").CheckAsync();
        await Choose.AddButton.ClickAsync();

        await Expect(Page).ToHaveURLAsync(Address($"/groups/{id}"));
        await Expect(Group.Merchants).ToHaveTextAsync(new[] { "Pharmacy", "Bingo" });
        await Expect(Group.Dates).ToHaveTextAsync(new[] { "2026-11-12 12:00", "2026-11-11 12:00" });
        await Expect(Group.Categories).ToHaveTextAsync(new[] { "Health", "Food" });
        await Expect(Group.Amounts).ToHaveTextAsync(new[] { "KM 25.00", "KM 35.58" });
        await Expect(Group.Totals).ToHaveTextAsync("KM 60.58");
        // The total is text, not a field (AC2).
        await Expect(Page.GetByRole(AriaRole.Textbox)).ToHaveCountAsync(0);
    }

    [Test]
    [Property("TestCase", "TC-GRP-015")]
    public async Task An_expense_of_another_group_is_not_offered()
    {
        var basket = await Groups.AddAsync("Basket");
        var trip = await Groups.AddAsync("Trip");
        await Groups.PutInAsync(basket, await BingoAsync());
        await PharmacyAsync();

        await Choose.GotoAsync(trip);

        await Expect(Choose.Merchants).ToHaveTextAsync(new[] { "Pharmacy" });
    }

    [Test]
    [Property("TestCase", "TC-GRP-016")]
    public async Task A_removed_expense_leaves_the_group_and_can_join_another_one()
    {
        var basket = await Groups.AddAsync("Basket");
        var trip = await Groups.AddAsync("Trip");
        var bingo = await BingoAsync();
        await Groups.PutInAsync(basket, bingo, await PharmacyAsync());
        var before = await new ExpensesApi(Context.APIRequest).GetAsync(bingo);
        await Group.GotoAsync(basket);

        await Group.RemoveButton("Bingo").ClickAsync();

        await Expect(Group.Merchants).ToHaveTextAsync(new[] { "Pharmacy" });
        await Expect(Group.Totals).ToHaveTextAsync("KM 25.00");
        Assert.That(await new ExpensesApi(Context.APIRequest).GetAsync(bingo), Is.EqualTo(before));
        await Choose.GotoAsync(trip);
        await Expect(Choose.Merchants).ToHaveTextAsync(new[] { "Bingo" });
    }

    // The button that was used is gone with its row: the focus goes to the expense that took its place, then the title.
    [Test]
    [Property("TestCase", "TC-GRP-016")]
    public async Task The_focus_stays_in_the_list_after_a_removal()
    {
        var id = await Groups.AddAsync("Basket");
        await Groups.PutInAsync(id, await BingoAsync(), await PharmacyAsync());
        await Group.GotoAsync(id);

        await Group.RemoveButton("Pharmacy").ClickAsync();
        await Expect(Group.Dates).ToHaveTextAsync(new[] { "2026-11-11 12:00" });
        await Expect(Group.Dates.First).ToBeFocusedAsync();

        await Group.RemoveButton("Bingo").ClickAsync();
        await Expect(Group.EmptyMessage).ToHaveTextAsync("No expenses in this group.");
        await Expect(Group.Title).ToBeFocusedAsync();
    }

    [Test]
    [Property("TestCase", "TC-GRP-016")]
    public async Task A_double_click_on_Remove_shows_no_error()
    {
        var id = await Groups.AddAsync("Basket");
        await Groups.PutInAsync(id, await BingoAsync(), await PharmacyAsync());
        await Group.GotoAsync(id);
        var deletes = CountRequests("DELETE");

        await Group.RemoveButton("Bingo").DblClickAsync();

        await Expect(Group.Merchants).ToHaveTextAsync(new[] { "Pharmacy" });
        await Expect(Group.ActionError).ToHaveCountAsync(0);
        Assert.That(deletes(), Is.EqualTo(1));
    }

    [Test]
    [Property("TestCase", "TC-GRP-016")]
    public async Task Removing_an_expense_that_another_tab_removed_says_so()
    {
        var id = await Groups.AddAsync("Basket");
        await Groups.PutInAsync(id, await BingoAsync(), await PharmacyAsync());
        await Group.GotoAsync(id);
        var other = await Context.NewPageAsync();
        var otherTab = new GroupPage(other);
        await otherTab.GotoAsync(id);
        await otherTab.RemoveButton("Pharmacy").ClickAsync();
        await Expect(otherTab.Merchants).ToHaveTextAsync(new[] { "Bingo" });

        await Group.RemoveButton("Pharmacy").ClickAsync();

        await Expect(Group.ActionError).ToHaveTextAsync("This expense is no longer in this group.");
        await Expect(Group.Merchants).ToHaveTextAsync(new[] { "Bingo" });
    }

    [Test]
    [Property("TestCase", "TC-GRP-011")]
    public async Task Adding_to_a_group_deleted_in_another_tab_is_reported_on_the_list()
    {
        var id = await Groups.AddAsync("Removed");
        await Groups.AddAsync("Kept");
        await BingoAsync();
        await Choose.GotoAsync(id);
        await Choose.Choice("Bingo").CheckAsync();
        await Groups.DeleteAsync(id);

        await Choose.AddButton.ClickAsync();

        await Expect(List.Notice).ToHaveTextAsync("This group no longer exists. No expense was added.");
        await Expect(List.Names).ToHaveTextAsync(new[] { "Kept" });
    }

    // The other answer of a refused removal: the whole group is gone, not only the expense.
    [Test]
    [Property("TestCase", "TC-GRP-011")]
    public async Task Removing_from_a_group_deleted_in_another_tab_is_reported_on_the_list()
    {
        var id = await Groups.AddAsync("Removed");
        await Groups.AddAsync("Kept");
        await Groups.PutInAsync(id, await BingoAsync());
        await Group.GotoAsync(id);
        await Groups.DeleteAsync(id);

        await Group.RemoveButton("Bingo").ClickAsync();

        await Expect(List.Notice).ToHaveTextAsync("This group no longer exists.");
        await Expect(List.Names).ToHaveTextAsync(new[] { "Kept" });
    }

    [Test]
    [Property("TestCase", "TC-GRP-019")]
    public async Task A_double_click_on_Add_adds_each_expense_once()
    {
        var id = await Groups.AddAsync("Basket");
        await BingoAsync();
        await Choose.GotoAsync(id);
        await Choose.Choice("Bingo").CheckAsync();
        var posts = CountRequests("POST");

        await Choose.AddButton.DblClickAsync();

        await Group.ShownAsync("Basket");
        await Expect(Group.Merchants).ToHaveTextAsync(new[] { "Bingo" });
        await Expect(Group.ActionError).ToHaveCountAsync(0);
        Assert.That(posts(), Is.EqualTo(1));
    }

    [Test]
    [Property("TestCase", "TC-GRP-020")]
    public async Task Expenses_without_a_group_are_offered_on_pages_newest_first()
    {
        var id = await ManyExpensesAsync();
        await Choose.GotoAsync(id);

        await Expect(Choose.Rows).ToHaveCountAsync(20);
        await Expect(Choose.Merchants.First).ToHaveTextAsync("E40");
        await Expect(Page.GetByText("Grouped")).ToHaveCountAsync(0);

        // The second click comes while page 2 is still loading, so it moves by one page only.
        var held = new TaskCompletionSource();
        var requests = 0;
        await Page.RouteAsync("**/api/expenses?*", async route =>
        {
            requests++;
            await held.Task.WaitAsync(TimeSpan.FromSeconds(30));
            await route.ContinueAsync();
        });
        await Choose.NextButton.ClickAsync();
        await Choose.NextButton.ClickAsync();
        held.SetResult();

        await Expect(Choose.PageInfo).ToHaveTextAsync("Page 2 of 3");
        await Expect(Choose.Merchants.First).ToHaveTextAsync("E20");
        Assert.That(requests, Is.EqualTo(1));

        await Choose.NextButton.ClickAsync();
        await Expect(Choose.Merchants).ToHaveTextAsync(new[] { "Čistionica" });
    }

    [Test]
    [Property("TestCase", "TC-GRP-020")]
    public async Task The_choice_stays_through_pages_and_searches()
    {
        var id = await ManyExpensesAsync();
        await Choose.GotoAsync(id);
        await Expect(Choose.ChosenCount).ToHaveTextAsync("0 chosen");
        await Expect(Choose.AddButton).ToBeDisabledAsync();

        await Choose.NextButton.ClickAsync();
        await Expect(Choose.PageInfo).ToHaveTextAsync("Page 2 of 3");
        await Choose.Choice("E20").CheckAsync();
        await Expect(Choose.ChosenCount).ToHaveTextAsync("1 chosen");
        await Choose.PreviousButton.ClickAsync();
        await Choose.Choice("E40").CheckAsync();
        await Expect(Choose.ChosenCount).ToHaveTextAsync("2 chosen");
        await Choose.NextButton.ClickAsync();
        await Expect(Choose.Choice("E20")).ToBeCheckedAsync();

        await Choose.Search.FillAsync("cisti");
        await Choose.SearchButton.ClickAsync();
        await Expect(Choose.Merchants).ToHaveTextAsync(new[] { "Čistionica" });
        await Expect(Choose.PageInfo).ToHaveCountAsync(0);

        await Choose.Search.FillAsync("xyz");
        await Choose.SearchButton.ClickAsync();
        await Expect(Choose.NoResults).ToHaveTextAsync("No expenses found.");
        await Expect(Choose.NothingToAdd).ToHaveCountAsync(0);
        await Expect(Choose.ChosenCount).ToHaveTextAsync("2 chosen");

        await Choose.Search.FillAsync("");
        await Choose.SearchButton.ClickAsync();
        await Expect(Choose.PageInfo).ToHaveTextAsync("Page 1 of 3");
        await Choose.AddButton.ClickAsync();

        await Group.ShownAsync("Basket");
        await Expect(Group.Merchants).ToHaveTextAsync(new[] { "E40", "E20" });
    }

    [Test]
    [Property("TestCase", "TC-GRP-020")]
    public async Task A_search_that_is_too_long_is_rejected()
    {
        var id = await Groups.AddAsync("Basket");
        await BingoAsync();
        await Choose.GotoAsync(id);

        await Choose.Search.FillAsync(new string('a', 101));
        await Choose.SearchButton.ClickAsync();

        await Expect(Choose.SearchError).ToHaveTextAsync("Search can have at most 100 characters.");
        await Expect(Choose.Merchants).ToHaveTextAsync(new[] { "Bingo" });
    }

    [Test]
    [Property("TestCase", "TC-GRP-020")]
    public async Task A_user_whose_expenses_are_all_grouped_has_nothing_to_add()
    {
        var other = await Groups.AddAsync("Other");
        await Groups.PutInAsync(other, await BingoAsync());
        var id = await Groups.AddAsync("Basket");

        await Choose.GotoAsync(id);

        await Expect(Choose.NothingToAdd).ToHaveTextAsync("No expenses to add.");
        await Expect(Choose.NoResults).ToHaveCountAsync(0);
        await Expect(Choose.ChosenCount).ToHaveCountAsync(0);
        await Expect(Choose.AddButton).ToHaveCountAsync(0);
    }

    // AC24, the other side: nothing is left to add, but something is still chosen.
    [Test]
    [Property("TestCase", "TC-GRP-020")]
    public async Task The_number_of_chosen_stays_while_something_is_chosen()
    {
        var other = await Groups.AddAsync("Other");
        var id = await Groups.AddAsync("Basket");
        var bingo = await BingoAsync();
        await Choose.GotoAsync(id);
        await Choose.Choice("Bingo").CheckAsync();
        await Groups.PutInAsync(other, bingo);

        await Choose.SearchButton.ClickAsync();

        await Expect(Choose.NothingToAdd).ToHaveTextAsync("No expenses to add.");
        await Expect(Choose.ChosenCount).ToHaveTextAsync("1 chosen");

        await Choose.AddButton.ClickAsync();

        await Expect(Choose.ActionError).ToHaveTextAsync("This expense is already in a group.");
        await Expect(Choose.ChosenCount).ToHaveCountAsync(0);
        await Expect(Choose.AddButton).ToHaveCountAsync(0);
    }

    // The names of the categories are read once, and again only for a category the page does not know yet.
    [Test]
    [Property("TestCase", "TC-GRP-020")]
    public async Task A_category_added_in_another_tab_is_named_after_a_search()
    {
        var id = await Groups.AddAsync("Basket");
        await BingoAsync();
        await Choose.GotoAsync(id);
        await Expect(Choose.Categories).ToHaveTextAsync(new[] { "Food" });
        var reads = 0;
        Page.Request += (_, request) => reads += request.Url.Contains("/api/categories") ? 1 : 0;

        await Choose.SearchButton.ClickAsync();
        await Expect(Choose.Categories).ToHaveTextAsync(new[] { "Food" });
        Assert.That(reads, Is.Zero);

        await new CategoriesApi(Context.APIRequest).AddAsync("Pets");
        await SpendAsync(3m, 20, category: "Pets");
        await Choose.SearchButton.ClickAsync();

        await Expect(Choose.Categories).ToHaveTextAsync(new[] { "Pets", "Food" });
    }

    [Test]
    [Property("TestCase", "TC-GRP-021")]
    public async Task An_expense_edited_on_its_form_stays_in_its_group()
    {
        var id = await Groups.AddAsync("Basket");
        var bingo = await BingoAsync();
        await Groups.PutInAsync(id, bingo);
        var expense = new ExpenseDetailsPage(Page);
        await expense.GotoAsync(bingo);

        await expense.Form.Note.FillAsync("Changed");
        await expense.Form.SaveButton.ClickAsync();

        await Expect(Page).ToHaveURLAsync(Address("/expenses"));
        await Group.GotoAsync(id);
        await Expect(Group.Merchants).ToHaveTextAsync(new[] { "Bingo" });
    }

    [Test]
    [Property("TestCase", "TC-GRP-022")]
    public async Task Adding_to_a_group_does_not_block_an_open_expense_form()
    {
        var id = await Groups.AddAsync("Basket");
        var bingo = await BingoAsync();
        var expense = new ExpenseDetailsPage(Page);
        await expense.GotoAsync(bingo);
        await Groups.PutInAsync(id, bingo);

        await expense.Form.Amount.FillAsync("40");
        await expense.Form.SaveButton.ClickAsync();

        await Expect(Page).ToHaveURLAsync(Address("/expenses"));
        await Group.GotoAsync(id);
        await Expect(Group.Totals).ToHaveTextAsync("KM 40.00");
    }

    [Test]
    [Property("TestCase", "TC-GRP-024")]
    public async Task The_page_of_an_expense_shows_its_group_with_a_link()
    {
        var id = await Groups.AddAsync("Basket");
        var bingo = await BingoAsync();
        var pharmacy = await PharmacyAsync();
        await Groups.PutInAsync(id, bingo);
        var expense = new ExpenseDetailsPage(Page);

        await expense.GotoAsync(pharmacy);
        await Expect(expense.Group).ToHaveCountAsync(0);

        await expense.GotoAsync(bingo);
        await Expect(expense.Group).ToHaveTextAsync("Group: Basket");
        await expense.GroupLink.ClickAsync();
        await Expect(Page).ToHaveURLAsync(Address($"/groups/{id}"));
        await Group.ShownAsync("Basket");
    }

    [Test]
    [Property("TestCase", "TC-GRP-025")]
    public async Task Expenses_that_cannot_be_loaded_are_not_shown_as_nothing_to_add()
    {
        var id = await Groups.AddAsync("Basket");
        await BingoAsync();
        await Page.RouteAsync("**/api/expenses?*", route => route.FulfillAsync(new() { Status = 500 }));

        await Choose.GotoAsync(id);

        await Expect(Choose.LoadError).ToContainTextAsync("Could not load the expenses. Try again.");
        await Expect(Choose.NothingToAdd).ToHaveCountAsync(0);

        await Page.UnrouteAsync("**/api/expenses?*");
        await Choose.RetryButton.ClickAsync();

        await Expect(Choose.Merchants).ToHaveTextAsync(new[] { "Bingo" });
        await Expect(Choose.LoadError).ToHaveCountAsync(0);
    }

    [Test]
    [Property("TestCase", "TC-GRP-028")]
    public async Task Expenses_that_can_no_longer_be_added_leave_the_choice()
    {
        var id = await Groups.AddAsync("Basket");
        var trip = await Groups.AddAsync("Trip");
        var bingo = await BingoAsync();
        var pharmacy = await PharmacyAsync();
        await SpendAsync(7m, 13, merchant: "Taxi");
        await Choose.GotoAsync(id);
        await Choose.Choice("Bingo").CheckAsync();
        await Choose.Choice("Pharmacy").CheckAsync();
        await Choose.Choice("Taxi").CheckAsync();

        await new ExpensesApi(Context.APIRequest).DeleteAsync(bingo);
        await Groups.PutInAsync(trip, pharmacy);
        await Choose.AddButton.ClickAsync();

        await Expect(Choose.ActionError).ToHaveTextAsync("Expense is not valid.");
        await Expect(Choose.ChosenCount).ToHaveTextAsync("1 chosen");
        await Expect(Choose.Merchants).ToHaveTextAsync(new[] { "Taxi" });

        await Choose.AddButton.ClickAsync();

        await Group.ShownAsync("Basket");
        await Expect(Group.Merchants).ToHaveTextAsync(new[] { "Taxi" });
        await Expect(Group.ActionError).ToHaveCountAsync(0);
    }

    /// <summary>
    /// A group "Basket" and 41 expenses without a group, "E40" the newest and "Čistionica" the oldest, plus one
    /// expense that is in another group.
    /// </summary>
    private async Task<Guid> ManyExpensesAsync()
    {
        var api = new ExpensesApi(Context.APIRequest);
        var food = (await new CategoriesApi(Context.APIRequest).FindAsync("Food")).Id;
        var start = new DateTime(2026, 9, 1, 12, 0, 0);

        for (var i = 0; i <= 40; i++)
        {
            await api.AddAsync(1m, food, date: $"{start.AddDays(i):yyyy-MM-ddTHH:mm}", merchant: i == 0 ? "Čistionica" : $"E{i}");
        }

        var other = await Groups.AddAsync("Other");
        await Groups.PutInAsync(other, await SpendAsync(2m, merchant: "Grouped"));

        return await Groups.AddAsync("Basket");
    }

    /// <summary>Counts the requests of one method that the page sends to the group endpoints from now on.</summary>
    private Func<int> CountRequests(string method)
    {
        var count = 0;
        Page.Request += (_, request) =>
        {
            if (request.Method == method && request.Url.Contains("/api/groups/"))
            {
                count++;
            }
        };

        return () => count;
    }
}
