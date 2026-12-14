using System.Net;
using System.Net.Http.Json;

using Dapper;

using ExpenseTracker.Infrastructure.Identity;
using ExpenseTracker.Infrastructure.Persistence.Migrations;

using Microsoft.Data.SqlClient;

namespace ExpenseTracker.IntegrationTests.Categories;

/// <summary>US-CAT-01 notes: users that exist when categories are introduced get the predefined set once.</summary>
public sealed class CategoryMigrationTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    // The palette table in docs/test-cases/03-categories.md.
    private static readonly (string Name, string Color)[] Predefined =
    [
        ("Bills", "#1565C0"),
        ("Clothing", "#6A1B9A"),
        ("Entertainment", "#AD1457"),
        ("Food", "#2E7D32"),
        ("Fuel", "#E65100"),
        ("Health", "#C62828"),
        ("Housing", "#6D4C41"),
        ("Other", "#546E7A"),
        ("Travel", "#00796B"),
    ];

    // TC-CAT-004.
    [Fact]
    public async Task Existing_users_get_the_predefined_categories_once()
    {
        await using var database = await MigrationDatabase.CreateAtAsync("AddAccountsAndCards");
        var email = ApiFactory.UniqueEmail();
        var existing = new AppUser { UserName = email, Email = email };
        await using (var context = database.CreateContext())
        {
            context.Users.Add(existing);
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await database.MigrateAsync();

        await using var db = await database.OpenConnectionAsync();
        Assert.Equal(Predefined, await CategoriesAsync(db, email));

        // The copy skips names the user already has, so running it again adds nothing.
        await db.ExecuteAsync(AddCategories.CopyPredefinedCategoriesSql);
        Assert.Equal(Predefined, await CategoriesAsync(db, email));

        // A user registered after the migration gets the set from the registration only.
        var newEmail = ApiFactory.UniqueEmail();
        await RegisterAsync(database, newEmail);
        Assert.Equal(Predefined, await CategoriesAsync(db, newEmail));
    }

    private async Task RegisterAsync(MigrationDatabase database, string email)
    {
        await using var app = factory.WithDatabase(database);
        using var client = app.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/auth/register", new { email, password = "Lozinka123" }, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private static async Task<List<(string Name, string Color)>> CategoriesAsync(SqlConnection db, string email)
    {
        var rows = await db.QueryAsync<(string Name, string Color)>(
            """
            SELECT c.Name, c.Color FROM Categories AS c
            JOIN AspNetUsers AS u ON u.Id = c.UserId
            WHERE u.Email = @email AND c.IsArchived = 0
            ORDER BY c.Name
            """,
            new { email });

        return [.. rows];
    }
}
