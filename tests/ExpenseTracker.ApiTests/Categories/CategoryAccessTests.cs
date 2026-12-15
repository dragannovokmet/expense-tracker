using Dapper;

namespace ExpenseTracker.ApiTests.Categories;

/// <summary>US-AUTH-04: categories of another user.</summary>
public sealed class CategoryAccessTests : CategoryApiTestBase
{
    // TC-CAT-031.
    [Test]
    public async Task List_contains_only_the_users_own_categories()
    {
        var other = await NewUserAsync();
        var mineAdded = await AddOkAsync(Me, "Mine");
        var theirsAdded = await AddOkAsync(other, "Theirs");

        var mine = await ListAsync(Me, "all");
        var theirs = await ListAsync(other, "all");

        Assert.Multiple(() =>
        {
            Assert.That(mine, Has.Count.EqualTo(10).And.Member(mineAdded));
            Assert.That(theirs, Has.Count.EqualTo(10).And.Member(theirsAdded));
            Assert.That(mine.Select(c => c.Id).Intersect(theirs.Select(c => c.Id)), Is.Empty);
        });
    }

    // TC-CAT-032.
    [Test]
    public async Task Another_users_category_cannot_be_changed()
    {
        var other = await NewUserAsync();
        var own = await AddOkAsync(Me, "Mine", Indigo);
        var theirs = await AddOkAsync(other, "Theirs", Indigo);

        // Control: every operation works on an own category.
        Assert.That((await ChangeAsync(Me, own.Id, "Renamed", Olive)).Status, Is.EqualTo(200));
        Assert.That((await PostActionAsync(Me, own.Id, "archive")).Status, Is.EqualTo(204));
        Assert.That((await PostActionAsync(Me, own.Id, "restore")).Status, Is.EqualTo(204));
        Assert.That((await DeleteAsync(Me, own.Id)).Status, Is.EqualTo(204));

        Assert.That((await ChangeAsync(Me, theirs.Id, "Renamed", Olive)).Status, Is.EqualTo(404), "rename and recolor");
        Assert.That((await PostActionAsync(Me, theirs.Id, "archive")).Status, Is.EqualTo(404), "archive");
        Assert.That((await PostActionAsync(Me, theirs.Id, "restore")).Status, Is.EqualTo(404), "restore");
        Assert.That((await DeleteAsync(Me, theirs.Id)).Status, Is.EqualTo(404), "delete");

        await using var db = await OpenDatabaseAsync();
        var stored = await db.QuerySingleAsync<(string Name, string Color, bool IsArchived)>(
            "SELECT Name, Color, IsArchived FROM Categories WHERE Id = @Id", new { theirs.Id });

        Assert.That(stored, Is.EqualTo(("Theirs", Indigo, false)));
    }
}
