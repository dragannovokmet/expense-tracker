using System.Globalization;

using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Planned;

/// <summary>Copying a month to the next one (US-PLN-04).</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class PlannedCopyTests : PlannedUiTestBase
{
    private const string Source = "2090-12";
    private const string Target = "2091-01";

    // TC-PLN-038, state transitions: the chosen items arrive as they were planned, whatever their state.
    [Test]
    [Property("TestCase", "TC-PLN-038")]
    public async Task Only_the_chosen_items_are_copied_as_they_were_planned()
    {
        var bills = await CategoryIdAsync("Bills");
        var account = await Accounts.AddBankAccountAsync("UC", AccountsApi.UniCredit);
        var card = await Accounts.AddCardAsync(account, "Visa", "4821");
        await Planned.AddAsync(new
        {
            month = Source, description = "rent", amount = 600m, currency = "BAM", categoryId = bills,
            expectedDate = "2090-12-05", paymentMethod = "Card", accountId = account, cardId = card, note = "flat",
        });
        await Planned.PayAsync(await Planned.AddAsync(Source, "Kasko", 122.54m, bills), 124.10m, bills);
        await Planned.SkipAsync(await Planned.AddAsync(Source, "gym", 50m, bills));
        await Planned.AddAsync(Source, "gift", 80m, bills);
        await Plan.GotoAsync(Source);

        await Expect(Plan.Copy.Open).ToHaveTextAsync("Copy to January 2091");
        await Plan.Copy.Open.ClickAsync();
        await Plan.Copy.Item("rent").CheckAsync();
        await Plan.Copy.Item("Kasko").CheckAsync();
        await Plan.Copy.Item("gym").CheckAsync();
        await Plan.Copy.Confirm.ClickAsync();

        // AC20: the month the items went to is opened.
        await Plan.ShowsAsync("January 2091");
        Assert.That(new Uri(Page.Url).PathAndQuery, Is.EqualTo("/planned?month=2091-01"));
        await Expect(Plan.Descriptions).ToHaveTextAsync(["rent", "Kasko", "gym"]);
        await Expect(Plan.Row("rent").Amount).ToHaveTextAsync("KM 600.00");
        await Expect(Plan.Row("Kasko").Amount).ToHaveTextAsync("KM 122.54");
        await Expect(Plan.Row("gym").Amount).ToHaveTextAsync("KM 50.00");
        foreach (var item in new[] { "rent", "Kasko", "gym" })
        {
            await Expect(Plan.Row(item).State).ToHaveTextAsync("Planned");
            await Expect(Plan.Row(item).Paid).ToBeEmptyAsync();
        }

        var copies = await Planned.ItemsAsync(Target);
        var rent = copies.Single(i => i.GetProperty("description").GetString() == "rent");
        Assert.Multiple(() =>
        {
            Assert.That(rent.GetProperty("expectedDate").GetString(), Is.EqualTo("2091-01-05"));
            Assert.That(rent.GetProperty("accountId").GetGuid(), Is.EqualTo(account));
            Assert.That(rent.GetProperty("cardId").GetGuid(), Is.EqualTo(card));
            Assert.That(rent.GetProperty("note").GetString(), Is.EqualTo("flat"));
        });
        Assert.That(await Planned.ItemsAsync(Source), Has.Count.EqualTo(4), "The copied month does not change.");
        Assert.That(await ExpenseCountAsync(), Is.EqualTo(1), "A copy makes no expense.");
    }

    // TC-PLN-040, equivalence partitions: nothing, one, cleared, all.
    [Test]
    [Property("TestCase", "TC-PLN-040")]
    public async Task Nothing_is_chosen_in_advance()
    {
        var bills = await CategoryIdAsync("Bills");
        foreach (var description in new[] { "rent", "gym", "gift" })
        {
            await Planned.AddAsync(Source, description, 10m, bills);
        }

        await Plan.GotoAsync(Source);
        await Plan.Copy.Open.ClickAsync();

        await Expect(Plan.Copy.Items).ToHaveCountAsync(3);
        foreach (var description in new[] { "rent", "gym", "gift" })
        {
            await Expect(Plan.Copy.Item(description)).Not.ToBeCheckedAsync();
        }

        await Expect(Plan.Copy.Confirm).ToBeDisabledAsync();
        await Expect(Plan.Copy.Items).ToHaveTextAsync(
            ["rent · KM 10.00 · Planned", "gym · KM 10.00 · Planned", "gift · KM 10.00 · Planned"]);
        await Plan.Copy.Item("gym").CheckAsync();
        await Expect(Plan.Copy.Confirm).ToBeEnabledAsync();
        await Plan.Copy.Item("gym").UncheckAsync();
        await Expect(Plan.Copy.Confirm).ToBeDisabledAsync();

        await Plan.Copy.SelectAll.ClickAsync();
        foreach (var description in new[] { "rent", "gym", "gift" })
        {
            await Expect(Plan.Copy.Item(description)).ToBeCheckedAsync();
        }

        await Plan.Copy.Confirm.ClickAsync();

        await Plan.ShowsAsync("January 2091");
        await Expect(Plan.Descriptions).ToHaveTextAsync(["rent", "gym", "gift"]);
    }

    // TC-PLN-041, state transitions: a month with a plan is left as it is; Cancel and Edit existing.
    [Test]
    [Property("TestCase", "TC-PLN-041")]
    public async Task A_month_that_has_a_plan_is_not_changed()
    {
        var bills = await CategoryIdAsync("Bills");
        await Planned.AddAsync(Source, "rent", 10m, bills);
        var old = await Planned.AddAsync(Target, "old", 20m, bills);
        await Plan.GotoAsync(Source);

        await CopyRentAsync();

        await Expect(Plan.Copy.HasPlanMessage).ToHaveTextAsync("January 2091 already has a plan.");
        await Expect(Plan.Copy.EditExisting).ToBeVisibleAsync();
        await Expect(Plan.Copy.Replace).ToBeVisibleAsync();
        await Plan.Copy.Cancel.ClickAsync();

        await Expect(Plan.Copy.Panel).ToHaveCountAsync(0);
        await Expect(Plan.Month).ToHaveTextAsync("December 2090");
        await Expect(Plan.Descriptions).ToHaveTextAsync(["rent"]);
        Assert.That(await Planned.ItemsAsync(Target), Has.Count.EqualTo(1));

        await CopyRentAsync();
        await Plan.Copy.EditExisting.ClickAsync();

        await Plan.ShowsAsync("January 2091");
        await Expect(Plan.Descriptions).ToHaveTextAsync(["old"]);

        // Control: the only item of January is deleted, then the copy goes through.
        await Planned.DeleteAsync(old);
        await Plan.GotoAsync(Source);
        await CopyRentAsync();

        await Plan.ShowsAsync("January 2091");
        await Expect(Plan.Descriptions).ToHaveTextAsync(["rent"]);
    }

    // TC-PLN-042, state transitions: the question, then the whole plan of the month is replaced.
    [Test]
    [Property("TestCase", "TC-PLN-042")]
    public async Task Delete_all_and_copy_replaces_the_plan_of_the_month()
    {
        var bills = await CategoryIdAsync("Bills");
        await Planned.AddAsync(Source, "rent", 10m, bills);
        await Planned.AddAsync(Source, "gym", 20m, bills);
        await Planned.AddAsync(Source, "gift", 30m, bills);
        await Planned.PayAsync(await Planned.AddAsync(Target, "old paid", 40m, bills), 40m, bills);
        await Planned.AddAsync(Target, "old one", 50m, bills);
        await Planned.AddAsync(Target, "old two", 60m, bills);
        await Planned.AddAsync("2091-02", "february", 70m, bills);
        await Plan.GotoAsync(Source);

        await AskToReplaceAsync("rent", "gym");

        await Expect(Plan.Dialog.Message).ToHaveTextAsync(
            "Delete all 3 planned items of January 2091 and copy 2? Expenses that are already paid stay.");
        await Expect(Plan.Dialog.ConfirmButton).ToHaveTextAsync("Delete and copy");
        await Plan.Dialog.ConfirmButton.ClickAsync();

        await Plan.ShowsAsync("January 2091");
        await Expect(Plan.Descriptions).ToHaveTextAsync(["rent", "gym"]);
        Assert.That(await ExpenseCountAsync(), Is.EqualTo(1), "The expense of the paid item stays.");
        Assert.That(await Planned.ItemsAsync(Source), Has.Count.EqualTo(3));
        Assert.That(await Planned.ItemsAsync("2091-02"), Has.Count.EqualTo(1));
    }

    // TC-PLN-042, boundary value: one item is written in the singular.
    [Test]
    [Property("TestCase", "TC-PLN-042")]
    public async Task Replacing_one_item_asks_in_the_singular()
    {
        var bills = await CategoryIdAsync("Bills");
        await Planned.AddAsync(Source, "rent", 10m, bills);
        await Planned.AddAsync(Source, "gym", 20m, bills);
        await Planned.AddAsync(Target, "old", 30m, bills);
        await Plan.GotoAsync(Source);

        await AskToReplaceAsync("rent", "gym");

        await Expect(Plan.Dialog.Message).ToHaveTextAsync(
            "Delete 1 planned item of January 2091 and copy 2? Expenses that are already paid stay.");
    }

    // TC-PLN-042, error guessing: the month was emptied after the refusal, so there is nothing to ask about.
    [Test]
    [Property("TestCase", "TC-PLN-042")]
    public async Task A_next_month_emptied_in_the_meantime_is_copied_to_without_a_question()
    {
        var bills = await CategoryIdAsync("Bills");
        await Planned.AddAsync(Source, "rent", 10m, bills);
        var old = await Planned.AddAsync(Target, "old", 20m, bills);
        var bodies = new System.Collections.Concurrent.ConcurrentQueue<string>();
        Page.Request += (_, request) =>
        {
            if (request.Method == "POST" && request.Url.EndsWith("/api/planned-expenses/copy", StringComparison.Ordinal))
            {
                bodies.Enqueue(request.PostData!);
            }
        };
        await Plan.GotoAsync(Source);
        await CopyRentAsync();
        await Expect(Plan.Copy.HasPlanMessage).ToBeVisibleAsync();
        await Planned.DeleteAsync(old);

        await Plan.Copy.Replace.ClickAsync();

        await Plan.ShowsAsync("January 2091");
        await Expect(Plan.Descriptions).ToHaveTextAsync(["rent"]);
        await Expect(Plan.Dialog.Dialog).ToHaveCountAsync(0);
        Assert.That(bodies, Has.Count.EqualTo(2));
        Assert.That(bodies.Last(), Does.Contain("\"replace\":false"), "Nothing may be deleted without a question.");
    }

    // TC-PLN-043, error guessing: the number for the question cannot be read.
    [Test]
    [Property("TestCase", "TC-PLN-043")]
    public async Task When_the_next_month_cannot_be_read_nothing_is_asked_or_replaced()
    {
        var bills = await CategoryIdAsync("Bills");
        await Planned.AddAsync(Source, "rent", 10m, bills);
        await Planned.AddAsync(Target, "old", 20m, bills);
        await Plan.GotoAsync(Source);
        await CopyRentAsync();
        await Expect(Plan.Copy.HasPlanMessage).ToBeVisibleAsync();
        await Page.RouteAsync($"**/api/planned-expenses?month={Target}", route => route.AbortAsync());

        await Plan.Copy.Replace.ClickAsync();

        await Expect(Plan.Copy.Error).ToHaveTextAsync("Could not load the plan. Try again.");
        await Expect(Plan.Dialog.Dialog).ToHaveCountAsync(0);
        await Expect(Plan.Copy.Replace).ToBeEnabledAsync();
        var items = await Planned.ItemsAsync(Target);
        Assert.That(items.Select(i => i.GetProperty("description").GetString()), Is.EqualTo(new[] { "old" }));
    }

    // TC-PLN-043, error guessing: Cancel at the second question sends nothing.
    [Test]
    [Property("TestCase", "TC-PLN-043")]
    public async Task Cancel_at_the_second_question_keeps_the_old_plan()
    {
        var bills = await CategoryIdAsync("Bills");
        await Planned.AddAsync(Source, "rent", 10m, bills);
        await Planned.AddAsync(Target, "old", 20m, bills);
        var copies = 0;
        Page.Request += (_, request) =>
        {
            if (request.Method == "POST" && request.Url.EndsWith("/api/planned-expenses/copy", StringComparison.Ordinal))
            {
                Interlocked.Increment(ref copies);
            }
        };
        await Plan.GotoAsync(Source);

        await AskToReplaceAsync("rent");
        await Plan.Dialog.CancelButton.ClickAsync();

        await Expect(Plan.Dialog.Dialog).ToHaveCountAsync(0);
        await Expect(Plan.Copy.HasPlanMessage).ToBeVisibleAsync();
        Assert.That(Volatile.Read(ref copies), Is.EqualTo(1), "Only the first try, without replacing, was sent.");
        var items = await Planned.ItemsAsync(Target);
        Assert.That(items.Select(i => i.GetProperty("description").GetString()), Is.EqualTo(new[] { "old" }));
    }

    // TC-PLN-068, error guessing: an item is added to the next month while the question is open.
    [Test]
    [Property("TestCase", "TC-PLN-068")]
    public async Task A_replacement_changes_nothing_when_an_item_was_added_while_the_question_was_open()
    {
        var bills = await CategoryIdAsync("Bills");
        await Planned.AddAsync(Source, "rent", 10m, bills);
        await Planned.AddAsync(Target, "old", 20m, bills);
        await Plan.GotoAsync(Source);
        await AskToReplaceAsync("rent");
        await Expect(Plan.Dialog.Message).ToHaveTextAsync(
            "Delete 1 planned item of January 2091 and copy 1? Expenses that are already paid stay.");
        await Planned.AddAsync(Target, "late", 30m, bills);

        await Plan.Dialog.ConfirmButton.ClickAsync();

        await Expect(Plan.Copy.Error)
            .ToHaveTextAsync("An item was added to January 2091 in the meantime. Nothing was deleted.");
        await Expect(Plan.Copy.Item("rent")).ToBeCheckedAsync();
        var items = await Planned.ItemsAsync(Target);
        Assert.That(items.Select(i => i.GetProperty("description").GetString()), Is.EqualTo(new[] { "old", "late" }));

        // The new question counts both, and confirming it replaces both.
        await Plan.Copy.Confirm.ClickAsync();
        await Plan.Copy.Replace.ClickAsync();
        await Expect(Plan.Dialog.Message).ToHaveTextAsync(
            "Delete all 2 planned items of January 2091 and copy 1? Expenses that are already paid stay.");
        await Plan.Dialog.ConfirmButton.ClickAsync();
        await Plan.ShowsAsync("January 2091");
        await Expect(Plan.Descriptions).ToHaveTextAsync(["rent"]);
    }

    // TC-PLN-044: a past month takes no copy; the current month with a plan cannot be replaced.
    [Test]
    [Property("TestCase", "TC-PLN-044")]
    public Task A_past_target_gets_no_copy_and_the_current_month_no_replacement() => InTheCurrentMonthAsync(async current =>
    {
        var month = DateOnly.ParseExact($"{current}-01", "yyyy-MM-dd", CultureInfo.InvariantCulture);
        var previous = month.AddMonths(-1).ToString("yyyy-MM", CultureInfo.InvariantCulture);
        var bills = await CategoryIdAsync("Bills");
        await Planned.SeedAsync("2020-01", "long ago", 5m, bills);
        await Planned.SeedAsync(previous, "rent", 10m, bills);
        await Planned.AddAsync(current, "old", 20m, bills);

        await Plan.GotoAsync("2020-01");
        await Expect(Plan.EditLink("long ago")).ToBeVisibleAsync();
        await Expect(Plan.Copy.Open).ToHaveCountAsync(0);

        await Plan.GotoAsync(previous);
        await CopyRentAsync();

        var name = month.ToString("MMMM yyyy", CultureInfo.InvariantCulture);
        await Expect(Plan.Copy.HasPlanMessage).ToHaveTextAsync($"{name} already has a plan.");
        await Expect(Plan.Copy.EditExisting).ToBeVisibleAsync();
        await Expect(Plan.Copy.Cancel).ToBeVisibleAsync();
        await Expect(Plan.Copy.Replace).ToHaveCountAsync(0);
    });

    // TC-PLN-044, AC11: the current month without a plan takes a copy of the month before.
    [Test]
    [Property("TestCase", "TC-PLN-044")]
    public Task The_current_month_without_a_plan_takes_a_copy() => InTheCurrentMonthAsync(async current =>
    {
        var month = DateOnly.ParseExact($"{current}-01", "yyyy-MM-dd", CultureInfo.InvariantCulture);
        var previous = month.AddMonths(-1).ToString("yyyy-MM", CultureInfo.InvariantCulture);
        await Planned.SeedAsync(previous, "rent", 10m, await CategoryIdAsync("Bills"));
        await Plan.GotoAsync(previous);

        await CopyRentAsync();

        await Plan.ShowsAsync(month.ToString("MMMM yyyy", CultureInfo.InvariantCulture));
        await Expect(Plan.Descriptions).ToHaveTextAsync(["rent"]);
    });

    // TC-PLN-045, error guessing: the second click of a double click sends nothing.
    [Test]
    [Property("TestCase", "TC-PLN-045")]
    public async Task A_double_click_on_Copy_copies_once()
    {
        await Planned.AddAsync(Source, "rent", 10m, await CategoryIdAsync("Bills"));
        await Plan.GotoAsync(Source);
        await Plan.Copy.Open.ClickAsync();
        await Plan.Copy.Item("rent").CheckAsync();
        var held = new TaskCompletionSource<IRoute>(TaskCreationOptions.RunContinuationsAsynchronously);
        var requests = 0;
        await Page.RouteAsync("**/api/planned-expenses/copy", async route =>
        {
            // The browser asks for permission first (CORS); only the POST is a copy.
            if (route.Request.Method == "POST" && Interlocked.Increment(ref requests) == 1)
            {
                held.SetResult(route);
            }
            else
            {
                await route.ContinueAsync();
            }
        });

        await Plan.Copy.Confirm.DblClickAsync();
        // With a limit: a page that sends no request must fail the test, not hang it.
        var first = await held.Task.WaitAsync(TimeSpan.FromMilliseconds(Timeouts.AppLoad));
        await Expect(Plan.Copy.Confirm).ToBeDisabledAsync();
        await first.ContinueAsync();

        await Plan.ShowsAsync("January 2091");
        await Expect(Plan.Descriptions).ToHaveTextAsync(["rent"]);
        await Expect(Plan.Copy.Error).ToHaveCountAsync(0);
        Assert.That(Volatile.Read(ref requests), Is.EqualTo(1), "The second click must not send a request.");
    }

    // TC-PLN-047, boundary values: the last month, the month before it, and a month without items.
    [Test]
    [Property("TestCase", "TC-PLN-047")]
    public async Task Copy_is_not_offered_without_items_or_after_the_last_month()
    {
        var bills = await CategoryIdAsync("Bills");
        await Planned.AddAsync("2100-12", "last", 10m, bills);
        await Planned.AddAsync("2100-11", "before last", 10m, bills);

        await Plan.GotoAsync("2100-12");
        await Expect(Plan.EditLink("last")).ToBeVisibleAsync();
        await Expect(Plan.Copy.Open).ToHaveCountAsync(0);

        await Plan.GotoAsync("2090-05");
        await Expect(Plan.EmptyMessage).ToBeVisibleAsync();
        await Expect(Plan.Copy.Open).ToHaveCountAsync(0);

        // Control.
        await Plan.GotoAsync("2100-11");
        await Expect(Plan.Copy.Open).ToHaveTextAsync("Copy to December 2100");
    }

    // TC-PLN-048, state transitions: what is archived is copied and marked.
    [Test]
    [Property("TestCase", "TC-PLN-048")]
    public async Task An_item_with_archived_records_is_copied_and_marked()
    {
        var travel = await CategoryIdAsync("Travel");
        var bills = await CategoryIdAsync("Bills");
        var account = await Accounts.AddBankAccountAsync("IN", AccountsApi.Intesa);
        var card = await Accounts.AddCardAsync(account, "Visa", "1234");
        await Planned.AddAsync(new
        {
            month = Source, description = "trip", amount = 10m, currency = "BAM", categoryId = travel,
            paymentMethod = "Card", accountId = account, cardId = card,
        });
        await Planned.AddAsync(Source, "control", 20m, bills);
        await Categories.ArchiveAsync(travel);
        await Accounts.ArchiveAccountAsync(account);
        await Plan.GotoAsync(Source);

        await Plan.Copy.Open.ClickAsync();
        await Plan.Copy.SelectAll.ClickAsync();
        await Plan.Copy.Confirm.ClickAsync();

        await Plan.ShowsAsync("January 2091");
        var trip = Page.GetByTestId("planned-row").Filter(new() { HasText = "trip" });
        await Expect(trip.GetByTestId("planned-category")).ToHaveTextAsync("Travel");
        await Expect(trip.GetByTestId("planned-category-archived")).ToHaveTextAsync("Archived");
        await Expect(trip.GetByTestId("planned-payment")).ToHaveTextAsync("Card · IN · Visa 1234");
        await Expect(trip.GetByTestId("planned-payment-archived")).ToHaveTextAsync("Archived");
        var control = Page.GetByTestId("planned-row").Filter(new() { HasText = "control" });
        await Expect(control.GetByTestId("planned-category")).ToHaveTextAsync("Bills");
        await Expect(control.GetByTestId("planned-category-archived")).ToHaveCountAsync(0);
    }

    // TC-PLN-061, error guessing: a chosen item was deleted in another tab.
    [Test]
    [Property("TestCase", "TC-PLN-061")]
    public async Task A_chosen_item_that_was_deleted_stops_the_copy()
    {
        var bills = await CategoryIdAsync("Bills");
        await Planned.AddAsync(Source, "A item", 10m, bills);
        var b = await Planned.AddAsync(Source, "B item", 20m, bills);
        await Plan.GotoAsync(Source);
        await Plan.Copy.Open.ClickAsync();
        await Plan.Copy.SelectAll.ClickAsync();
        await Planned.DeleteAsync(b);

        await Plan.Copy.Confirm.ClickAsync();

        await Expect(Plan.Copy.Error).ToHaveTextAsync("Item is not valid.");
        await Expect(Plan.Copy.Items).ToHaveCountAsync(1);
        await Expect(Plan.Copy.Item("A item")).ToBeCheckedAsync();
        await Expect(Plan.Month).ToHaveTextAsync("December 2090"); // AC20: a refusal leaves the month open.
        Assert.That(await Planned.ItemsAsync(Target), Is.Empty);

        // Control: A alone is copied.
        await Plan.Copy.Confirm.ClickAsync();

        await Plan.ShowsAsync("January 2091");
        await Expect(Plan.Descriptions).ToHaveTextAsync(["A item"]);
    }

    // TC-PLN-061, the only chosen item was deleted.
    [Test]
    [Property("TestCase", "TC-PLN-061")]
    public async Task When_no_chosen_item_is_left_Copy_is_disabled()
    {
        var bills = await CategoryIdAsync("Bills");
        await Planned.AddAsync(Source, "A item", 10m, bills);
        var b = await Planned.AddAsync(Source, "B item", 20m, bills);
        await Plan.GotoAsync(Source);
        await Plan.Copy.Open.ClickAsync();
        await Plan.Copy.Item("B item").CheckAsync();
        await Planned.DeleteAsync(b);

        await Plan.Copy.Confirm.ClickAsync();

        await Expect(Plan.Copy.Error).ToHaveTextAsync("Item is not valid.");
        await Expect(Plan.Copy.Items).ToHaveCountAsync(1);
        await Expect(Plan.Copy.Item("A item")).Not.ToBeCheckedAsync();
        await Expect(Plan.Copy.Confirm).ToBeDisabledAsync();
        Assert.That(await Planned.ItemsAsync(Target), Is.Empty);
    }

    // TC-PLN-061, deleted between the second question and the confirmation.
    [Test]
    [Property("TestCase", "TC-PLN-061")]
    public async Task A_replacement_with_a_deleted_item_deletes_nothing()
    {
        var bills = await CategoryIdAsync("Bills");
        await Planned.AddAsync(Source, "A item", 10m, bills);
        var b = await Planned.AddAsync(Source, "B item", 20m, bills);
        await Planned.AddAsync(Target, "old", 30m, bills);
        await Plan.GotoAsync(Source);
        await AskToReplaceAsync("A item", "B item");
        await Expect(Plan.Dialog.Dialog).ToBeVisibleAsync();
        await Planned.DeleteAsync(b);

        await Plan.Dialog.ConfirmButton.ClickAsync();

        await Expect(Plan.Copy.Error).ToHaveTextAsync("Item is not valid.");
        await Expect(Plan.Copy.Items).ToHaveCountAsync(1);
        await Expect(Plan.Copy.Item("A item")).ToBeCheckedAsync();
        var items = await Planned.ItemsAsync(Target);
        Assert.That(items.Select(i => i.GetProperty("description").GetString()), Is.EqualTo(new[] { "old" }));
    }

    private async Task CopyRentAsync()
    {
        await Plan.Copy.Open.ClickAsync();
        await Plan.Copy.Item("rent").CheckAsync();
        await Plan.Copy.Confirm.ClickAsync();
    }

    /// <summary>Chooses the items, gets the answer that the next month has a plan, and asks to replace it.</summary>
    private async Task AskToReplaceAsync(params string[] descriptions)
    {
        await Plan.Copy.Open.ClickAsync();
        foreach (var description in descriptions)
        {
            await Plan.Copy.Item(description).CheckAsync();
        }

        await Plan.Copy.Confirm.ClickAsync();
        await Plan.Copy.Replace.ClickAsync();
    }

    private async Task<int> ExpenseCountAsync()
    {
        var response = await Context.APIRequest.GetAsync($"{TestSettings.ApiBaseUrl}/api/expenses");

        return (await response.JsonAsync())!.Value.GetProperty("items").GetArrayLength();
    }

    // TC-PLN-065, error guessing: Back while a copy is running, and then it fails.
    [Test]
    [Property("TestCase", "TC-PLN-065")]
    public async Task A_copy_that_fails_after_Back_says_that_nothing_was_copied()
    {
        var bills = await CategoryIdAsync("Bills");
        await Planned.AddAsync("2090-11", "gym", 40m, bills);
        await Planned.AddAsync("2090-12", "rent", 600m, bills);
        await Plan.GotoAsync("2090-11");
        await Plan.Next.ClickAsync();
        await Plan.ShowsAsync("December 2090");
        await Plan.Copy.Open.ClickAsync();
        await Plan.Copy.Item("rent").CheckAsync();
        var answer = await HeldAnswer.OnAsync(Page, "POST", "/api/planned-expenses", 500, "{}");
        await Plan.Copy.Confirm.ClickAsync();
        await answer.Asked;

        await Page.GoBackAsync();
        await Plan.ShowsAsync("November 2090");
        await Expect(Plan.ActionError).ToHaveCountAsync(0);
        answer.Release();

        await Expect(Plan.ActionError)
            .ToHaveTextAsync("Nothing was copied to January 2091. Something went wrong. Try again.");
        await Expect(Plan.Month).ToHaveTextAsync("November 2090");
        await Expect(Plan.Descriptions).ToHaveTextAsync(["gym"]);
    }

    // TC-PLN-066, error guessing: Next while a copy is running. The month it goes to was read before the copy was made.
    [Test]
    [Property("TestCase", "TC-PLN-066")]
    public async Task A_copy_that_succeeds_after_Next_appears_in_the_open_month()
    {
        await Planned.AddAsync(Source, "rent", 600m, await CategoryIdAsync("Bills"));
        await Plan.GotoAsync(Source);
        await Plan.Copy.Open.ClickAsync();
        await Plan.Copy.Item("rent").CheckAsync();
        var copy = await HeldAnswer.OfApiAsync(Page, "POST", "/api/planned-expenses/copy");
        await Plan.Copy.Confirm.ClickAsync();
        await copy.Asked;

        await Plan.Next.ClickAsync();
        await Plan.ShowsAsync("January 2091");
        await Expect(Plan.EmptyMessage).ToHaveTextAsync("Nothing planned for this month.");
        copy.Release();

        await Expect(Plan.Descriptions).ToHaveTextAsync(["rent"]);
        await Expect(Plan.EmptyMessage).ToHaveCountAsync(0);
        await Expect(Plan.Month).ToHaveTextAsync("January 2091");
        await Expect(Plan.ActionError).ToHaveCountAsync(0);
    }

    // TC-PLN-066, the other side: the copy went to a month that is not on the screen.
    [Test]
    [Property("TestCase", "TC-PLN-066")]
    public async Task A_copy_that_succeeds_changes_nothing_in_a_third_month()
    {
        const string address = "/api/planned-expenses/copy";
        var bills = await CategoryIdAsync("Bills");
        await Planned.AddAsync("2090-11", "gym", 40m, bills);
        await Planned.AddAsync(Source, "rent", 600m, bills);
        await Plan.GotoAsync(Source);
        await Plan.Copy.Open.ClickAsync();
        await Plan.Copy.Item("rent").CheckAsync();
        var copy = await HeldAnswer.OfApiAsync(Page, "POST", address);
        await Plan.Copy.Confirm.ClickAsync();
        await copy.Asked;

        await Plan.Previous.ClickAsync();
        await Plan.ShowsAsync("November 2090");
        var response = await Page.RunAndWaitForResponseAsync(
            () => { copy.Release(); return Task.CompletedTask; }, r => r.Url.Contains(address));
        await response.FinishedAsync();

        // The page answers a click made after the copy ended, so what is checked below is its state after the copy.
        await Plan.Row("gym").Delete.ClickAsync();
        await Expect(Plan.Dialog.Dialog).ToBeVisibleAsync();
        await Expect(Plan.Month).ToHaveTextAsync("November 2090");
        await Expect(Plan.Descriptions).ToHaveTextAsync(["gym"]);
        await Expect(Plan.ActionError).ToHaveCountAsync(0);
        var copies = await Planned.ItemsAsync(Target);
        Assert.That(copies.Select(i => i.GetProperty("description").GetString()), Is.EqualTo(new[] { "rent" }));
    }
}
