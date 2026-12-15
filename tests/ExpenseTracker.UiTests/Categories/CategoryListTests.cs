using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

namespace ExpenseTracker.UiTests.Categories;

/// <summary>The category list: the predefined categories and the status filter (US-CAT-01, US-CAT-03/AC14).</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class CategoryListTests : CategoriesUiTestBase
{
    [Test]
    [Property("TestCase", "TC-CAT-001")]
    public async Task New_user_sees_the_predefined_categories_in_order_with_a_color_swatch_each()
    {
        var list = new CategoriesPage(Page);

        await list.GotoAsync();

        Assert.That(await list.ReadNamesAsync(), Is.EqualTo(CategoriesApi.Predefined.Select(c => c.Name)));
        foreach (var (name, color) in CategoriesApi.Predefined)
        {
            await Expect(list.Swatch(name)).ToHaveAttributeAsync("data-color", color);
        }
    }

    // EP: active (the default), archived, all.
    [Test]
    [Property("TestCase", "TC-CAT-030")]
    public async Task Status_filter_shows_active_archived_or_all_categories_and_marks_the_archived_one()
    {
        await Categories.ArchiveAsync((await Categories.FindAsync("Travel")).Id);
        var list = new CategoriesPage(Page);

        await list.GotoAsync();
        await Expect(list.Row("Food")).ToHaveCountAsync(1);
        await Expect(list.Row("Travel")).ToHaveCountAsync(0);
        await Expect(list.ArchivedBadge("Food")).ToHaveCountAsync(0);

        await list.StatusFilter.SelectOptionAsync("Archived");
        await Expect(list.Rows).ToHaveCountAsync(1);
        await Expect(list.Row("Travel")).ToHaveCountAsync(1);

        await list.StatusFilter.SelectOptionAsync("All");
        await Expect(list.Rows).ToHaveCountAsync(9);
        await Expect(list.ArchivedBadge("Travel")).ToHaveCountAsync(1);
        await Expect(list.ArchivedBadge("Food")).ToHaveCountAsync(0);
    }
}
