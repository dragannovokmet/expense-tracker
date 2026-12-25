using ExpenseTracker.UiTests.Components;
using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

namespace ExpenseTracker.UiTests.Groups;

/// <summary>Creating and changing a group (US-GRP-01). The rules with many values are unit and API tests.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class GroupFormTests : GroupsUiTestBase
{
    [Test]
    [Property("TestCase", "TC-GRP-001")]
    public async Task A_saved_group_is_shown_with_its_note_and_period_and_without_expenses()
    {
        await SpendAsync(10m, day: 2);
        await List.GotoAsync();
        await List.AddGroupButton.ClickAsync();
        await Form.ShownAsync();

        // Control: a rejected save stays on the form.
        await Form.SaveButton.ClickAsync();
        await Expect(Form.NameError).ToHaveTextAsync("Name is required.");
        await Expect(Page).ToHaveURLAsync(Address("/groups/new"));

        await Form.Name.FillAsync("Trip to Mostar");
        await Form.Note.FillAsync("Weekend");
        await Form.From.FillAsync("2026-11-01");
        await Form.To.FillAsync("2026-11-03");
        await Form.SaveButton.ClickAsync();

        await Group.ShownAsync("Trip to Mostar");
        await Expect(Group.Note).ToHaveTextAsync("Weekend");
        await Expect(Group.Period).ToHaveTextAsync("2026-11-01 to 2026-11-03");
        await Expect(Group.EmptyMessage).ToHaveTextAsync("No expenses in this group.");

        await Form.GotoNewAsync();
        await Form.Name.FillAsync("Basket");
        await Form.SaveButton.ClickAsync();

        await Group.ShownAsync("Basket");
        await Expect(Group.Note).ToHaveCountAsync(0);
        await Expect(Group.Period).ToHaveCountAsync(0);
    }

    // BVA: typing stops at 50; a longer pasted name is kept whole and reported.
    [Test]
    [Property("TestCase", "TC-GRP-002")]
    public async Task The_form_rejects_an_empty_name_and_a_pasted_name_of_51_characters()
    {
        await Form.GotoNewAsync();

        await Form.SaveButton.ClickAsync();
        await Expect(Form.NameError).ToHaveTextAsync("Name is required.");

        await Form.Name.PressSequentiallyAsync(new string('a', 51));
        await Expect(Form.Name).ToHaveValueAsync(new string('a', 50));

        // Fill puts the whole value in at once, like a paste.
        await Form.Name.FillAsync(new string('a', 51));
        await Form.SaveButton.ClickAsync();
        await Expect(Form.NameError).ToHaveTextAsync("Name can have at most 50 characters.");
        Assert.That(await Groups.ListAsync(), Is.Empty);
    }

    [Test]
    [Property("TestCase", "TC-GRP-003")]
    public async Task A_name_that_another_group_has_is_rejected_on_the_form()
    {
        await Groups.AddAsync("Basket");
        await Form.GotoNewAsync();

        await Form.Name.FillAsync(" basket ");
        await Form.SaveButton.ClickAsync();
        await Expect(Form.NameError).ToHaveTextAsync("You already have a group with this name.");

        await Form.Name.FillAsync("Basket 2");
        await Form.SaveButton.ClickAsync();
        await Group.ShownAsync("Basket 2");
    }

    [Test]
    [Property("TestCase", "TC-GRP-004")]
    public async Task The_form_reports_a_note_and_a_period_that_break_a_rule()
    {
        await Form.GotoNewAsync();
        await Form.Name.FillAsync("Trip");

        await Form.Note.FillAsync(new string('a', 1001));
        await Form.From.FillAsync("2026-11-02");
        await Form.To.FillAsync("2026-11-01");
        await Form.SaveButton.ClickAsync();

        await Expect(Form.NoteError).ToHaveTextAsync("Note can have at most 1000 characters.");
        await Expect(Form.PeriodError).ToHaveTextAsync("The start of the period cannot be after its end.");
        Assert.That(await Groups.ListAsync(), Is.Empty);

        await Form.Note.FillAsync(new string('a', 1000));
        await Form.From.FillAsync("2026-11-01");
        await Form.SaveButton.ClickAsync();
        await Group.ShownAsync("Trip");
        await Expect(Group.Period).ToHaveTextAsync("2026-11-01 to 2026-11-01");
    }

    [TestCase("2026-11-01", null, "From 2026-11-01")]
    [TestCase(null, "2026-11-02", "Until 2026-11-02")]
    [Property("TestCase", "TC-GRP-004")]
    public async Task A_period_open_on_one_side_is_saved_and_shown(string? from, string? to, string shown)
    {
        await Form.GotoNewAsync();
        await Form.Name.FillAsync("Trip");
        await Form.From.FillAsync(from ?? string.Empty);
        await Form.To.FillAsync(to ?? string.Empty);

        await Form.SaveButton.ClickAsync();

        await Group.ShownAsync("Trip");
        await Expect(Group.Period).ToHaveTextAsync(shown);
    }

    // AC22: the browser reports a half-typed date as empty, and the group must not be saved without it.
    [Test]
    [Property("TestCase", "TC-GRP-004")]
    public async Task A_part_of_a_date_is_not_saved_as_no_date()
    {
        await Form.GotoNewAsync();
        await Form.Name.FillAsync("Trip");
        await Form.From.FocusAsync();
        await Page.Keyboard.TypeAsync("12");
        Assert.That(await Form.From.EvaluateAsync<bool>("e => e.validity.badInput"), Is.True,
            "Setup: the date must be half typed.");

        await Form.SaveButton.ClickAsync();

        await Expect(Form.FromError).ToHaveTextAsync("Date is not valid.");
        Assert.That(await Groups.ListAsync(), Is.Empty);

        // Control: without a period the group is saved.
        await Form.From.FillAsync(string.Empty);
        await Form.GotoNewAsync();
        await Form.Name.FillAsync("Trip");
        await Form.SaveButton.ClickAsync();
        await Group.ShownAsync("Trip");
    }

    [Test]
    [Property("TestCase", "TC-GRP-005")]
    public async Task A_changed_group_is_shown_with_the_new_values_and_the_same_expenses()
    {
        var id = await Groups.AddAsync("Basket", "Weekly", "2026-11-01", "2026-11-02");
        await Groups.PutInAsync(id, await BingoAsync(), await PharmacyAsync());
        await Group.GotoAsync(id);
        await Group.EditButton.ClickAsync();
        await Form.ShownAsync();
        await Expect(Form.Name).ToHaveValueAsync("Basket");
        await Expect(Form.From).ToHaveValueAsync("2026-11-01");

        await Form.Name.FillAsync("Big basket");
        await Form.Note.FillAsync("Monthly");
        await Form.From.FillAsync("2026-11-20");
        await Form.To.FillAsync("2026-11-21");
        await Form.SaveButton.ClickAsync();

        await Group.ShownAsync("Big basket");
        await Expect(Page).ToHaveURLAsync(Address($"/groups/{id}"));
        await Expect(Group.Period).ToHaveTextAsync("2026-11-20 to 2026-11-21");
        await Expect(Group.Totals).ToHaveTextAsync("KM 60.58");

        await Group.EditButton.ClickAsync();
        await Form.ShownAsync();
        await Form.Note.FillAsync(string.Empty);
        await Form.From.FillAsync(string.Empty);
        await Form.To.FillAsync(string.Empty);
        await Form.SaveButton.ClickAsync();

        await Group.ShownAsync("Big basket");
        await Expect(Group.Period).ToHaveCountAsync(0);
        await Expect(Group.Note).ToHaveCountAsync(0);
        await Expect(Group.Expenses).ToHaveCountAsync(2);
    }

    // Not a test case of its own: the request reaches the API, but the body of the answer is lost on the way.
    [Test]
    public async Task A_group_saved_with_an_answer_without_a_body_leads_to_the_list()
    {
        await Page.RouteAsync("**/api/groups", async route =>
        {
            if (route.Request.Method != "POST")
            {
                await route.ContinueAsync();
                return;
            }

            var response = await route.FetchAsync();
            await route.FulfillAsync(new() { Response = response, Body = string.Empty });
        });
        await Form.GotoNewAsync();
        await Form.Name.FillAsync("Basket");

        await Form.SaveButton.ClickAsync();

        await Expect(Page).ToHaveURLAsync(Address("/groups"));
        await Expect(List.Names).ToHaveTextAsync(new[] { "Basket" });
        await Expect(Form.Form).ToHaveCountAsync(0);
    }

    [Test]
    [Property("TestCase", "TC-GRP-008")]
    public async Task A_double_click_on_Save_creates_one_group()
    {
        await Form.GotoNewAsync();
        await Form.Name.FillAsync("Basket");
        var requests = 0;
        Page.Request += (_, request) =>
        {
            if (request.Method == "POST" && request.Url.EndsWith("/api/groups", StringComparison.Ordinal))
            {
                requests++;
            }
        };

        await Form.SaveButton.DblClickAsync();

        await Group.ShownAsync("Basket");
        Assert.That(requests, Is.EqualTo(1));
        Assert.That(await Groups.ListAsync(), Has.Count.EqualTo(1));
    }
}
