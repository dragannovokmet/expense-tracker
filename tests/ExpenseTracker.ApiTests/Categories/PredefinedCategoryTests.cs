namespace ExpenseTracker.ApiTests.Categories;

/// <summary>US-CAT-01: use predefined categories.</summary>
public sealed class PredefinedCategoryTests : CategoryApiTestBase
{
    // TC-CAT-001 (API part).
    [Test]
    public async Task New_user_gets_the_predefined_categories_with_their_colors_in_order()
    {
        var categories = await ListAsync(Me);

        Assert.That(categories.Select(c => (c.Name, c.Color)), Is.EqualTo(Predefined));
    }

    // TC-CAT-002.
    [Test]
    public async Task A_change_by_one_user_does_not_affect_another_user()
    {
        var other = await NewUserAsync();

        await ChangeAsync(Me, (await FindAsync(Me, "Food")).Id, "Groceries", Green);
        await ChangeAsync(Me, (await FindAsync(Me, "Fuel")).Id, "Fuel", Indigo);
        await ArchiveOkAsync(Me, (await FindAsync(Me, "Travel")).Id);
        await AddOkAsync(Me, "Kindergarten");

        var mine = await ListAsync(Me);
        var theirs = await ListAsync(other, "all");

        Assert.Multiple(() =>
        {
            // Control: the changes happened.
            Assert.That(mine.Select(c => c.Name), Does.Contain("Groceries").And.Contain("Kindergarten").And.No.Member("Travel"));
            Assert.That(mine.Single(c => c.Name == "Fuel").Color, Is.EqualTo(Indigo));

            Assert.That(theirs.Select(c => (c.Name, c.Color)), Is.EqualTo(Predefined));
            Assert.That(theirs.Select(c => c.IsArchived), Has.All.False);
        });
    }

    // TC-AUTH-013.
    [Test]
    public async Task User_registered_later_gets_exactly_the_predefined_categories()
    {
        await ChangeAsync(Me, (await FindAsync(Me, "Food")).Id, "Groceries", Green);
        await AddOkAsync(Me, "Kindergarten");

        // Control: the first user's list did change.
        Assert.That((await ListAsync(Me)).Select(c => c.Name), Does.Contain("Groceries").And.Contain("Kindergarten"));

        var later = await NewUserAsync();

        Assert.That((await ListAsync(later, "all")).Select(c => (c.Name, c.Color)), Is.EqualTo(Predefined));
    }

    // TC-CAT-003 (API part).
    [Test]
    public async Task Categories_are_sorted_by_name_with_Other_last()
    {
        await KeepOnlyAsync(Me, "Other");
        foreach (var name in new[] { "zoo", "Cipele", "apple", "Čaj", "Ćevapi", "Banana", "Dom", "Đački dom" })
        {
            await AddOkAsync(Me, name);
        }

        var first = (await ListAsync(Me)).Select(c => c.Name).ToList();

        await ChangeAsync(Me, (await FindAsync(Me, "Other")).Id, "Razno", Green);
        var renamed = (await ListAsync(Me)).Select(c => c.Name).ToList();

        await AddOkAsync(Me, "other");
        var withOther = (await ListAsync(Me)).Select(c => c.Name).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(first, Is.EqualTo(new[] { "apple", "Banana", "Čaj", "Ćevapi", "Cipele", "Đački dom", "Dom", "zoo", "Other" }));
            Assert.That(renamed, Is.EqualTo(new[] { "apple", "Banana", "Čaj", "Ćevapi", "Cipele", "Đački dom", "Dom", "Razno", "zoo" }));
            Assert.That(withOther, Is.EqualTo(new[] { "apple", "Banana", "Čaj", "Ćevapi", "Cipele", "Đački dom", "Dom", "Razno", "zoo", "other" }));
        });
    }
}
