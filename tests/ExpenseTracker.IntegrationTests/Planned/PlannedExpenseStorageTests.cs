using System.Net;
using System.Text.Json;

using Dapper;

using ExpenseTracker.Core.Accounts;
using ExpenseTracker.Core.Expenses;
using ExpenseTracker.Core.Planned;
using ExpenseTracker.Infrastructure.Accounts;
using ExpenseTracker.Infrastructure.Categories;
using ExpenseTracker.Infrastructure.Expenses;
using ExpenseTracker.Infrastructure.Persistence;
using ExpenseTracker.Infrastructure.Planned;

using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ExpenseTracker.IntegrationTests.Planned;

/// <summary>
/// What the database keeps and enforces for planned items, and what the plan stops from being deleted (US-PLN-01/AC9).
/// The items are written directly, past all checks in the code, because the API cannot add items yet, and in a past
/// month it never will.
/// </summary>
public sealed class PlannedExpenseStorageTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Password = "Lozinka123";

    // Copied from US-PLN-01/AC9, US-CAT-03/AC7, US-ACC-04/AC6 and US-ACC-03/AC13.
    private const string CategoryInPlan =
        "This category is used by planned expenses. Change them first, or archive it instead.";
    private const string AccountInPlan =
        "This account is used by planned expenses. Change them first, or archive it instead.";
    private const string CardInPlan =
        "This card is used by planned expenses. Change them first, or archive it instead.";

    private static readonly DateOnly Future = new(2090, 12, 1);
    private static readonly DateOnly Past = new(2025, 11, 1);

    // TC-PLN-001 (database part): every value is stored as entered; the enums are text.
    [Fact]
    public async Task All_fields_are_stored_exactly()
    {
        var setup = await SetupAsync();
        var item = setup.Item(Future);
        item.ExpectedDate = new DateOnly(2090, 12, 25);
        item.Amount = 122.54m;
        item.PaymentMethod = PaymentMethod.Card;
        item.AccountId = setup.AccountId;
        item.CardId = setup.CardId;
        item.Note = "Mobile banking";
        await SaveAsync(item);

        await using var db = await TestDatabase.OpenConnectionAsync();
        var row = await db.QuerySingleAsync<(string Month, string ExpectedDate, decimal Amount, string Currency,
            string PaymentMethod, string State, string Description, string Note)>(
            "SELECT CONVERT(varchar(10), Month, 23), CONVERT(varchar(10), ExpectedDate, 23), Amount, Currency, " +
            "PaymentMethod, State, Description, Note FROM PlannedExpenses WHERE UserId = @UserId",
            new { setup.UserId });
        Assert.Equal(
            ("2090-12-01", "2090-12-25", 122.54m, "BAM", "Card", "Planned", "Kasko insurance", "Mobile banking"), row);
    }

    // TC-PLN-016 and TC-PLN-020 (database part), decision table: an item has an expense exactly when it is paid.
    [Theory]
    [InlineData(PlannedState.Paid, false)]
    [InlineData(PlannedState.Planned, true)]
    [InlineData(PlannedState.Skipped, true)]
    public async Task Database_rejects_a_state_that_does_not_match_the_expense(PlannedState state, bool linked)
    {
        var setup = await SetupAsync();
        var item = setup.Item(Future);
        item.State = state;
        item.ExpenseId = linked ? await AddExpenseAsync(setup) : null;

        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => SaveAsync(item));

        var sql = Assert.IsType<SqlException>(exception.InnerException);
        Assert.Equal(547, sql.Number); // conflict with a constraint
        Assert.Contains("CK_PlannedExpenses_PaidHasExpense", sql.Message);
    }

    // TC-PLN-020 (database part): one expense pays one item. Many items have no expense.
    [Fact]
    public async Task One_expense_cannot_pay_two_items()
    {
        var setup = await SetupAsync();
        var expense = await AddExpenseAsync(setup);
        await SaveAsync(setup.Item(Future));
        await SaveAsync(setup.Item(Future));
        await SaveAsync(setup.PaidItem(Future, expense));

        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => SaveAsync(setup.PaidItem(Future, expense)));

        var sql = Assert.IsType<SqlException>(exception.InnerException);
        Assert.Equal(2601, sql.Number); // duplicate key in a unique index
        Assert.Contains("IX_PlannedExpenses_ExpenseId", sql.Message);
    }

    // TC-PLN-006 (database part): a card is never stored without an account.
    [Fact]
    public async Task Database_rejects_a_card_without_an_account()
    {
        var setup = await SetupAsync();
        var item = setup.Item(Future);
        item.PaymentMethod = PaymentMethod.Card;
        item.CardId = setup.CardId;

        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => SaveAsync(item));

        var sql = Assert.IsType<SqlException>(exception.InnerException);
        Assert.Equal(547, sql.Number); // conflict with a constraint
        Assert.Contains("CK_PlannedExpenses_CardHasAccount", sql.Message);
    }

    // TC-PLN-055 (database part): every save gives a new version.
    [Fact]
    public async Task Version_changes_with_every_save()
    {
        var setup = await SetupAsync();
        var item = setup.Item(Future);
        await SaveAsync(item);
        var first = item.Version;

        // Loaded and changed, as the API does it.
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var stored = await db.PlannedExpenses.SingleAsync(p => p.Id == item.Id, TestContext.Current.CancellationToken);
        stored.Amount = 130m;
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        Assert.NotEqual(first, stored.Version);
    }

    // The plan points to categories, accounts, cards and expenses without cascade; deleting the user still works.
    [Fact]
    public async Task Deleting_a_user_deletes_their_plan()
    {
        var setup = await SetupAsync();
        var other = await SetupAsync();
        var item = setup.PaidItem(Future, await AddExpenseAsync(setup));
        item.PaymentMethod = PaymentMethod.Card;
        item.AccountId = setup.AccountId;
        item.CardId = setup.CardId;
        await SaveAsync(item);
        await SaveAsync(other.Item(Future));

        await using var db = await TestDatabase.OpenConnectionAsync();
        await db.ExecuteAsync("DELETE FROM AspNetUsers WHERE Id = @UserId", new { setup.UserId });

        Assert.Equal(0, await CountItemsAsync(setup.UserId));
        Assert.Equal(1, await CountItemsAsync(other.UserId)); // control
    }

    // The database refuses too, so an item never points to nothing, even if the code forgets to check.
    [Theory]
    [InlineData("Categories", "FK_PlannedExpenses_Categories_CategoryId")]
    [InlineData("Accounts", "FK_PlannedExpenses_Accounts_AccountId")]
    [InlineData("Cards", "FK_PlannedExpenses_Cards_CardId")]
    [InlineData("Expenses", "FK_PlannedExpenses_Expenses_ExpenseId")]
    public async Task Database_refuses_to_delete_what_the_plan_uses(string table, string foreignKey)
    {
        var setup = await SetupAsync();
        // An expense in another category, without an account: only the item uses the record.
        var expense = await AddExpenseAsync(setup, setup.OtherCategoryId);
        var item = setup.PaidItem(Future, expense);
        item.PaymentMethod = PaymentMethod.Card;
        // Deleting an account deletes its cards too, so a card on the item would stop the delete first.
        // A card is always stored with its account.
        item.AccountId = table is "Accounts" or "Cards" ? setup.AccountId : null;
        item.CardId = table == "Cards" ? setup.CardId : null;
        await SaveAsync(item);
        var id = table switch
        {
            "Categories" => setup.CategoryId,
            "Accounts" => setup.AccountId,
            "Cards" => setup.CardId,
            _ => expense,
        };

        await using var db = await TestDatabase.OpenConnectionAsync();
        var exception = await Assert.ThrowsAsync<SqlException>(
            () => db.ExecuteAsync($"DELETE FROM {table} WHERE Id = @id", new { id }));

        Assert.Equal(547, exception.Number);
        Assert.Contains(foreignKey, exception.Message);
    }

    // TC-PLN-011, state transition and decision table: the plan stops the delete in every state and month.
    [Theory]
    [InlineData("categories", PlannedState.Planned, false)]
    [InlineData("categories", PlannedState.Skipped, false)]
    [InlineData("categories", PlannedState.Planned, true)]
    [InlineData("categories", PlannedState.Paid, false)]
    [InlineData("accounts", PlannedState.Planned, false)]
    [InlineData("accounts", PlannedState.Skipped, false)]
    [InlineData("accounts", PlannedState.Planned, true)]
    [InlineData("accounts", PlannedState.Paid, false)]
    [InlineData("cards", PlannedState.Planned, false)]
    [InlineData("cards", PlannedState.Skipped, false)]
    [InlineData("cards", PlannedState.Planned, true)]
    [InlineData("cards", PlannedState.Paid, false)]
    public async Task What_only_the_plan_uses_cannot_be_deleted(string kind, PlannedState state, bool past)
    {
        var setup = await SetupAsync();
        var item = setup.Item(past ? Past : Future);
        item.PaymentMethod = PaymentMethod.Card;
        item.AccountId = setup.AccountId;
        item.CardId = setup.CardId;
        item.State = state;
        // A paid item whose expense uses another category and no account or card.
        item.ExpenseId = state == PlannedState.Paid ? await AddExpenseAsync(setup, setup.OtherCategoryId) : null;
        await SaveAsync(item);

        var (status, detail) = await DeleteAsync(setup, kind);

        Assert.Equal(HttpStatusCode.Conflict, status);
        Assert.Equal(
            kind switch { "categories" => CategoryInPlan, "accounts" => AccountInPlan, _ => CardInPlan }, detail);
        Assert.Equal(1, await CountItemsAsync(setup.UserId));
    }

    // US-PLN-01/AC9 notes: with an expense too, the message about expenses is shown.
    [Theory]
    [InlineData("categories", "This category has expenses. Archive it instead.")]
    [InlineData("accounts", "This account has expenses. Archive it instead.")]
    [InlineData("cards", "This card has expenses. Archive it instead.")]
    public async Task The_message_about_expenses_comes_first(string kind, string message)
    {
        var setup = await SetupAsync();
        var item = setup.Item(Future);
        item.PaymentMethod = PaymentMethod.Card;
        item.AccountId = setup.AccountId;
        item.CardId = setup.CardId;
        await SaveAsync(item);
        await AddExpenseAsync(setup, setup.CategoryId, withCard: true);

        var (status, detail) = await DeleteAsync(setup, kind);

        Assert.Equal(HttpStatusCode.Conflict, status);
        Assert.Equal(message, detail);
    }

    // TC-PLN-011, the positive counterpart, and US-PLN-01/AC10: after the item is changed, the delete works.
    [Theory]
    [InlineData("categories")]
    [InlineData("accounts")]
    [InlineData("cards")]
    public async Task What_the_plan_no_longer_uses_can_be_deleted(string kind)
    {
        var setup = await SetupAsync();
        var item = setup.Item(Future);
        item.PaymentMethod = PaymentMethod.Card;
        item.AccountId = setup.AccountId;
        item.CardId = setup.CardId;
        await SaveAsync(item);

        await using (var db = await TestDatabase.OpenConnectionAsync())
        {
            await db.ExecuteAsync(
                "UPDATE PlannedExpenses SET CategoryId = @OtherCategoryId, AccountId = NULL, CardId = NULL " +
                "WHERE Id = @Id",
                new { setup.OtherCategoryId, item.Id });
        }

        var (status, _) = await DeleteAsync(setup, kind);

        Assert.Equal(HttpStatusCode.NoContent, status);
    }

    private async Task<(HttpStatusCode Status, string? Detail)> DeleteAsync(Setup setup, string kind)
    {
        var id = kind switch
        {
            "categories" => setup.CategoryId,
            "accounts" => setup.AccountId,
            _ => setup.CardId,
        };
        using var client = factory.CreateClient();
        using var signIn = await ApiFactory.SignInAsync(client, setup.Email, Password);
        Assert.Equal(HttpStatusCode.OK, signIn.StatusCode);

        using var response = await client.DeleteAsync($"/api/{kind}/{id}", TestContext.Current.CancellationToken);
        if (response.StatusCode != HttpStatusCode.Conflict)
        {
            return (response.StatusCode, null);
        }

        using var json = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

        return (response.StatusCode, json.RootElement.GetProperty("detail").GetString());
    }

    /// <summary>A user with two categories, an account and a card of their own.</summary>
    private sealed record Setup(
        string UserId, string Email, Guid CategoryId, Guid OtherCategoryId, Guid AccountId, Guid CardId)
    {
        public PlannedExpense Item(DateOnly month) => new()
        {
            UserId = UserId,
            Month = month,
            Amount = 10m,
            Currency = "BAM",
            CategoryId = CategoryId,
            Description = "Kasko insurance",
        };

        public PlannedExpense PaidItem(DateOnly month, Guid expenseId)
        {
            var item = Item(month);
            item.State = PlannedState.Paid;
            item.ExpenseId = expenseId;

            return item;
        }
    }

    private async Task<Setup> SetupAsync()
    {
        var user = await factory.CreateUserAsync(Password);
        var category = new Category { UserId = user.Id, Name = "Hobby", NormalizedName = "hobby", Color = "#2E7D32" };
        // A second active category, so the first one is never the last active one.
        var other = new Category { UserId = user.Id, Name = "Food", NormalizedName = "food", Color = "#2E7D32" };
        var account = new Account
        {
            UserId = user.Id,
            Type = AccountType.Bank,
            Name = "UC",
            NormalizedName = "uc",
            Currency = "BAM",
        };
        var card = new Card { AccountId = account.Id, Name = "Visa", Last4 = "4821", Type = CardType.Debit };

        await SaveAsync(category, other, account, card);

        return new Setup(user.Id, user.Email!, category.Id, other.Id, account.Id, card.Id);
    }

    /// <summary>A cash expense without an account, or with <paramref name="withCard"/> paid by the card.</summary>
    private async Task<Guid> AddExpenseAsync(Setup setup, Guid? categoryId = null, bool withCard = false)
    {
        var expense = new Expense
        {
            UserId = setup.UserId,
            Amount = 10m,
            Currency = "BAM",
            Date = new DateTimeOffset(2026, 11, 30, 12, 0, 0, TimeSpan.FromHours(1)),
            CategoryId = categoryId ?? setup.CategoryId,
            AccountId = withCard ? setup.AccountId : null,
            CardId = withCard ? setup.CardId : null,
            PaymentMethod = withCard ? PaymentMethod.Card : PaymentMethod.Cash,
            SearchText = string.Empty,
            CreatedAt = factory.Clock.GetUtcNow(),
        };
        await SaveAsync(expense);

        return expense.Id;
    }

    // A new context for every save, as every request has its own.
    private async Task SaveAsync(params object[] entities)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.AddRange(entities);
        await db.SaveChangesAsync();
    }

    private static async Task<int> CountItemsAsync(string userId)
    {
        await using var db = await TestDatabase.OpenConnectionAsync();

        return await db.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM PlannedExpenses WHERE UserId = @userId", new { userId });
    }
}
