using Dapper;

using ExpenseTracker.Core.Accounts;
using ExpenseTracker.Infrastructure.Accounts;
using ExpenseTracker.Infrastructure.Persistence;

using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ExpenseTracker.IntegrationTests.Accounts;

/// <summary>
/// Rules that the database itself enforces. The rows are written directly, past all checks in the code.
/// </summary>
public sealed class AccountStorageTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Number = "BA393380001234567863";

    // TC-ACC-014 (database part).
    [Fact]
    public async Task Database_rejects_the_same_number_in_the_same_currency()
    {
        var userId = (await factory.CreateUserAsync()).Id;
        await SaveAsync(BankAccount(userId, "First", Number, "BAM"));

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => SaveAsync(BankAccount(userId, "Second", Number, "BAM")));

        AssertDuplicateKey(exception, "IX_Accounts_UserId_Number_Currency");
    }

    // TC-ACC-015 and TC-ACC-016 (database part): the positive counterparts.
    [Fact]
    public async Task Same_number_is_allowed_in_another_currency_and_for_another_user()
    {
        var userId = (await factory.CreateUserAsync()).Id;
        var otherUserId = (await factory.CreateUserAsync()).Id;

        await SaveAsync(BankAccount(userId, "KM", Number, "BAM"));
        await SaveAsync(BankAccount(userId, "CAD", Number, "CAD"));
        await SaveAsync(BankAccount(otherUserId, "KM", Number, "BAM"));

        Assert.Equal(2, await CountAccountsAsync(userId));
        Assert.Equal(1, await CountAccountsAsync(otherUserId));
    }

    // TC-ACC-020 and TC-ACC-021 (database part).
    [Fact]
    public async Task Database_rejects_the_same_name_for_one_user()
    {
        var userId = (await factory.CreateUserAsync()).Id;
        await SaveAsync(OnlineAccount(userId, "PayPal - EUR"));

        var exception = await Assert.ThrowsAsync<DbUpdateException>(
            () => SaveAsync(OnlineAccount(userId, "paypal - eur ")));

        AssertDuplicateKey(exception, "IX_Accounts_UserId_NormalizedName");
    }

    // The number index ignores accounts without a number.
    [Fact]
    public async Task Several_online_accounts_without_a_number_are_allowed()
    {
        var userId = (await factory.CreateUserAsync()).Id;

        await SaveAsync(OnlineAccount(userId, "PayPal - EUR"));
        await SaveAsync(OnlineAccount(userId, "AirCash"));

        Assert.Equal(2, await CountAccountsAsync(userId));
    }

    // TC-ACC-056 (database part): the card goes with its account, other cards stay.
    [Fact]
    public async Task Deleting_an_account_deletes_its_cards()
    {
        var userId = (await factory.CreateUserAsync()).Id;
        var deleted = OnlineAccount(userId, "Deleted");
        var kept = OnlineAccount(userId, "Kept");
        await SaveAsync(deleted, kept, Card(deleted.Id), Card(kept.Id));

        await using var db = await TestDatabase.OpenConnectionAsync();
        await db.ExecuteAsync("DELETE FROM Accounts WHERE Id = @Id", new { deleted.Id });

        var accountsWithCards = await db.QueryAsync<Guid>(
            "SELECT AccountId FROM Cards WHERE AccountId IN @Ids", new { Ids = new[] { deleted.Id, kept.Id } });
        Assert.Equal([kept.Id], accountsWithCards);
    }

    // The stored form is checked with SQL, independently of the EF Core model.
    [Fact]
    public async Task Types_are_stored_as_text()
    {
        var userId = (await factory.CreateUserAsync()).Id;
        var account = OnlineAccount(userId, "AirCash");
        await SaveAsync(account, Card(account.Id));

        await using var db = await TestDatabase.OpenConnectionAsync();

        Assert.Equal("Online", await db.QuerySingleAsync<string>(
            "SELECT Type FROM Accounts WHERE Id = @Id", new { account.Id }));
        Assert.Equal("Prepaid", await db.QuerySingleAsync<string>(
            "SELECT Type FROM Cards WHERE AccountId = @Id", new { account.Id }));
    }

    private static Account BankAccount(string userId, string name, string number, string currency) => new()
    {
        UserId = userId,
        Type = AccountType.Bank,
        Name = name,
        NormalizedName = AccountRules.NormalizeName(name),
        Currency = currency,
        Number = number,
        Country = "BA",
    };

    private static Account OnlineAccount(string userId, string name) => new()
    {
        UserId = userId,
        Type = AccountType.Online,
        Name = name,
        NormalizedName = AccountRules.NormalizeName(name),
        Currency = "EUR",
        Provider = "PayPal",
    };

    private static Card Card(Guid accountId) =>
        new() { AccountId = accountId, Name = "Virtual", Last4 = "0042", Type = CardType.Prepaid };

    // A new context for every save, as every request has its own.
    private async Task SaveAsync(params object[] entities)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.AddRange(entities);
        await db.SaveChangesAsync();
    }

    private static async Task<int> CountAccountsAsync(string userId)
    {
        await using var db = await TestDatabase.OpenConnectionAsync();

        return await db.QuerySingleAsync<int>(
            "SELECT COUNT(*) FROM Accounts WHERE UserId = @userId", new { userId });
    }

    private static void AssertDuplicateKey(DbUpdateException exception, string index)
    {
        var sqlException = Assert.IsType<SqlException>(exception.InnerException);

        Assert.Equal(2601, sqlException.Number); // duplicate key in a unique index
        Assert.Contains(index, sqlException.Message);
    }
}
