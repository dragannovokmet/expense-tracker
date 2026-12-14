using System.Net;
using System.Net.Http.Json;

using Dapper;

namespace ExpenseTracker.IntegrationTests.Categories;

/// <summary>US-CAT-01/AC1: a new user is never left without the predefined categories.</summary>
public sealed class CategoryRegistrationTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    // TC-CAT-001 (negative part).
    [Fact]
    public async Task No_user_is_created_when_the_categories_cannot_be_saved()
    {
        await using var database = await MigrationDatabase.CreateAtAsync();
        await using var db = await database.OpenConnectionAsync();
        await db.ExecuteAsync(
            "CREATE TRIGGER RejectCategories ON Categories AFTER INSERT AS THROW 50000, 'Rejected by the test.', 1;");
        await using var app = factory.WithDatabase(database);
        using var client = app.CreateClient();
        var account = new { email = ApiFactory.UniqueEmail(), password = "Lozinka123" };

        using var rejected = await client.PostAsJsonAsync(
            "/api/auth/register", account, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.InternalServerError, rejected.StatusCode);
        Assert.Equal(0, await db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM AspNetUsers"));

        // Control: without the failure the same request creates the user.
        await db.ExecuteAsync("DROP TRIGGER RejectCategories");
        using var response = await client.PostAsJsonAsync(
            "/api/auth/register", account, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }
}
