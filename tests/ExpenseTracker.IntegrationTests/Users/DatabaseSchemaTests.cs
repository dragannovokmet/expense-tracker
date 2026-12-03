using Dapper;

namespace ExpenseTracker.IntegrationTests.Users;

/// <summary>
/// Verifies the database schema created by the EF Core migrations
/// using direct SQL queries, independently of the EF Core model.
/// </summary>
public sealed class DatabaseSchemaTests
{
    [Fact]
    public async Task Migrations_create_the_user_and_session_tables()
    {
        await using var db = await TestDatabase.OpenConnectionAsync();

        var actualTables = (await db.QueryAsync<string>(
            """
            SELECT TABLE_NAME
            FROM INFORMATION_SCHEMA.TABLES
            WHERE TABLE_SCHEMA = 'dbo'
              AND TABLE_TYPE = 'BASE TABLE'
            """)).ToHashSet();

        var expectedTables = new HashSet<string>
        {
            "AspNetUsers",
            "AspNetUserClaims",
            "AspNetUserLogins",
            "AspNetUserTokens",
            "UserSessions",
        };

        // The actual tables contain all expected tables (other tables may exist too).
        Assert.Superset(expectedTables, actualTables);
    }

    [Fact]
    public async Task Role_tables_are_not_created()
    {
        await using var db = await TestDatabase.OpenConnectionAsync();

        var roleTables = await db.QueryAsync<string>(
            """
            SELECT TABLE_NAME
            FROM INFORMATION_SCHEMA.TABLES
            WHERE TABLE_SCHEMA = 'dbo'
              AND TABLE_TYPE = 'BASE TABLE'
              AND TABLE_NAME LIKE 'AspNet%Role%'
            """);

        Assert.Empty(roleTables);
    }

    // TC-AUTH-033 (database part): only a unique index stops two registrations that arrive at the same moment.
    [Fact]
    public async Task Email_index_is_unique()
    {
        await using var db = await TestDatabase.OpenConnectionAsync();

        var isUnique = await db.QuerySingleOrDefaultAsync<bool?>(
            """
            SELECT is_unique
            FROM sys.indexes
            WHERE name = 'EmailIndex'
              AND object_id = OBJECT_ID('dbo.AspNetUsers')
            """);

        Assert.True(isUnique.HasValue, "EmailIndex does not exist.");
        Assert.True(isUnique.Value, "EmailIndex must be unique.");
    }
}
