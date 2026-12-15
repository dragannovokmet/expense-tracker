using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;
using ExpenseTracker.UiTests.Pages;

namespace ExpenseTracker.UiTests.Categories;

/// <summary>Automatic accessibility check of the category pages (TC-CAT-033, risk R12).</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class AccessibilityTests : CategoriesUiTestBase
{
    // The rules of the test plan (5.1): WCAG 2.1 level A and AA.
    private static readonly string[] Wcag21AaTags = ["wcag2a", "wcag2aa", "wcag21a", "wcag21aa"];

    // EG: one test goes through every state of the pages, because axe only checks what is on the screen at that moment.
    [Test]
    [Property("TestCase", "TC-CAT-033")]
    public async Task Category_pages_have_no_WCAG_2_1_AA_violations()
    {
        var travel = await Categories.FindAsync("Travel");
        await Categories.ArchiveAsync(travel.Id);
        var food = await Categories.FindAsync("Food");
        var list = new CategoriesPage(Page);
        var form = new CategoryFormPage(Page);
        var details = new CategoryDetailsPage(Page);

        await list.GotoAsync();
        await Expect(list.Row("Food")).ToHaveCountAsync(1);
        await AssertNoViolationsAsync("category list, active");

        await list.StatusFilter.SelectOptionAsync("Archived");
        await Expect(list.Rows).ToHaveCountAsync(1);
        await AssertNoViolationsAsync("category list, archived");

        await list.StatusFilter.SelectOptionAsync("All");
        await Expect(list.Rows).ToHaveCountAsync(9);
        await AssertNoViolationsAsync("category list, all");

        await form.GotoAsync();
        await AssertNoViolationsAsync("new category form with the color choice");

        await form.SaveButton.ClickAsync();
        await Expect(form.NameError).ToBeVisibleAsync();
        await AssertNoViolationsAsync("new category form with an error");

        await form.Name.FillAsync("travel");
        await form.SaveButton.ClickAsync();
        await Expect(form.RestoreInsteadButton).ToBeVisibleAsync();
        await AssertNoViolationsAsync("archived-name message with Restore");

        await details.GotoAsync(food.Id);
        await details.DeleteButton.ClickAsync();
        await Expect(details.Dialog.Message).ToBeVisibleAsync();
        await AssertNoViolationsAsync("delete category question");

        // A category with expenses cannot be deleted (US-CAT-03/AC7). Expenses do not exist yet, so the answer of
        // the API is replaced here; the page shown is the real one. The text is the message of the API.
        await Page.RouteAsync($"**/api/categories/{food.Id}", async route =>
        {
            if (route.Request.Method == "DELETE")
            {
                await route.FulfillAsync(new()
                {
                    Status = 409,
                    ContentType = "application/problem+json",
                    Body = "{\"detail\":\"This category has expenses. Archive it instead.\"}",
                });
            }
            else
            {
                await route.ContinueAsync();
            }
        });
        await details.Dialog.ConfirmButton.ClickAsync();
        await Expect(details.ActionError).ToContainTextAsync("This category has expenses. Archive it instead.");
        await AssertNoViolationsAsync("category that cannot be deleted");
    }

    private async Task AssertNoViolationsAsync(string state)
    {
        var result = await Page.RunAxe(new AxeRunOptions { RunOnly = new RunOnlyOptions { Type = "tag", Values = [.. Wcag21AaTags] } });

        var report = result.Violations
            .Select(v => $"{v.Id} ({v.Impact}): {v.Help}; elements: {string.Join(" | ", v.Nodes.Select(n => $"{n.Html} {n.Any.FirstOrDefault()?.Message}"))}");
        Assert.That(report, Is.Empty, $"Accessibility violations on: {state}");
    }
}
