using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Planned;

/// <summary>The actions of the plan: skip, undo skip, delete and delete all (US-PLN-02 and US-PLN-05).</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class PlannedActionTests : PlannedUiTestBase
{
    // TC-PLN-037, equivalence partitions: each state is a text next to its item.
    [Test]
    [Property("TestCase", "TC-PLN-037")]
    public Task The_state_of_an_item_is_written_as_text() => InTheCurrentMonthAsync(async month =>
    {
        var bills = await CategoryIdAsync("Bills");
        await Planned.AddAsync(month, "Gym", 10m, bills);
        await Planned.PayAsync(await Planned.AddAsync(month, "Rent", 20m, bills), 20m, bills);
        await Planned.SkipAsync(await Planned.AddAsync(month, "Gift", 30m, bills));
        await Plan.GotoAsync(month);

        await ExpectStateAsync("Gym", "Planned");
        await ExpectStateAsync("Rent", "Paid");
        await ExpectStateAsync("Gift", "Skipped");

        await Plan.Row("Gift").UndoSkip.ClickAsync();

        await ExpectStateAsync("Gift", "Planned");
        await Expect(Page.GetByRole(AriaRole.Cell, new() { Name = "Skipped" })).ToHaveCountAsync(0);

        Task ExpectStateAsync(string item, string state) =>
            Expect(Plan.Row(item).State).ToHaveTextAsync(state);
    });

    // TC-PLN-016, state transitions, current and past month.
    [TestCase(false)]
    [TestCase(true)]
    [Property("TestCase", "TC-PLN-016")]
    public Task Skip_and_Undo_skip_follow_the_state_of_the_item(bool past) => InTheCurrentMonthAsync(async current =>
    {
        var month = past ? "2020-01" : current;
        var bills = await CategoryIdAsync("Bills");
        await Planned.SeedAsync(month, "Gym", 10m, bills);
        await Planned.PayAsync(await Planned.SeedAsync(month, "Rent", 20m, bills), 20m, bills);
        await Plan.GotoAsync(month);
        var gym = Plan.Row("Gym");
        var rent = Plan.Row("Rent");

        await Expect(rent.Skip).ToHaveCountAsync(0);
        await Expect(rent.UndoSkip).ToHaveCountAsync(0);
        await Expect(gym.UndoSkip).ToHaveCountAsync(0);
        await Expect(rent.Pay).ToHaveCountAsync(0);

        await gym.Skip.ClickAsync();

        await Expect(gym.State).ToHaveTextAsync("Skipped");
        await Expect(gym.Skip).ToHaveCountAsync(0);
        await Expect(gym.Pay).ToHaveCountAsync(0);

        await gym.UndoSkip.ClickAsync();

        await Expect(gym.State).ToHaveTextAsync("Planned");
        await Expect(gym.Skip).ToBeVisibleAsync();
        await Expect(Plan.ActionError).ToHaveCountAsync(0);

        await gym.Pay.ClickAsync();
        var pay = new PayPlannedPage(Page);
        await pay.ShownAsync();
        await pay.Form.SaveButton.ClickAsync();

        await Plan.ShownAsync();
        await Expect(gym.State).ToHaveTextAsync("Paid");
        await Expect(gym.Pay).ToHaveCountAsync(0);
        await Expect(gym.Skip).ToHaveCountAsync(0);
        await Expect(gym.UndoSkip).ToHaveCountAsync(0);
    });

    // TC-PLN-023 (skip and undo skip; pay is in PlannedPayTests), error guessing.
    [TestCase(false)]
    [TestCase(true)]
    [Property("TestCase", "TC-PLN-023")]
    public async Task Skipping_an_item_that_was_deleted_says_so_and_removes_it(bool undo)
    {
        var bills = await CategoryIdAsync("Bills");
        var id = await Planned.AddAsync("2090-12", "Gym", 10m, bills);
        await Planned.AddAsync("2090-12", "Rent", 20m, bills);
        if (undo)
        {
            await Planned.SkipAsync(id);
        }

        await Plan.GotoAsync("2090-12");
        await Planned.DeleteAsync(id);

        await (undo ? Plan.Row("Gym").UndoSkip : Plan.Row("Gym").Skip).ClickAsync();

        await Expect(Plan.ActionError).ToHaveTextAsync("This planned item no longer exists.");
        await Expect(Plan.Descriptions).ToHaveTextAsync(["Rent"]);

        // Control: an item that exists. The message of the action before is gone.
        await Plan.Row("Rent").Skip.ClickAsync();

        await Expect(Plan.Row("Rent").State).ToHaveTextAsync("Skipped");
        await Expect(Plan.ActionError).ToHaveCountAsync(0);
    }

    // TC-PLN-050, decision table: what each kind of month offers, for a planned and a paid item.
    [TestCase("past", false, false, false, false)]
    [TestCase("current", true, true, false, false)]
    [TestCase("future", true, true, true, true)]
    [Property("TestCase", "TC-PLN-050")]
    public Task The_page_offers_only_what_the_month_allows(
        string kind, bool add, bool deletePlanned, bool deletePaid, bool deleteAll) => InTheCurrentMonthAsync(async current =>
    {
        var month = kind switch { "past" => "2020-01", "future" => "2090-12", _ => current };
        var bills = await CategoryIdAsync("Bills");
        await Planned.SeedAsync(month, "Gym", 10m, bills);
        await Planned.PayAsync(await Planned.SeedAsync(month, "Rent", 20m, bills), 20m, bills);

        await Plan.GotoAsync(month);

        // Control first, so the page is complete before anything is expected to be missing.
        await Expect(Plan.EditLink("Gym")).ToBeVisibleAsync();
        await Expect(Plan.AddLink).ToHaveCountAsync(add ? 1 : 0);
        await Expect(Plan.Row("Gym").Delete).ToHaveCountAsync(deletePlanned ? 1 : 0);
        await Expect(Plan.Row("Rent").Delete).ToHaveCountAsync(deletePaid ? 1 : 0);
        await Expect(Plan.DeleteAll).ToHaveCountAsync(deleteAll ? 1 : 0);
    });

    // TC-PLN-053, state transitions: every question, Cancel first, then confirm.
    [Test]
    [Property("TestCase", "TC-PLN-053")]
    public async Task Each_delete_asks_first_and_Cancel_changes_nothing()
    {
        var bills = await CategoryIdAsync("Bills");
        await Planned.AddAsync("2091-01", "Kasko insurance", 122.54m, bills);
        await Planned.PayAsync(await Planned.AddAsync("2091-01", "rent", 500m, bills), 500m, bills);
        await Planned.AddAsync("2091-01", "gym", 40m, bills);
        await Planned.AddAsync("2091-01", "gift", 30m, bills);
        var deletes = 0;
        Page.Request += (_, request) =>
        {
            if (request.Method == "DELETE")
            {
                Interlocked.Increment(ref deletes);
            }
        };
        await Plan.GotoAsync("2091-01");

        await AskThenCancelThenConfirmAsync(
            Plan.Row("Kasko insurance").Delete, "Delete Kasko insurance from the plan? This cannot be undone.");
        await Expect(Plan.Descriptions).ToHaveTextAsync(["rent", "gym", "gift"]);

        await AskThenCancelThenConfirmAsync(Plan.Row("rent").Delete, "Delete rent from the plan? Its expense stays.");
        await Expect(Plan.Descriptions).ToHaveTextAsync(["gym", "gift"]);
        var expenses = await Context.APIRequest.GetAsync($"{TestSettings.ApiBaseUrl}/api/expenses");
        Assert.That((await expenses.JsonAsync())!.Value.GetProperty("items").GetArrayLength(), Is.EqualTo(1));

        await AskThenCancelThenConfirmAsync(Plan.DeleteAll,
            "Delete all 2 planned items of January 2091? Expenses that are already paid stay.");
        await Expect(Plan.EmptyMessage).ToBeVisibleAsync();
        Assert.That(await Planned.ItemsAsync("2091-01"), Is.Empty);

        async Task AskThenCancelThenConfirmAsync(ILocator action, string question)
        {
            var before = Volatile.Read(ref deletes);
            await action.ClickAsync();
            await Expect(Plan.Dialog.Message).ToHaveTextAsync(question);
            await Plan.Dialog.CancelButton.ClickAsync();
            await Expect(Plan.Dialog.Dialog).ToHaveCountAsync(0);
            Assert.That(Volatile.Read(ref deletes), Is.EqualTo(before), "Cancel must not send a request.");

            await action.ClickAsync();
            await Plan.Dialog.ConfirmButton.ClickAsync();
            await Expect(Plan.Dialog.Dialog).ToHaveCountAsync(0);
        }
    }

    // TC-PLN-053, boundary value: one item is written in the singular.
    [Test]
    [Property("TestCase", "TC-PLN-053")]
    public async Task Delete_all_of_one_item_asks_in_the_singular()
    {
        await Planned.AddAsync("2091-01", "gym", 40m, await CategoryIdAsync("Bills"));
        await Plan.GotoAsync("2091-01");

        await Plan.DeleteAll.ClickAsync();

        await Expect(Plan.Dialog.Message)
            .ToHaveTextAsync("Delete 1 planned item of January 2091? Expenses that are already paid stay.");
    }

    // TC-PLN-067, error guessing: an item is added in another tab while the question is open.
    [Test]
    [Property("TestCase", "TC-PLN-067")]
    public async Task Delete_all_deletes_nothing_when_an_item_was_added_while_the_question_was_open()
    {
        var bills = await CategoryIdAsync("Bills");
        await Planned.AddAsync("2091-01", "gym", 40m, bills);
        await Plan.GotoAsync("2091-01");
        await Plan.DeleteAll.ClickAsync();
        await Expect(Plan.Dialog.Message)
            .ToHaveTextAsync("Delete 1 planned item of January 2091? Expenses that are already paid stay.");
        await Planned.AddAsync("2091-01", "rent", 600m, bills);

        await Plan.Dialog.ConfirmButton.ClickAsync();

        await Expect(Plan.ActionError)
            .ToHaveTextAsync("An item was added to January 2091 in the meantime. Nothing was deleted.");
        await Expect(Plan.Descriptions).ToHaveTextAsync(["gym", "rent"]);

        // The new question counts both, and confirming it deletes both.
        await Plan.DeleteAll.ClickAsync();
        await Expect(Plan.Dialog.Message)
            .ToHaveTextAsync("Delete all 2 planned items of January 2091? Expenses that are already paid stay.");
        await Plan.Dialog.ConfirmButton.ClickAsync();
        await Expect(Plan.EmptyMessage).ToBeVisibleAsync();
        await Expect(Plan.ActionError).ToHaveCountAsync(0);
    }

    // TC-PLN-053, the current month: a planned item can be deleted.
    [Test]
    [Property("TestCase", "TC-PLN-053")]
    public Task A_planned_item_of_the_current_month_is_deleted_after_the_question() =>
        InTheCurrentMonthAsync(async month =>
        {
            await Planned.AddAsync(month, "gym", 40m, await CategoryIdAsync("Bills"));
            await Plan.GotoAsync(month);

            await Plan.Row("gym").Delete.ClickAsync();
            await Expect(Plan.Dialog.Message).ToHaveTextAsync("Delete gym from the plan? This cannot be undone.");
            await Plan.Dialog.ConfirmButton.ClickAsync();

            await Expect(Plan.EmptyMessage).ToBeVisibleAsync();
        });

    // TC-PLN-056 (the delete; the change is in PlannedChangeTests), error guessing.
    [Test]
    [Property("TestCase", "TC-PLN-056")]
    public async Task Deleting_an_item_that_was_deleted_says_so_and_refreshes_the_plan()
    {
        var bills = await CategoryIdAsync("Bills");
        var id = await Planned.AddAsync("2090-12", "Gym", 10m, bills);
        await Planned.AddAsync("2090-12", "Rent", 20m, bills);
        await Plan.GotoAsync("2090-12");
        await Planned.DeleteAsync(id);

        await Plan.Row("Gym").Delete.ClickAsync();
        await Plan.Dialog.ConfirmButton.ClickAsync();

        await Expect(Plan.ActionError).ToHaveTextAsync("This planned item no longer exists.");
        await Expect(Plan.Descriptions).ToHaveTextAsync(["Rent"]);

        // The message belongs to that month.
        await Plan.Next.ClickAsync();
        await Plan.ShowsAsync("January 2091");
        await Expect(Plan.ActionError).ToHaveCountAsync(0);
    }

    // TC-PLN-062, error guessing: the list is out of date; the refusal is shown and the plan is read again.
    [Test]
    [Property("TestCase", "TC-PLN-062")]
    public Task An_action_on_an_out_of_date_list_is_refused_and_explained() => InTheCurrentMonthAsync(async month =>
    {
        var bills = await CategoryIdAsync("Bills");
        var a = await Planned.AddAsync(month, "A item", 10m, bills);
        var b = await Planned.AddAsync(month, "B item", 20m, bills);
        var c = await Planned.AddAsync(month, "C item", 30m, bills);
        await Planned.AddAsync(month, "Control item", 40m, bills);
        await Planned.SkipAsync(b);
        await Plan.GotoAsync(month);

        await Planned.PayAsync(a, 10m, bills);
        await Plan.Row("A item").Skip.ClickAsync();

        await Expect(Plan.ActionError).ToHaveTextAsync("This item is already paid.");
        await Expect(Plan.Row("A item").State).ToHaveTextAsync("Paid");

        await Planned.UndoSkipAsync(b);
        await Planned.PayAsync(b, 20m, bills);
        await Plan.Row("B item").UndoSkip.ClickAsync();

        await Expect(Plan.ActionError).ToHaveTextAsync("This item is already paid.");
        await Expect(Plan.Row("B item").State).ToHaveTextAsync("Paid");

        await Planned.PayAsync(c, 30m, bills);
        await Plan.Row("C item").Delete.ClickAsync();
        await Plan.Dialog.ConfirmButton.ClickAsync();

        await Expect(Plan.ActionError).ToHaveTextAsync("A paid item of the current month cannot be deleted.");
        await Expect(Plan.Row("C item").State).ToHaveTextAsync("Paid");
        await Expect(Plan.Row("C item").Delete).ToHaveCountAsync(0);
        Assert.That(await Planned.ItemsAsync(month), Has.Count.EqualTo(4), "Nothing else may change.");

        // Control: an item that did not change.
        await Plan.Row("Control item").Skip.ClickAsync();

        await Expect(Plan.Row("Control item").State).ToHaveTextAsync("Skipped");
        await Expect(Plan.ActionError).ToHaveCountAsync(0);
    });

    // TC-PLN-062, Delete all: the page offers it only in a future month, so the refusal of the server is stood in for.
    [Test]
    [Property("TestCase", "TC-PLN-062")]
    public async Task A_refused_Delete_all_is_explained()
    {
        await Planned.AddAsync("2090-12", "gym", 40m, await CategoryIdAsync("Bills"));
        await Plan.GotoAsync("2090-12");
        await Page.RouteAsync("**/api/planned-expenses?**", route => route.Request.Method == "DELETE"
            ? route.FulfillAsync(new()
            {
                Status = 409,
                ContentType = "application/problem+json",
                Body = """{"detail":"All items can be deleted only in a future month."}""",
            })
            : route.ContinueAsync());

        await Plan.DeleteAll.ClickAsync();
        await Plan.Dialog.ConfirmButton.ClickAsync();

        await Expect(Plan.ActionError).ToHaveTextAsync("All items can be deleted only in a future month.");
        await Expect(Plan.Descriptions).ToHaveTextAsync(["gym"]);
    }

    // TC-PLN-064, error guessing: Back while an action is running, and then it fails. Without a message the user would
    // believe that it was done.
    [TestCase("skip", "POST")]
    [TestCase("delete", "DELETE")]
    [Property("TestCase", "TC-PLN-064")]
    public async Task An_action_that_fails_after_Back_names_its_month(string action, string method)
    {
        var bills = await CategoryIdAsync("Bills");
        await Planned.AddAsync("2090-12", "gym", 40m, bills);
        await Planned.AddAsync("2091-01", "rent", 600m, bills);
        await Plan.GotoAsync("2090-12");
        await Plan.Next.ClickAsync();
        await Plan.ShowsAsync("January 2091");
        var answer = await HeldAnswer.OnAsync(Page, method, "/api/planned-expenses", 409, """{"detail":"This item is already paid."}""");
        if (action == "skip")
        {
            await Plan.Row("rent").Skip.ClickAsync();
        }
        else
        {
            await Plan.Row("rent").Delete.ClickAsync();
            await Plan.Dialog.ConfirmButton.ClickAsync();
        }

        await answer.Asked;
        await Page.GoBackAsync();
        await Plan.ShowsAsync("December 2090");
        await Expect(Plan.ActionError).ToHaveCountAsync(0);
        answer.Release();

        await Expect(Plan.ActionError).ToHaveTextAsync("The plan of January 2091 was not changed. This item is already paid.");
        await Expect(Plan.Month).ToHaveTextAsync("December 2090");
        await Expect(Plan.Descriptions).ToHaveTextAsync(["gym"]);
        await Expect(Plan.Row("gym").Skip).ToBeEnabledAsync();
    }

    // Not a test case of its own: a second click while the first is running sends nothing.
    [Test]
    public async Task A_double_click_on_Skip_sends_one_request()
    {
        await Planned.AddAsync("2090-12", "gym", 40m, await CategoryIdAsync("Bills"));
        await Plan.GotoAsync("2090-12");
        var held = new TaskCompletionSource<IRoute>(TaskCreationOptions.RunContinuationsAsynchronously);
        var requests = 0;
        await Page.RouteAsync("**/api/planned-expenses/*/skip", async route =>
        {
            if (Interlocked.Increment(ref requests) == 1)
            {
                held.SetResult(route);
            }
            else
            {
                await route.ContinueAsync();
            }
        });

        await Plan.Row("gym").Skip.DblClickAsync();
        // With a limit: a page that sends no request must fail the test, not hang it.
        var first = await held.Task.WaitAsync(TimeSpan.FromMilliseconds(Timeouts.AppLoad));
        await Expect(Plan.Row("gym").Skip).ToBeDisabledAsync();
        await first.ContinueAsync();

        await Expect(Plan.Row("gym").State).ToHaveTextAsync("Skipped");
        Assert.That(Volatile.Read(ref requests), Is.EqualTo(1), "The second click must not send a request.");
    }

    // Keyboard and screen reader (story notes, risk R12): the used button is gone, and the focus is not lost with it.
    // State transitions: the item stays, the next one takes its place, the last one is deleted, no item is left.
    [Test]
    public async Task The_focus_stays_in_the_plan_after_an_action()
    {
        var bills = await CategoryIdAsync("Bills");
        foreach (var description in new[] { "First", "Second", "Third" })
        {
            await Planned.AddAsync("2090-12", description, 10m, bills);
        }

        await Plan.GotoAsync("2090-12");

        await PressAsync(Plan.Row("Second").Skip);
        await ExpectFocusOnAsync("Second");
        await PressAsync(Plan.Row("Second").UndoSkip);
        await ExpectFocusOnAsync("Second");

        await DeleteByKeyboardAsync("Second");
        await ExpectFocusOnAsync("Third");
        await DeleteByKeyboardAsync("Third");
        await ExpectFocusOnAsync("First");
        await DeleteByKeyboardAsync("First");
        await Expect(Plan.Title).ToBeFocusedAsync();

        static async Task PressAsync(ILocator button)
        {
            await button.FocusAsync();
            await button.PressAsync("Enter");
        }

        async Task DeleteByKeyboardAsync(string description)
        {
            await PressAsync(Plan.Row(description).Delete);
            await Expect(Plan.Dialog.Dialog).ToBeFocusedAsync();
            await PressAsync(Plan.Dialog.ConfirmButton);
            await Expect(Plan.Row(description).State).ToHaveCountAsync(0);
        }

        Task ExpectFocusOnAsync(string description) =>
            Expect(Plan.Descriptions.Filter(new() { HasText = description })).ToBeFocusedAsync();
    }

    [Test]
    public async Task The_focus_goes_to_the_title_after_Delete_all_and_back_to_Copy_after_Cancel()
    {
        await Planned.AddAsync("2090-12", "Gym", 10m, await CategoryIdAsync("Bills"));
        await Plan.GotoAsync("2090-12");

        await Plan.Copy.Open.ClickAsync();
        await Plan.Copy.Cancel.ClickAsync();
        await Expect(Plan.Copy.Open).ToBeFocusedAsync();

        await Plan.DeleteAll.ClickAsync();
        await Plan.Dialog.ConfirmButton.ClickAsync();
        await Expect(Plan.EmptyMessage).ToBeVisibleAsync();
        await Expect(Plan.Title).ToBeFocusedAsync();
    }

    // The same for what opens without an action of the list: the pages of an item, and the month after a copy.
    [Test]
    public async Task The_focus_is_on_the_title_of_the_page_that_opens()
    {
        await Planned.AddAsync("2090-12", "Gym", 10m, await CategoryIdAsync("Bills"));
        await Plan.GotoAsync("2090-12");

        await Plan.EditLink("Gym").ClickAsync();
        await Expect(Page.GetByTestId("planned-item-title")).ToBeFocusedAsync();
        await Form.CancelButton.ClickAsync();
        await Plan.ShowsAsync("December 2090");

        await Plan.Row("Gym").Pay.ClickAsync();
        await Expect(new PayPlannedPage(Page).Title).ToBeFocusedAsync();
        await Page.GoBackAsync();
        await Plan.ShowsAsync("December 2090");

        await Plan.Copy.Open.ClickAsync();
        await Plan.Copy.Item("Gym").CheckAsync();
        await Plan.Copy.Confirm.ClickAsync();
        await Plan.ShowsAsync("January 2091");
        await Expect(Plan.Title).ToBeFocusedAsync();
    }
}
