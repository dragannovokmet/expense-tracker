using System.Text.Json;

using Dapper;

namespace ExpenseTracker.ApiTests.Categories;

/// <summary>US-CAT-03: rename, archive, restore and delete a category.</summary>
public sealed class ManageCategoryTests : CategoryApiTestBase
{
    private const string ArchivedNameMessage = "You have an archived category with this name.";

    // TC-CAT-015.
    [TestCase("fuel", 409, DuplicateMessage)]
    [TestCase("", 400, "Name is required.")]
    [TestCase("abcdefghijklmnopqrstuvwxyzabcde", 400, "Name can have at most 30 characters.")]
    public async Task Rename_follows_the_create_rules(string name, int status, string message)
    {
        var food = await FindAsync(Me, "Food");

        var response = await ChangeAsync(Me, food.Id, name, food.Color);

        Assert.That(response.Status, Is.EqualTo(status));
        Assert.That(await FieldErrorAsync(response, "name"), Is.EqualTo(message));
        Assert.That(await FindAsync(Me, "Food"), Is.EqualTo(food));
    }

    // TC-CAT-015.
    [Test]
    public async Task Own_name_is_not_a_duplicate()
    {
        var food = await FindAsync(Me, "Food");

        var changedCase = await ChangeAsync(Me, food.Id, "FOOD", food.Color);
        var unchanged = await ChangeAsync(Me, food.Id, "FOOD", food.Color);

        Assert.That(changedCase.Status, Is.EqualTo(200));
        Assert.That(unchanged.Status, Is.EqualTo(200));
        Assert.That((await CategoryAsync(unchanged)).Name, Is.EqualTo("FOOD"));
    }

    // TC-CAT-016 (API part).
    [Test]
    public async Task Rename_to_the_name_of_an_archived_category_offers_no_restore()
    {
        await ArchiveOkAsync(Me, (await FindAsync(Me, "Travel")).Id);
        var food = await FindAsync(Me, "Food");

        var response = await ChangeAsync(Me, food.Id, "travel", food.Color);

        Assert.That(response.Status, Is.EqualTo(409));
        Assert.That(await FieldErrorAsync(response, "name"), Is.EqualTo(ArchivedNameMessage));
        Assert.That(await response.TextAsync(), Does.Not.Contain("archivedCategoryId"));
        Assert.That(await FindAsync(Me, "Food"), Is.EqualTo(food));
    }

    // TC-CAT-017 (API part).
    [Test]
    public async Task Color_can_be_changed_to_another_palette_color_only()
    {
        var food = await FindAsync(Me, "Food");

        var changed = await ChangeAsync(Me, food.Id, "Food", Indigo);
        var rejected = await ChangeAsync(Me, food.Id, "Food", "#FFFFFF");
        var withoutColor = await ChangeAsync(Me, food.Id, "Food", null);

        Assert.That(changed.Status, Is.EqualTo(200));
        Assert.That(rejected.Status, Is.EqualTo(400));
        Assert.That(await FieldErrorAsync(rejected, "color"), Is.EqualTo(ColorMessage));
        Assert.That(withoutColor.Status, Is.EqualTo(400));
        Assert.That(await FieldErrorAsync(withoutColor, "color"), Is.EqualTo(ColorMessage));
        Assert.That((await FindAsync(Me, "Food")).Color, Is.EqualTo(Indigo));
    }

    // TC-CAT-018.
    [Test]
    public async Task Category_without_expenses_goes_through_its_life_cycle()
    {
        var id = (await AddOkAsync(Me, "Kindergarten", Indigo)).Id;

        Assert.That((await PostActionAsync(Me, id, "restore")).Status, Is.EqualTo(204), "restore an active one");
        Assert.That((await PostActionAsync(Me, id, "archive")).Status, Is.EqualTo(204), "archive");
        Assert.That((await PostActionAsync(Me, id, "archive")).Status, Is.EqualTo(204), "archive an archived one");

        var renamed = await ChangeAsync(Me, id, "Preschool", Olive);
        Assert.That(renamed.Status, Is.EqualTo(200), "rename and recolor an archived one");
        Assert.That(await FindAsync(Me, "Preschool"), Is.EqualTo(new Category(id, "Preschool", Olive, true)));

        Assert.That((await PostActionAsync(Me, id, "restore")).Status, Is.EqualTo(204), "restore");
        Assert.That((await FindAsync(Me, "Preschool")).IsArchived, Is.False);

        Assert.That((await DeleteAsync(Me, id)).Status, Is.EqualTo(204), "delete an active one");
        await using var db = await OpenDatabaseAsync();
        Assert.That(await db.QuerySingleAsync<int>("SELECT COUNT(*) FROM Categories WHERE Id = @id", new { id }), Is.Zero);

        Assert.That((await ChangeAsync(Me, id, "Preschool", Olive)).Status, Is.EqualTo(404), "change a deleted one");
        Assert.That((await PostActionAsync(Me, id, "archive")).Status, Is.EqualTo(404), "archive a deleted one");
        Assert.That((await PostActionAsync(Me, id, "restore")).Status, Is.EqualTo(404), "restore a deleted one");
        Assert.That((await DeleteAsync(Me, id)).Status, Is.EqualTo(404), "delete a deleted one");

        var archived = (await AddOkAsync(Me, "Pets")).Id;
        await ArchiveOkAsync(Me, archived);
        Assert.That((await DeleteAsync(Me, archived)).Status, Is.EqualTo(204), "delete an archived one");
    }

