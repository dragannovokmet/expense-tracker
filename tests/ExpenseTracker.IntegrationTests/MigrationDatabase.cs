using ExpenseTracker.Infrastructure.Persistence;

using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace ExpenseTracker.IntegrationTests;

/// <summary>
/// A database of its own for one test that changes the schema (a migration, a forced failure), because the
/// shared database (<see cref="TestDatabase"/>) must not change under other tests. It is created empty
/// and dropped after the test.
/// </summary>
public sealed class MigrationDatabase : IAsyncDisposable
{
    private readonly DbContextOptions<AppDbContext> _options;

    private MigrationDatabase(string connectionString)
    {
        ConnectionString = connectionString;
        _options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(connectionString).Options;
    }

    public string ConnectionString { get; }

    /// <summary>
    /// The name starts with the name of the integration test database and ends with a new ID, so no
    /// other database can be dropped.
    /// </summary>
    public static async Task<MigrationDatabase> CreateAtAsync(string? migration = null, string suffix = "")
    {
        var connectionString = new SqlConnectionStringBuilder(TestDatabase.ConnectionString)
        {
            InitialCatalog = $"{TestDatabase.DatabaseName}_{Guid.NewGuid():N}{suffix}",
        }.ConnectionString;

        var database = new MigrationDatabase(connectionString);
        await database.MigrateAsync(migration);

        return database;
    }

    /// <summary>Migrates to the given migration, or to the latest one.</summary>
    public async Task MigrateAsync(string? migration = null)
    {
        await using var db = CreateContext();

        await db.GetService<IMigrator>().MigrateAsync(migration, TestContext.Current.CancellationToken);
    }

    public AppDbContext CreateContext() => new(_options);

    public async Task<SqlConnection> OpenConnectionAsync()
    {
        var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);

        return connection;
    }

    public async ValueTask DisposeAsync()
    {
        await using var db = CreateContext();
        await db.Database.EnsureDeletedAsync();
    }
}
