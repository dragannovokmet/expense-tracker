using Dapper;

using ExpenseTracker.Core.Accounts;

using Microsoft.Data.SqlClient;

namespace ExpenseTracker.IntegrationTests.Accounts;

/// <summary>TC-ACC-081: the migration that computes the stored normalized account names again.</summary>
public sealed class AccountNameMigrationTests
{
    private const string PreviousMigration = "AddCategories";

    // The SQL of the migration must give the same result as the code that compares new names.
    [Fact]
    public async Task Stored_names_are_normalized_like_new_ones()
    {
        string[] names =
        [
            "Štednja", "ĐAČKI RAČUN", "Ćevapi i Žuća", "Djelo", "DJ set", "Đjeca",
            "Tekući račun – plata", "PayPal - EUR",
        ];
        await using var database = await MigrationDatabase.CreateAtAsync(PreviousMigration);
        await using var db = await database.OpenConnectionAsync();
        await AddOldAccountsAsync(db, names);

        await database.MigrateAsync();

        var stored = (await StoredAsync(db)).ToDictionary(a => a.Name, a => a.NormalizedName);
        Assert.Equal(names.Length, stored.Count);
        Assert.All(names, name => Assert.Equal(AccountRules.NormalizeName(name), stored[name]));
        // Literals, so that the test does not pass when the code and the SQL are wrong in the same way.
        Assert.Equal("stednja", stored["Štednja"]);
        Assert.Equal("dacki racun", stored["ĐAČKI RAČUN"]);
    }

    [Fact]
    public async Task Migration_stops_and_changes_nothing_when_two_names_become_the_same()
    {
        await using var database = await MigrationDatabase.CreateAtAsync(PreviousMigration);
        await using var db = await database.OpenConnectionAsync();
        await AddOldAccountsAsync(db, "Stednja", "Štednja");
        var before = await StoredAsync(db);

        var exception = await Assert.ThrowsAsync<SqlException>(() => database.MigrateAsync());

        Assert.Contains("IX_Accounts_UserId_NormalizedName", exception.Message);
        Assert.Equal(before, await StoredAsync(db));
        Assert.Equal(0, await db.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM __EFMigrationsHistory WHERE MigrationId LIKE '%NormalizeAccountNames'"));
    }

    // One new user with the accounts as the app stored them before: the normalized name in upper case.
    private static async Task AddOldAccountsAsync(SqlConnection db, params string[] names)
    {
        var userId = Guid.NewGuid().ToString();
        await db.ExecuteAsync(
            """
            INSERT INTO AspNetUsers
                (Id, EmailConfirmed, PhoneNumberConfirmed, TwoFactorEnabled, LockoutEnabled, AccessFailedCount)
            VALUES (@userId, 0, 0, 0, 0, 0)
            """,
            new { userId });

        foreach (var name in names)
        {
            await db.ExecuteAsync(
                """
                INSERT INTO Accounts (Id, UserId, Type, Name, NormalizedName, Currency, Provider, IsArchived)
                VALUES (NEWID(), @userId, 'Online', @name, @normalizedName, 'EUR', N'PayPal', 0)
                """,
                new { userId, name, normalizedName = name.ToUpperInvariant() });
        }
    }

    private static async Task<List<(string Name, string NormalizedName)>> StoredAsync(SqlConnection db) =>
        [.. await db.QueryAsync<(string, string)>("SELECT Name, NormalizedName FROM Accounts ORDER BY Id")];
}
