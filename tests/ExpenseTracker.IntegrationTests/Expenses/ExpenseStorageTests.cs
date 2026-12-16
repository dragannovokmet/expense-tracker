using Dapper;

using ExpenseTracker.Core.Accounts;
using ExpenseTracker.Core.Expenses;
using ExpenseTracker.Infrastructure.Accounts;
using ExpenseTracker.Infrastructure.Categories;
using ExpenseTracker.Infrastructure.Expenses;
using ExpenseTracker.Infrastructure.Persistence;

using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ExpenseTracker.IntegrationTests.Expenses;

/// <summary>
/// What the database itself keeps and enforces for expenses. The rows are written directly, past all
/// checks in the code, and read back with SQL, so the stored values are what is checked.
/// </summary>
public sealed class ExpenseStorageTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    // TC-EXP-001, TC-EXP-005 (database part): the amount is stored exactly.
    [Fact]
    public async Task Amount_is_stored_with_exactly_two_decimals()
    {
        var setup = await SetupAsync();
        await SaveAsync(setup.Expense(amount: 35.58m));

        await using var db = await TestDatabase.OpenConnectionAsync();
        var stored = await db.QuerySingleAsync<decimal>(
            "SELECT Amount FROM Expenses WHERE UserId = @UserId", new { setup.UserId });
        Assert.Equal(35.58m, stored);
    }

    // TC-EXP-009 (database part): the date keeps its offset, so 02:30 stays 02:30 with +02:00.
    [Theory]
    [InlineData("2026-10-25 02:30:00 +02:00", "2026-10-25T02:30:00", 120)]
    [InlineData("2026-11-30 23:59:00 +01:00", "2026-11-30T23:59:00", 60)]
    public async Task Date_is_stored_with_its_local_time_and_offset(string date, string localTime, int offsetMinutes)
    {
        var setup = await SetupAsync();
        await SaveAsync(setup.Expense(date: DateTimeOffset.Parse(date, System.Globalization.CultureInfo.InvariantCulture)));

        await using var db = await TestDatabase.OpenConnectionAsync();
        var row = await db.QuerySingleAsync<(string Local, int OffsetMinutes)>(
            "SELECT CONVERT(varchar(19), CAST(Date AS datetime2), 126), DATEPART(TZoffset, Date) " +
            "FROM Expenses WHERE UserId = @UserId",
            new { setup.UserId });
        Assert.Equal(localTime, row.Local);
        Assert.Equal(offsetMinutes, row.OffsetMinutes);
    }

    // TC-EXP-001 and TC-EXP-003 (database part): text fields and the enums as text.
    [Fact]
    public async Task All_fields_are_stored_and_enums_are_text()
    {
        var setup = await SetupAsync();
        var note = "Line 1\nLine 2 čšž" + new string('n', 983); // 1000 characters
        await SaveAsync(setup.Expense(merchant: "Bingo", description: "Kasko osiguranje – Golf", note: note));

        await using var db = await TestDatabase.OpenConnectionAsync();
        var row = await db.QuerySingleAsync<StoredExpense>(
            "SELECT Currency, PaymentMethod, Source, Status, Merchant, Description, Note FROM Expenses WHERE UserId = @UserId",
            new { setup.UserId });
        Assert.Equal("BAM", row.Currency);
        Assert.Equal("Card", row.PaymentMethod);
        Assert.Equal("Manual", row.Source);
        Assert.Equal("Confirmed", row.Status);
        Assert.Equal("Bingo", row.Merchant);
        Assert.Equal("Kasko osiguranje – Golf", row.Description);
        Assert.Equal(note, row.Note);
    }

    // TC-EXP-036 (database part): every save gives a new version.
    [Fact]
    public async Task Version_changes_with_every_save()
    {
        var setup = await SetupAsync();
        var expense = setup.Expense();
        await SaveAsync(expense);
        var first = await VersionAsync(expense.Id);

        await UpdateAsync(expense.Id, e => e.Amount = 36.58m);
        var second = await VersionAsync(expense.Id);

        Assert.NotEqual(first, second);
    }

    // TC-EXP-036 (database part): a save made with an old version is refused and changes nothing.
    [Fact]
    public async Task Save_with_an_old_version_is_refused_and_the_first_change_is_kept()
    {
        var setup = await SetupAsync();
        var expense = setup.Expense();
        await SaveAsync(expense);
        var oldVersion = await VersionAsync(expense.Id);
        await UpdateAsync(expense.Id, e => e.Amount = 36.58m);

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(
            () => UpdateAsync(expense.Id, e => e.Description = "Kasa", oldVersion));

        await using var db = await TestDatabase.OpenConnectionAsync();
        var row = await db.QuerySingleAsync<(decimal Amount, string Description)>(
            "SELECT Amount, Description FROM Expenses WHERE Id = @Id", new { expense.Id });
        Assert.Equal(36.58m, row.Amount);
        Assert.Equal(string.Empty, row.Description);
    }

    // TC-EXP-036 control: the save with the current version works.
    [Fact]
    public async Task Save_with_the_current_version_works()
    {
        var setup = await SetupAsync();
        var expense = setup.Expense();
        await SaveAsync(expense);
        var current = await VersionAsync(expense.Id);

        await UpdateAsync(expense.Id, e => e.Description = "Kasa", current);

        await using var db = await TestDatabase.OpenConnectionAsync();
        Assert.Equal("Kasa", await db.QuerySingleAsync<string>(
            "SELECT Description FROM Expenses WHERE Id = @Id", new { expense.Id }));
    }

    // TC-EXP-050 (database part): the second sort key follows the creation order, also for the same date and amount.
    [Fact]
    public async Task Sequence_follows_the_creation_order()
    {
        var setup = await SetupAsync();
        var date = DateTimeOffset.Parse("2026-11-30 12:00 +01:00", System.Globalization.CultureInfo.InvariantCulture);
        var ids = new List<Guid>();
        for (var i = 0; i < 5; i++)
        {
            var expense = setup.Expense(date: date);
            ids.Add(expense.Id);
            await SaveAsync(expense);
        }

        await using var db = await TestDatabase.OpenConnectionAsync();
        var bySequence = (await db.QueryAsync<Guid>(
            "SELECT Id FROM Expenses WHERE UserId = @UserId ORDER BY Date, Sequence", new { setup.UserId })).ToList();
        Assert.Equal(ids, bySequence);
    }

    // TC-EXP-043 (database part): the period filter works on the local date, which the database decides with
    // CAST(Date AS date). 1 Dec 00:30 +01:00 is still 30 Nov in UTC; a UTC date would put it in November.
    [Theory]
    [InlineData("2026-11-30 23:59 +01:00", "2026-11-30")]
    [InlineData("2026-12-01 00:30 +01:00", "2026-12-01")]
    [InlineData("2026-11-01 00:30 +01:00", "2026-11-01")] // 31 Oct in UTC
    [InlineData("2026-03-29 03:00 +02:00", "2026-03-29")]
    public async Task Cast_to_date_gives_the_local_date_not_the_utc_date(string date, string localDate)
    {
        var setup = await SetupAsync();
        await SaveAsync(setup.Expense(date: DateTimeOffset.Parse(date, System.Globalization.CultureInfo.InvariantCulture)));

        await using var db = await TestDatabase.OpenConnectionAsync();
        var stored = await db.QuerySingleAsync<string>(
            "SELECT CONVERT(varchar(10), CAST(Date AS date), 23) FROM Expenses WHERE UserId = @UserId",
            new { setup.UserId });
        Assert.Equal(localDate, stored);
    }

    // TC-EXP-050 (database part), TC-EXP-040: sorting by date compares moments, not local clock hours. On 25 Oct
    // 2026 the clocks go back: 02:30 +02:00 (00:30 UTC) comes before 02:30 +01:00 (01:30 UTC), and 02:10 +01:00
    // (01:10 UTC) comes between them although its local hour is smaller than 02:30.
    [Fact]
    public async Task Sorting_by_date_orders_moments_around_the_clock_change()
    {
        var setup = await SetupAsync();
        var first = setup.Expense(date: DateTimeOffset.Parse("2026-10-25 02:30 +02:00", System.Globalization.CultureInfo.InvariantCulture));
        var second = setup.Expense(date: DateTimeOffset.Parse("2026-10-25 02:10 +01:00", System.Globalization.CultureInfo.InvariantCulture));
        var third = setup.Expense(date: DateTimeOffset.Parse("2026-10-25 02:30 +01:00", System.Globalization.CultureInfo.InvariantCulture));
        // Saved in a different order, so the result cannot come from the creation order.
        await SaveAsync(third);
        await SaveAsync(first);
        await SaveAsync(second);

        await using var db = await TestDatabase.OpenConnectionAsync();
        var ordered = (await db.QueryAsync<Guid>(
            "SELECT Id FROM Expenses WHERE UserId = @UserId ORDER BY Date, Sequence", new { setup.UserId })).ToList();
        Assert.Equal([first.Id, second.Id, third.Id], ordered);
    }

    // Deleting a user deletes everything of theirs in one statement, although categories, accounts and cards
    // are also deleted by it and the expenses point to all of them without cascade.
    [Fact]
    public async Task Deleting_a_user_deletes_their_expenses_categories_accounts_and_cards()
    {
        var setup = await SetupAsync();
        var other = await SetupAsync();
        await SaveAsync(setup.Expense(withCard: true));
        await SaveAsync(other.Expense(withCard: true));

        await using var db = await TestDatabase.OpenConnectionAsync();
        await db.ExecuteAsync("DELETE FROM AspNetUsers WHERE Id = @UserId", new { setup.UserId });

        Assert.Equal(0, await db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Expenses WHERE UserId = @UserId", new { setup.UserId }));
        Assert.Equal(0, await db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Categories WHERE Id = @Id", new { Id = setup.CategoryId }));
        Assert.Equal(0, await db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Accounts WHERE Id = @Id", new { Id = setup.AccountId }));
        Assert.Equal(0, await db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Cards WHERE Id = @Id", new { Id = setup.CardId }));
        // Control: the other user keeps theirs.
        Assert.Equal(1, await db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Expenses WHERE UserId = @UserId", new { other.UserId }));
    }

    // TC-CAT-014, TC-ACC-046 (database part): a category, an account or a card with an expense cannot be deleted,
    // even if the code forgets to check. The expense never points to nothing.
    [Theory]
    [InlineData("Categories", "FK_Expenses_Categories_CategoryId")]
    [InlineData("Accounts", "FK_Expenses_Accounts_AccountId")]
    [InlineData("Cards", "FK_Expenses_Cards_CardId")]
    public async Task Database_refuses_to_delete_what_an_expense_uses(string table, string foreignKey)
    {
        var setup = await SetupAsync();
        var id = table switch
        {
            "Categories" => setup.CategoryId,
            "Accounts" => setup.AccountId,
            _ => setup.CardId,
        };
        // Deleting an account deletes its cards too, so an expense with a card would stop on the card first.
        await SaveAsync(setup.Expense(withCard: table == "Cards"));

        await using var db = await TestDatabase.OpenConnectionAsync();
        var exception = await Assert.ThrowsAsync<SqlException>(
            () => db.ExecuteAsync($"DELETE FROM {table} WHERE Id = @id", new { id }));

        Assert.Equal(547, exception.Number); // conflict with a foreign key
        Assert.Contains(foreignKey, exception.Message);
    }

    // The positive counterpart: without an expense, the same delete works.
    [Fact]
    public async Task Database_deletes_a_category_without_expenses()
    {
        var setup = await SetupAsync();

        await using var db = await TestDatabase.OpenConnectionAsync();
        var deleted = await db.ExecuteAsync("DELETE FROM Categories WHERE Id = @Id", new { Id = setup.CategoryId });

        Assert.Equal(1, deleted);
    }

    // TC-CAT-014, TC-ACC-046, TC-ACC-051: the usage queries.
    [Fact]
    public async Task Usage_says_whether_a_category_account_or_card_has_expenses()
    {
        var used = await SetupAsync();
        var unused = await SetupAsync();
        await SaveAsync(used.Expense(withCard: true));

        await using var scope = factory.Services.CreateAsyncScope();
        var accounts = scope.ServiceProvider.GetRequiredService<AccountUsage>();
        var categories = scope.ServiceProvider.GetRequiredService<CategoryUsage>();
        var token = TestContext.Current.CancellationToken;

        Assert.True(await categories.HasExpensesAsync(used.CategoryId, token));
        Assert.True(await accounts.HasExpensesAsync(used.AccountId, token));
        Assert.True(await accounts.CardHasExpensesAsync(used.CardId, token));
        Assert.False(await categories.HasExpensesAsync(unused.CategoryId, token));
        Assert.False(await accounts.HasExpensesAsync(unused.AccountId, token));
        Assert.False(await accounts.CardHasExpensesAsync(unused.CardId, token));
    }

    // An expense without a card uses the account but not the card.
    [Fact]
    public async Task An_expense_without_a_card_does_not_use_the_card()
    {
        var setup = await SetupAsync();
        await SaveAsync(setup.Expense(withCard: false));

        await using var scope = factory.Services.CreateAsyncScope();
        var accounts = scope.ServiceProvider.GetRequiredService<AccountUsage>();
        var token = TestContext.Current.CancellationToken;

        Assert.True(await accounts.HasExpensesAsync(setup.AccountId, token));
        Assert.False(await accounts.CardHasExpensesAsync(setup.CardId, token));
    }

    private sealed record StoredExpense(
        string Currency,
        string PaymentMethod,
        string Source,
        string Status,
        string Merchant,
        string Description,
        string Note);

    /// <summary>A user with a category, an account and a card of their own.</summary>
    private sealed record Setup(string UserId, Guid CategoryId, Guid AccountId, Guid CardId)
    {
        public Expense Expense(
            decimal amount = 10m,
            DateTimeOffset? date = null,
            string merchant = "",
            string description = "",
            string note = "",
            bool withCard = false) => new()
        {
            UserId = UserId,
            Amount = amount,
            Currency = "BAM",
            Date = date ?? DateTimeOffset.Parse("2026-11-30 12:00 +01:00", System.Globalization.CultureInfo.InvariantCulture),
            CategoryId = CategoryId,
            AccountId = AccountId,
            CardId = withCard ? CardId : null,
            PaymentMethod = PaymentMethod.Card,
            Merchant = merchant,
            Description = description,
            Note = note,
            SearchText = SearchPattern.BuildSearchText(merchant, description, note),
            CreatedAt = DateTimeOffset.UtcNow,
        };
    }

    private async Task<Setup> SetupAsync()
    {
        var userId = (await factory.CreateUserAsync()).Id;
        var category = new Category { UserId = userId, Name = "Food", NormalizedName = "food", Color = "#2E7D32" };
        var account = new Account
        {
            UserId = userId,
            Type = AccountType.Bank,
            Name = "UC",
            NormalizedName = "uc",
            Currency = "BAM",
        };
        var card = new Card { AccountId = account.Id, Name = "Visa", Last4 = "4821", Type = CardType.Debit };

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Categories.Add(category);
        db.Accounts.Add(account);
        db.Cards.Add(card);
        await db.SaveChangesAsync();

        return new Setup(userId, category.Id, account.Id, card.Id);
    }

    // A new context for every save, as every request has its own.
    private async Task SaveAsync(Expense expense)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Expenses.Add(expense);
        await db.SaveChangesAsync();
    }

    /// <summary>Loads the expense, changes it and saves. With a version, as the API does with the one in the request.</summary>
    private async Task UpdateAsync(Guid id, Action<Expense> change, byte[]? version = null)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var expense = await db.Expenses.SingleAsync(e => e.Id == id);
        change(expense);
        if (version is not null)
        {
            db.Entry(expense).Property(e => e.Version).OriginalValue = version;
        }

        await db.SaveChangesAsync();
    }

    private static async Task<byte[]> VersionAsync(Guid id)
    {
        await using var db = await TestDatabase.OpenConnectionAsync();
        return await db.QuerySingleAsync<byte[]>("SELECT Version FROM Expenses WHERE Id = @id", new { id });
    }
}
