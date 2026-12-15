using System.Text.Json;

using Microsoft.Playwright;

namespace ExpenseTracker.ApiTests.Categories;

/// <summary>
/// Base for the category API tests. Every test has its own signed-in user (<see cref="Me"/>), who starts
/// with the predefined categories. Names and colors are those of docs/test-cases/03-categories.md.
/// </summary>
[Parallelizable(ParallelScope.Children)]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public abstract class CategoryApiTestBase : ApiTestBase
{
    protected const string Green = "#2E7D32";
    protected const string Orange = "#E65100";
    protected const string Red = "#C62828";
    protected const string Teal = "#00796B";
    protected const string Indigo = "#283593";
    protected const string Olive = "#827717";
    protected const string Cyan = "#00838F";

    protected const string DuplicateMessage = "You already have a category with this name.";
    protected const string LastActiveMessage = "At least one category must stay active.";
    protected const string ColorMessage = "Color is not valid.";

    /// <summary>The predefined categories in the expected order, with their colors.</summary>
    protected static readonly (string Name, string Color)[] Predefined =
    [
        ("Bills", "#1565C0"),
        ("Clothing", "#6A1B9A"),
        ("Entertainment", "#AD1457"),
        ("Food", Green),
        ("Fuel", Orange),
        ("Health", Red),
        ("Housing", "#6D4C41"),
        ("Travel", Teal),
        ("Other", "#546E7A"),
    ];

    protected sealed record TestUser(IAPIRequestContext Api, string Email);

    protected sealed record Category(string Id, string Name, string Color, bool IsArchived);

    /// <summary>The user of the test, signed in.</summary>
    protected TestUser Me { get; private set; } = null!;

    [SetUp]
    public async Task SignInTestUser()
    {
        Me = await NewUserAsync();
    }

    /// <summary>A further user with a client of their own, for tests about two users.</summary>
    protected async Task<TestUser> NewUserAsync()
    {
        var api = await NewContextAsync();
        var email = UniqueEmail();
        await RegisterUserAsync(api, email);

        return new TestUser(api, email);
    }

    protected static Task<IAPIResponse> AddAsync(TestUser user, string? name, string? color = null) =>
        user.Api.PostAsync("/api/categories", new() { DataObject = new { name, color } });

    protected static Task<IAPIResponse> ChangeAsync(TestUser user, string id, string? name, string? color) =>
        user.Api.PutAsync($"/api/categories/{id}", new() { DataObject = new { name, color } });

    protected static Task<IAPIResponse> PostActionAsync(TestUser user, string id, string action) =>
        user.Api.PostAsync($"/api/categories/{id}/{action}");

    protected static Task<IAPIResponse> DeleteAsync(TestUser user, string id) =>
        user.Api.DeleteAsync($"/api/categories/{id}");

    /// <summary>The list of the user, in the order of the answer.</summary>
    protected static async Task<List<Category>> ListAsync(TestUser user, string status = "active")
    {
        var response = await user.Api.GetAsync($"/api/categories?status={status}");
        Assert.That(response.Status, Is.EqualTo(200), await response.TextAsync());

        return JsonSerializer.Deserialize<List<Category>>(await response.TextAsync(), JsonSerializerOptions.Web)!;
    }

    protected static async Task<Category> FindAsync(TestUser user, string name) =>
        (await ListAsync(user, "all")).Single(c => c.Name == name);

    protected static async Task<Category> CategoryAsync(IAPIResponse response) =>
        JsonSerializer.Deserialize<Category>(await response.TextAsync(), JsonSerializerOptions.Web)!;

    /// <summary>Adds a category as the setup of a test and checks that it worked.</summary>
    protected static async Task<Category> AddOkAsync(TestUser user, string name, string? color = null)
    {
        var response = await AddAsync(user, name, color);
        Assert.That(response.Status, Is.EqualTo(201), "Setup: adding the category must succeed. " + await response.TextAsync());

        return await CategoryAsync(response);
    }

    /// <summary>Archives a category as the setup of a test and checks that it worked.</summary>
    protected static async Task ArchiveOkAsync(TestUser user, string id)
    {
        var response = await PostActionAsync(user, id, "archive");
        Assert.That(response.Status, Is.EqualTo(204), "Setup: archiving the category must succeed.");
    }

    /// <summary>Deletes every category except the named ones, as the setup of a test.</summary>
    protected static async Task KeepOnlyAsync(TestUser user, params string[] names)
    {
        foreach (var category in (await ListAsync(user, "all")).Where(c => !names.Contains(c.Name)))
        {
            var response = await DeleteAsync(user, category.Id);
            Assert.That(response.Status, Is.EqualTo(204), $"Setup: deleting {category.Name} must succeed.");
        }
    }
}
