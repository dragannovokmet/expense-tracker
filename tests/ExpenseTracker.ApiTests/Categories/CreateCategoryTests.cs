using Dapper;

namespace ExpenseTracker.ApiTests.Categories;

/// <summary>US-CAT-02: create a custom category.</summary>
public sealed class CreateCategoryTests : CategoryApiTestBase
{
    // TC-CAT-005 (API and database part).
    [Test]
    public async Task Custom_category_is_stored_and_listed_in_its_place()
    {
        var response = await AddAsync(Me, "Kindergarten", Indigo);

        Assert.That(response.Status, Is.EqualTo(201));
        var added = await CategoryAsync(response);
        var names = (await ListAsync(Me)).Select(c => c.Name).ToList();
        await using var db = await OpenDatabaseAsync();
        var stored = await db.QuerySingleAsync<(string Name, string Color)>(
            "SELECT Name, Color FROM Categories WHERE Id = @Id", new { added.Id });

        Assert.Multiple(() =>
        {
            Assert.That(stored, Is.EqualTo(("Kindergarten", Indigo)));
            Assert.That(names.IndexOf("Kindergarten"), Is.EqualTo(names.IndexOf("Housing") + 1));
        });
    }

    // TC-CAT-006.
    [TestCase(" fuel ")]
    [TestCase("FUEL")]
    [TestCase("ciscenje")]
    [TestCase("CIŠĆENJE")]
    public async Task Duplicate_name_is_rejected_regardless_of_case_diacritics_and_spaces(string name)
    {
        await AddOkAsync(Me, "Čišćenje");

        var response = await AddAsync(Me, name);

        Assert.That(response.Status, Is.EqualTo(409));
        Assert.That(await FieldErrorAsync(response, "name"), Is.EqualTo(DuplicateMessage));
        Assert.That(await ListAsync(Me, "all"), Has.Count.EqualTo(10));
    }

    // TC-CAT-006 (controls). The database must not treat different emoji as the same name.
    [TestCase("Fuel 2")]
    [TestCase("Lunch 🍕")]
    public async Task Different_name_is_accepted(string name)
    {
        await AddOkAsync(Me, "Lunch 🍔");

        var response = await AddAsync(Me, name);

        Assert.That(response.Status, Is.EqualTo(201), await response.TextAsync());
    }

    // TC-CAT-007.
    [Test]
    public async Task Same_name_is_allowed_for_another_user()
    {
        var other = await NewUserAsync();
        await AddOkAsync(other, "Kindergarten");

        var response = await AddAsync(Me, "Kindergarten");

        Assert.That(response.Status, Is.EqualTo(201));
    }

    // TC-CAT-008 (API part).
    [Test]
    public async Task Name_of_30_characters_is_accepted_and_spaces_around_it_are_not_stored()
    {
        var name = new string('a', 30);

        var response = await AddAsync(Me, $"  {name}  ");

        Assert.That(response.Status, Is.EqualTo(201));
        Assert.That((await CategoryAsync(response)).Name, Is.EqualTo(name));
    }

    // TC-CAT-008 (API part).
    [TestCase("", "Name is required.")]
    [TestCase("   ", "Name is required.")]
    [TestCase(null, "Name is required.")]
    [TestCase("abcdefghijklmnopqrstuvwxyzabcde", "Name can have at most 30 characters.")]
    [TestCase("Fu\nel", "Name cannot contain line breaks or tabs.")]
    [TestCase("Fu\tel", "Name cannot contain line breaks or tabs.")]
    [TestCase("Fu\u200Bel", "Name cannot contain invisible characters.")]
    public async Task Invalid_name_is_rejected(string? name, string message)
    {
        var response = await AddAsync(Me, name);

        Assert.That(response.Status, Is.EqualTo(400));
        Assert.That(await FieldErrorAsync(response, "name"), Is.EqualTo(message));
        Assert.That(await ListAsync(Me, "all"), Has.Count.EqualTo(9));
    }

    // TC-CAT-009 (API and database part).
    [TestCase("Čišćenje i održavanje")]
    [TestCase("Đački dom")]
    public async Task Local_characters_are_kept_exactly(string name)
    {
        var added = await AddOkAsync(Me, name);

        await using var db = await OpenDatabaseAsync();
        var stored = await db.QuerySingleAsync<string>("SELECT Name FROM Categories WHERE Id = @Id", new { added.Id });

        Assert.Multiple(() =>
        {
            Assert.That(added.Name, Is.EqualTo(name));
            Assert.That(stored, Is.EqualTo(name));
        });
    }

    // TC-CAT-010 (API part).
    [Test]
    public async Task Category_without_a_color_gets_the_first_unused_and_then_the_least_used_one()
    {
        // The archived Travel still counts as using Teal.
        await ArchiveOkAsync(Me, (await FindAsync(Me, "Travel")).Id);

        var colors = new List<string>();
        foreach (var name in new[] { "First", "Second", "Third", "Fourth" })
        {
            colors.Add((await AddOkAsync(Me, name)).Color);
        }

        var chosen = await AddOkAsync(Me, "Control", Red);

        Assert.Multiple(() =>
        {
            Assert.That(colors, Is.EqualTo(new[] { Indigo, Olive, Cyan, Green }));
            Assert.That(chosen.Color, Is.EqualTo(Red));
        });
    }

    // TC-CAT-011 (API part).
    [Test]
    public async Task Color_in_lower_case_is_stored_in_upper_case()
    {
        var response = await AddAsync(Me, "Kindergarten", "#2e7d32");

        Assert.That(response.Status, Is.EqualTo(201));
        Assert.That((await CategoryAsync(response)).Color, Is.EqualTo(Green));
    }

    // TC-CAT-011 (API part).
    [TestCase("#FFFFFF")]
    [TestCase("red")]
    [TestCase("#12345")]
    [TestCase("")]
    public async Task Color_outside_the_palette_is_rejected(string color)
    {
        var response = await AddAsync(Me, "Kindergarten", color);

        Assert.That(response.Status, Is.EqualTo(400));
        Assert.That(await FieldErrorAsync(response, "color"), Is.EqualTo(ColorMessage));
        Assert.That(await ListAsync(Me, "all"), Has.Count.EqualTo(9));
    }
}