    // TC-CAT-020 (API part, as far as it goes without expenses): a new expense will use the active list.
    [Test]
    public async Task Archived_category_is_not_in_the_active_list_until_it_is_restored()
    {
        var travel = await FindAsync(Me, "Travel");
        await ArchiveOkAsync(Me, travel.Id);
        var whileArchived = (await ListAsync(Me)).Select(c => c.Name).ToList();

        await PostActionAsync(Me, travel.Id, "restore");
        var afterRestore = (await ListAsync(Me)).Select(c => c.Name).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(whileArchived, Does.Contain("Food").And.No.Member("Travel"));
            Assert.That(afterRestore, Does.Contain("Travel"));
        });
    }

    // TC-CAT-023 (API part).
    [Test]
    public async Task Last_active_category_cannot_be_archived()
    {
        await KeepOnlyAsync(Me, "Food", "Travel");

        var first = await PostActionAsync(Me, (await FindAsync(Me, "Travel")).Id, "archive");
        var second = await PostActionAsync(Me, (await FindAsync(Me, "Food")).Id, "archive");

        Assert.That(first.Status, Is.EqualTo(204), "control: one active category is left");
        Assert.That(second.Status, Is.EqualTo(409));
        Assert.That(await DetailAsync(second), Is.EqualTo(LastActiveMessage));
        Assert.That((await FindAsync(Me, "Food")).IsArchived, Is.False);
    }

    // TC-CAT-024 (API part).
    [Test]
    public async Task Last_active_category_cannot_be_deleted_but_an_archived_one_can()
    {
        await KeepOnlyAsync(Me, "Food", "Travel");
        await ArchiveOkAsync(Me, (await FindAsync(Me, "Travel")).Id);

        var active = await DeleteAsync(Me, (await FindAsync(Me, "Food")).Id);
        var namesAfter = (await ListAsync(Me, "all")).Select(c => c.Name).ToList();
        var archived = await DeleteAsync(Me, (await FindAsync(Me, "Travel")).Id);

        Assert.That(active.Status, Is.EqualTo(409));
        Assert.That(await DetailAsync(active), Is.EqualTo(LastActiveMessage));
        Assert.That(namesAfter, Is.EqualTo(new[] { "Food", "Travel" }), "nothing is deleted");
        Assert.That(archived.Status, Is.EqualTo(204));
    }

    // TC-CAT-026.
    [Test]
    public async Task Deleted_category_does_not_block_its_name()
    {
        var travel = await FindAsync(Me, "Travel");
        Assert.That((await DeleteAsync(Me, travel.Id)).Status, Is.EqualTo(204));

        var response = await AddAsync(Me, "Travel");

        Assert.That(response.Status, Is.EqualTo(201));
        Assert.That((await CategoryAsync(response)).Id, Is.Not.EqualTo(travel.Id));
    }

    // TC-CAT-027 (API part).
    [Test]
    public async Task Archived_category_blocks_its_name_and_is_offered_for_restore()
    {
        var travel = await FindAsync(Me, "Travel");
        await ArchiveOkAsync(Me, travel.Id);

        var response = await AddAsync(Me, "travel");

        Assert.That(response.Status, Is.EqualTo(409));
        Assert.That(await FieldErrorAsync(response, "name"), Is.EqualTo(ArchivedNameMessage + " Restore it instead?"));
        using var json = JsonDocument.Parse(await response.TextAsync());
        var offered = json.RootElement.GetProperty("archivedCategoryId").GetString()!;

        Assert.That((await PostActionAsync(Me, offered, "restore")).Status, Is.EqualTo(204));

        var all = await ListAsync(Me, "all");
        Assert.That(all, Has.Count.EqualTo(9), "no category was created");
        Assert.That(all.Single(c => c.Id == travel.Id), Is.EqualTo(travel));
    }

    // TC-CAT-030 (API part).
    [TestCase("active", new[] { "Food" })]
    [TestCase("archived", new[] { "Travel" })]
    [TestCase("all", new[] { "Food", "Travel" })]
    public async Task List_is_filtered_by_status(string status, string[] expected)
    {
        await KeepOnlyAsync(Me, "Food", "Travel");
        await ArchiveOkAsync(Me, (await FindAsync(Me, "Travel")).Id);

        var categories = await ListAsync(Me, status);

        Assert.That(categories.Select(c => c.Name), Is.EqualTo(expected));
        Assert.That(categories.Select(c => c.IsArchived), Is.EqualTo(categories.Select(c => c.Name == "Travel")));
    }

    // TC-CAT-030 (API part).
    [Test]
    public async Task Unknown_status_is_rejected()
    {
        var response = await Me.Api.GetAsync("/api/categories?status=deleted");

        Assert.That(response.Status, Is.EqualTo(400));
        Assert.That(await FieldErrorAsync(response, "status"), Is.EqualTo("Status must be active, archived or all."));
    }
}
