using System.Data.Common;
using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using Dapper;

using ExpenseTracker.Infrastructure.Persistence;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace ExpenseTracker.IntegrationTests.Planned;

/// <summary>
/// The month rules of the plan through the whole API, with a clock the test sets (TC-PLN-017, 044, 049, 052), and
/// requests at the same moment (TC-PLN-012, 020, 045).
/// </summary>
public sealed class PlannedExpenseRuleTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Password = "Lozinka123";
    private const int Attempts = 15;
    private const int ReadAttempts = 30;

    // Copied from US-PLN-01 to US-PLN-05.
    private const string Closed = "This month is closed.";
    private const string PaidCurrent = "A paid item of the current month cannot be deleted.";
    private const string FutureOnly = "All items can be deleted only in a future month.";
    private const string CategoryInPlan =
        "This category is used by planned expenses. Change them first, or archive it instead.";
    private const string AccountInPlan =
        "This account is used by planned expenses. Change them first, or archive it instead.";

    // The clock of the operation table: 15 December 2026. Past is November, current December, future January.
    private static readonly DateTimeOffset MidDecember = new(2026, 12, 15, 12, 0, 0, TimeSpan.Zero);
    private const string Past = "2026-11";
    private const string Current = "2026-12";
    private const string Future = "2027-01";

    // TC-PLN-049, decision table: month × operation × state.
    [Theory]
    [InlineData(Future, false, 201, 200, 200, 204, 204)]
    [InlineData(Future, true, 201, 200, 200, 204, 204)]
    [InlineData(Current, false, 201, 200, 200, 204, 409)]
    [InlineData(Current, true, 201, 200, 200, 409, 409)]
    [InlineData(Past, false, 409, 409, 200, 409, 409)]
    [InlineData(Past, true, 409, 409, 200, 409, 409)]
    public async Task The_operation_table(
        string month, bool paid, int add, int amount, int note, int deleteOne, int deleteAll)
    {
        using var session = await StartAsync(MidDecember);
        var item = await session.SeedAsync(month);
        if (paid)
        {
            await session.PayAsync(item.Id, "2026-12-15T10:00");
        }

        item = await session.ItemAsync(month, item.Id);

        var added = await session.SendAsync(HttpMethod.Post, "/api/planned-expenses", session.Body(month));
        var changedAmount = await session.ChangeAsync(item, amount: 55m);
        var changedNote = await session.ChangeAsync(await session.ItemAsync(month, item.Id), note: "new note");

        Assert.Equal((add, amount, note), (added.Status, changedAmount.Status, changedNote.Status));
        if (month == Past)
        {
            Assert.Equal(Closed, changedAmount.Detail);
        }

        // Delete all first on its own item set, so deleting one does not change what it sees.
        using var second = await StartAsync(MidDecember);
        var other = await second.SeedAsync(month);
        if (paid)
        {
            await second.PayAsync(other.Id, "2026-12-15T10:00");
        }

        var one = await session.SendAsync(HttpMethod.Delete, $"/api/planned-expenses/{item.Id}");
        var all = await second.SendAsync(HttpMethod.Delete, $"/api/planned-expenses?month={month}");

        Assert.Equal((deleteOne, deleteAll), (one.Status, all.Status));
        if (one.Status == 409)
        {
            Assert.Equal(month == Past ? Closed : PaidCurrent, one.Detail);
        }

        if (all.Status == 409)
        {
            Assert.Equal(FutureOnly, all.Detail);
        }

        // The expense of a deleted paid item stays.
        Assert.Equal(paid ? 1 : 0, await session.CountExpensesAsync());
    }

    // TC-PLN-044, decision table: the target table of the test cases.
    [Theory]
    [InlineData("2026-12", false, false, 201, null)]
    [InlineData("2026-12", false, true, 201, null)]
    [InlineData("2026-12", true, false, 409, "January 2027 already has a plan.")]
    [InlineData("2026-12", true, true, 201, null)]
    [InlineData("2026-11", false, false, 201, null)]
    [InlineData("2026-11", false, true, 409, FutureOnly)]
    [InlineData("2026-11", true, false, 409, "December 2026 already has a plan.")]
    [InlineData("2026-11", true, true, 409, FutureOnly)]
    [InlineData("2026-10", false, false, 409, Closed)]
    [InlineData("2026-10", true, true, 409, Closed)]
    public async Task Which_month_can_be_copied_into(
        string source, bool targetHasItems, bool replace, int status, string? detail)
    {
        using var session = await StartAsync(MidDecember);
        var item = await session.SeedAsync(source);
        var target = DateOnly.ParseExact(source, "yyyy-MM", CultureInfo.InvariantCulture)
            .AddMonths(1).ToString("yyyy-MM", CultureInfo.InvariantCulture);
        if (targetHasItems)
        {
            await session.SeedAsync(target);
        }

        var result = await session.CopyAsync(source, replace, item.Id);

        Assert.Equal((status, detail), (result.Status, result.Detail));
        Assert.Equal(status == 201 || targetHasItems ? 1 : 0, (await session.ItemsAsync(target)).Count);
    }

    // TC-PLN-044, boundary values: the answer of a month says what the month after it is, where a copy would go.
    [Theory]
    [InlineData("2026-10", "past")]
    [InlineData("2026-11", "current")]
    [InlineData("2026-12", "future")]
    [InlineData("2100-12", null)]
    public async Task The_plan_says_what_the_next_month_is(string month, string? nextMonthKind)
    {
        using var session = await StartAsync(MidDecember);

        var result = await session.SendAsync(HttpMethod.Get, $"/api/planned-expenses?month={month}");

        Assert.True(result.Status == 200, result.Body);
        using var json = JsonDocument.Parse(result.Body);
        Assert.Equal(nextMonthKind, json.RootElement.GetProperty("nextMonthKind").GetString());
    }

    [Theory]
    [InlineData(Past, "past")]
    [InlineData(Current, "current")]
    [InlineData(Future, "future")]
    public async Task One_item_is_read_with_the_kind_of_its_month(string month, string kind)
    {
        using var session = await StartAsync(MidDecember);
        var item = await session.SeedAsync(month);

        var result = await session.SendAsync(HttpMethod.Get, $"/api/planned-expenses/{item.Id}");

        Assert.True(result.Status == 200, result.Body);
        using var json = JsonDocument.Parse(result.Body);
        Assert.Equal(kind, json.RootElement.GetProperty("kind").GetString());
        Assert.Equal(item.Id, json.RootElement.GetProperty("item").GetProperty("id").GetGuid());
    }

    // TC-PLN-052, boundary values: the month changes at local midnight (22:59 and 23:00 UTC on 30 November).
    [Theory]
    [InlineData(22, 59, 200, 204, null, null)]
    [InlineData(23, 0, 409, 409, Closed, FutureOnly)]
    public async Task The_month_closes_at_local_midnight(
        int hour, int minute, int change, int deleteAll, string? changeDetail, string? deleteDetail)
    {
        using var session = await StartAsync(new(2026, 11, 30, hour, minute, 0, TimeSpan.Zero));
        var november = await session.SeedAsync("2026-11");
        await session.SeedAsync("2026-12");

        var changed = await session.ChangeAsync(november, amount: 55m);
        var deleted = await session.SendAsync(HttpMethod.Delete, "/api/planned-expenses?month=2026-12");

        Assert.Equal((change, changeDetail), (changed.Status, changed.Detail));
        Assert.Equal((deleteAll, deleteDetail), (deleted.Status, deleted.Detail));
    }

    // TC-PLN-017: paying an item of another month makes a December expense; the items stay in their months.
    [Fact]
    public async Task Paying_an_item_of_another_month()
    {
        using var session = await StartAsync(new(2026, 12, 2, 12, 0, 0, TimeSpan.Zero));
        var past = await session.SeedAsync("2026-11");
        var skipped = await session.SeedAsync("2026-11");
        var future = await session.SeedAsync("2027-01");

        Assert.Equal(201, (await session.PayAsync(past.Id, "2026-12-02T10:00")).Status);
        Assert.Equal(201, (await session.PayAsync(future.Id, "2026-12-02T10:00")).Status);
        Assert.Equal(204, (await session.SendAsync(HttpMethod.Post, $"/api/planned-expenses/{skipped.Id}/skip")).Status);

        Assert.Equal("Paid", (await session.ItemAsync("2026-11", past.Id)).State);
        Assert.Equal("Skipped", (await session.ItemAsync("2026-11", skipped.Id)).State);
        Assert.Equal("Paid", (await session.ItemAsync("2027-01", future.Id)).State);
        Assert.Empty(await session.ItemsAsync("2026-12"));
        Assert.Equal(20m, await session.ReportTotalAsync("2026-12-01"));
        Assert.Equal(0m, await session.ReportTotalAsync("2026-11-01"));
    }

    // TC-PLN-012: the delete and the new item at the same moment. Either the item exists and the delete is refused,
    // or the record is gone and the item is not valid. Never a server error, never an item without its record.
    [Theory]
    [InlineData("categories", CategoryInPlan)]
    [InlineData("accounts", AccountInPlan)]
    public async Task Deleting_what_an_item_starts_to_use(string kind, string refusal)
    {
        using var session = await StartAsync(DateTimeOffset.UtcNow);
        var month = "2090-12";
        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            var id = kind == "categories"
                ? await session.NewCategoryAsync($"Hobby {attempt}")
                : await session.NewAccountAsync($"UC {attempt}");
            var body = kind == "categories"
                ? session.Body(month, categoryId: id)
                : session.Body(month, accountId: id, paymentMethod: "Card");

            var add = session.SendAsync(HttpMethod.Post, "/api/planned-expenses", body);
            var delete = session.SendAsync(HttpMethod.Delete, $"/api/{kind}/{id}");
            await Task.WhenAll(add, delete);

            var (added, deleted) = (await add, await delete);
            if (added.Status == 201)
            {
                Assert.Equal((409, refusal), (deleted.Status, deleted.Detail));
            }
            else
            {
                Assert.Equal((400, 204), (added.Status, deleted.Status));
            }
        }
    }

    // TC-PLN-020: two payments, then a payment and a skip, at the same moment.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task An_item_is_paid_once_and_never_skipped_with_an_expense(bool twoPayments)
    {
        using var session = await StartAsync(DateTimeOffset.UtcNow);
        var date = DateTime.UtcNow.AddDays(-2).ToString("yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture);
        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            var item = await session.SeedAsync("2090-12");

            var first = session.PayAsync(item.Id, date);
            var second = twoPayments
                ? session.PayAsync(item.Id, date)
                : session.SendAsync(HttpMethod.Post, $"/api/planned-expenses/{item.Id}/skip");
            await Task.WhenAll(first, second);

            var results = new[] { await first, await second };
            var refused = results.Single(r => r.Status == 409);
            Assert.Contains(refused.Detail, new[] { "This item is already paid.", "This item is skipped." });
            var state = (await session.ItemAsync("2090-12", item.Id)).State;
            Assert.Equal(twoPayments || results[0].Status == 201 ? "Paid" : "Skipped", state);
        }

        var items = await session.ItemsAsync("2090-12");
        Assert.Equal(items.Count(i => i.State == "Paid"), await session.CountExpensesAsync());
    }

    // TC-PLN-045: the same copy twice, and a copy with a new item for the target month.
    [Fact]
    public async Task Two_copies_at_the_same_moment_copy_once()
    {
        using var session = await StartAsync(DateTimeOffset.UtcNow);
        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            var source = $"20{50 + attempt:00}-01";
            var target = $"20{50 + attempt:00}-02";
            var item = await session.SeedAsync(source);

            var first = session.CopyAsync(source, false, item.Id);
            var second = session.CopyAsync(source, false, item.Id);
            await Task.WhenAll(first, second);

            Assert.Equal([201, 409], new[] { (await first).Status, (await second).Status }.Order());
            Assert.Single(await session.ItemsAsync(target));
        }
    }

    [Fact]
    public async Task A_copy_and_a_new_item_at_the_same_moment()
    {
        using var session = await StartAsync(DateTimeOffset.UtcNow);
        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            var source = $"20{50 + attempt:00}-03";
            var target = $"20{50 + attempt:00}-04";
            var item = await session.SeedAsync(source);

            var copy = session.CopyAsync(source, false, item.Id);
            var add = session.SendAsync(HttpMethod.Post, "/api/planned-expenses", session.Body(target));
            await Task.WhenAll(copy, add);

            Assert.Equal(201, (await add).Status);
            var copied = (await copy).Status;
            Assert.Contains(copied, new[] { 201, 409 });
            Assert.Equal(copied == 201 ? 2 : 1, (await session.ItemsAsync(target)).Count);
        }
    }

    // The plan and one item are read while the expense of a paid item is deleted. A read sees the state
    // before the delete or after it, never an item whose expense is gone.
    [Fact]
    public async Task Reading_the_plan_while_an_expense_of_it_is_deleted()
    {
        using var session = await StartAsync(DateTimeOffset.UtcNow);
        var date = DateTime.UtcNow.AddDays(-2).ToString("yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture);
        for (var attempt = 0; attempt < ReadAttempts; attempt++)
        {
            var item = await session.SeedAsync("2090-12");
            var expenseId = await session.PaidExpenseIdAsync(item.Id, date);

            var reads = session.ReadMany("2090-12", item.Id);
            var delete = session.SendAsync(HttpMethod.Delete, $"/api/expenses/{expenseId}");
            var results = await Task.WhenAll(reads);

            Assert.Equal(204, (await delete).Status);
            Assert.All(results, r => Assert.True(r.Status == 200, r.Body));
        }
    }

    // The expense is deleted just before it is read. Repetition alone misses that moment in some runs.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task An_expense_cannot_be_deleted_in_the_middle_of_a_read(bool oneItem)
    {
        var gate = new BeforeReadOf("Expenses");
        using var session = await StartAsync(DateTimeOffset.UtcNow, gate);
        var date = DateTime.UtcNow.AddDays(-2).ToString("yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture);
        var item = await session.SeedAsync("2090-12");
        var expenseId = await session.PaidExpenseIdAsync(item.Id, date);
        Task<Result>? delete = null;
        gate.Action = async readerSession =>
        {
            delete = session.SendAsync(HttpMethod.Delete, $"/api/expenses/{expenseId}");
            await DoneOrBlockedByAsync(delete, readerSession);
        };

        var read = await session.SendAsync(
            HttpMethod.Get,
            oneItem ? $"/api/planned-expenses/{item.Id}" : "/api/planned-expenses?month=2090-12");

        Assert.True(read.Status == 200, read.Body);
        Assert.Contains("\"Paid\"", read.Body);
        Assert.NotNull(delete);
        Assert.Equal(204, (await delete).Status);
    }

    // The item with a card and then its account are deleted in the middle of a read, just before the
    // cards are read. Repeating the requests does not hit that moment, so the order is forced here.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_card_cannot_be_deleted_in_the_middle_of_a_read(bool oneItem)
    {
        var gate = new BeforeReadOf("Cards");
        using var session = await StartAsync(DateTimeOffset.UtcNow, gate);
        var accountId = await session.NewAccountAsync("With a card");
        var cardId = await session.NewCardAsync(accountId);
        var itemId = await session.NewItemWithCardAsync("2090-12", cardId);
        Task? delete = null;
        gate.Action = async readerSession =>
        {
            delete = DeleteItemThenAccountAsync();
            await DoneOrBlockedByAsync(delete, readerSession);
        };

        var read = await session.SendAsync(
            HttpMethod.Get,
            oneItem ? $"/api/planned-expenses/{itemId}" : "/api/planned-expenses?month=2090-12");

        Assert.True(read.Status == 200, read.Body);
        Assert.Contains("4821", read.Body);
        Assert.NotNull(delete);
        await delete;

        async Task DeleteItemThenAccountAsync()
        {
            var item = await session.SendAsync(HttpMethod.Delete, $"/api/planned-expenses/{itemId}");
            var account = await session.SendAsync(HttpMethod.Delete, $"/api/accounts/{accountId}");
            Assert.Equal((204, 204), (item.Status, account.Status));
        }
    }

    /// <summary>Returns when the task has ended, or when the database holds one of its requests behind a session.</summary>
    private static async Task DoneOrBlockedByAsync(Task task, int sessionId)
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        await using var db = await TestDatabase.OpenConnectionAsync();
        while (!task.IsCompleted
            && await db.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM sys.dm_exec_requests WHERE blocking_session_id = @sessionId",
                new { sessionId }) == 0)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(20), limit.Token);
        }
    }

    private async Task<Session> StartAsync(DateTimeOffset utcNow, IInterceptor? interceptor = null)
    {
        var clock = new FakeTimeProvider(utcNow);
        var app = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.AddSingleton<TimeProvider>(clock);
                if (interceptor is not null)
                {
                    services.ConfigureDbContext<AppDbContext>(options => options.AddInterceptors(interceptor));
                }
            }));
        var user = await factory.CreateUserAsync(Password);
        var client = app.CreateClient();
        using (var login = await ApiFactory.SignInAsync(client, user.Email!, Password))
        {
            Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        }

        var session = new Session(app, client, user.Id);
        session.CategoryId = await session.NewCategoryAsync("Bills");
        // A second category, so deleting one never leaves the user without an active category.
        await session.NewCategoryAsync("Food");

        return session;
    }

    /// <summary>Runs the action once, just before the next read of the table.</summary>
    private sealed class BeforeReadOf(string table) : DbCommandInterceptor
    {
        public Func<int, Task>? Action { get; set; }

        public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            if (Action is { } action && command.CommandText.Contains($"FROM [{table}]", StringComparison.Ordinal))
            {
                Action = null;
                await action(((SqlConnection)command.Connection!).ServerProcessId);
            }

            return result;
        }
    }

    private sealed record Item(
        Guid Id, string Month, decimal Amount, Guid CategoryId, string Description, string Note, string State,
        byte[] Version);

    private sealed record Result(int Status, string? Detail, string Body);

    private sealed class Session(IDisposable app, HttpClient client, string userId) : IDisposable
    {
        public Guid CategoryId { get; set; }

        public object Body(
            string month, Guid? categoryId = null, Guid? accountId = null, string? paymentMethod = null) => new
        {
            month,
            amount = 10m,
            currency = "BAM",
            categoryId = categoryId ?? CategoryId,
            accountId,
            paymentMethod,
            description = "Kasko insurance",
        };

        public async Task<Result> SendAsync(HttpMethod method, string path, object? body = null)
        {
            using var request = new HttpRequestMessage(method, path);
            if (body is not null)
            {
                request.Content = JsonContent.Create(body);
            }

            using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
            var text = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
            string? detail = null;
            if (response.StatusCode == HttpStatusCode.Conflict)
            {
                using var json = JsonDocument.Parse(text);
                detail = json.RootElement.GetProperty("detail").GetString();
            }

            return new Result((int)response.StatusCode, detail, text);
        }

        private async Task<Guid> CreatedIdAsync(string path, object body)
        {
            var result = await SendAsync(HttpMethod.Post, path, body);
            Assert.True(result.Status == 201, result.Body);
            using var json = JsonDocument.Parse(result.Body);

            return json.RootElement.GetProperty("id").GetGuid();
        }

        public Task<Guid> NewCategoryAsync(string name) => CreatedIdAsync("/api/categories", new { name });

        public Task<Guid> NewAccountAsync(string name) =>
            CreatedIdAsync("/api/accounts", new { type = "Online", name, currency = "BAM", provider = "PayPal" });

        /// <summary>An item of 10 KM in any month, through the seeding endpoint or, here, written to the database.</summary>
        public async Task<Item> SeedAsync(string month)
        {
            await using var db = await TestDatabase.OpenConnectionAsync();
            var id = Guid.NewGuid();
            await db.ExecuteAsync(
                """
                INSERT INTO PlannedExpenses (Id, UserId, Month, Amount, Currency, CategoryId, Description, Note, State)
                VALUES (@id, @userId, @month, 10, 'BAM', @CategoryId, 'Kasko insurance', '', 'Planned')
                """,
                new { id, userId, month = month + "-01", CategoryId });

            return await ItemAsync(month, id);
        }

        public async Task<List<Item>> ItemsAsync(string month)
        {
            var result = await SendAsync(HttpMethod.Get, $"/api/planned-expenses?month={month}");
            Assert.True(result.Status == 200, result.Body);
            using var json = JsonDocument.Parse(result.Body);

            return json.RootElement.GetProperty("items").Deserialize<List<Item>>(JsonSerializerOptions.Web)!;
        }

        public async Task<Item> ItemAsync(string month, Guid id) => (await ItemsAsync(month)).Single(i => i.Id == id);

        public Task<Result> ChangeAsync(Item item, decimal? amount = null, string? note = null) => SendAsync(
            HttpMethod.Put,
            $"/api/planned-expenses/{item.Id}",
            new
            {
                month = item.Month,
                amount = amount ?? item.Amount,
                currency = "BAM",
                categoryId = item.CategoryId,
                description = item.Description,
                note = note ?? item.Note,
                version = item.Version,
            });

        public Task<Result> PayAsync(Guid id, string date) => SendAsync(
            HttpMethod.Post,
            $"/api/planned-expenses/{id}/pay",
            new { amount = 10m, currency = "BAM", date, categoryId = CategoryId, paymentMethod = "Card" });

        public Task<Result> CopyAsync(string month, bool replace, params Guid[] ids) =>
            SendAsync(HttpMethod.Post, "/api/planned-expenses/copy", new { month, itemIds = ids, replace });

        public async Task<decimal> ReportTotalAsync(string date)
        {
            var result = await SendAsync(HttpMethod.Get, $"/api/reports?period=month&date={date}");
            using var json = JsonDocument.Parse(result.Body);

            return json.RootElement.GetProperty("currencies").EnumerateArray()
                .Sum(c => c.GetProperty("total").GetDecimal());
        }

        /// <summary>The plan and the one item, four times each, all at once.</summary>
        public Task<Result>[] ReadMany(string month, Guid id) =>
        [
            .. Enumerable.Range(0, 4).SelectMany(_ => new[]
            {
                SendAsync(HttpMethod.Get, $"/api/planned-expenses?month={month}"),
                SendAsync(HttpMethod.Get, $"/api/planned-expenses/{id}"),
            }),
        ];

        public async Task<Guid> PaidExpenseIdAsync(Guid itemId, string date)
        {
            var result = await PayAsync(itemId, date);
            Assert.True(result.Status == 201, result.Body);
            using var json = JsonDocument.Parse(result.Body);

            return json.RootElement.GetProperty("id").GetGuid();
        }

        public Task<Guid> NewCardAsync(Guid accountId) => CreatedIdAsync(
            $"/api/accounts/{accountId}/cards", new { name = "Visa", last4 = "4821", type = "Debit" });

        public Task<Guid> NewItemWithCardAsync(string month, Guid cardId) => CreatedIdAsync(
            "/api/planned-expenses",
            new
            {
                month,
                amount = 10m,
                currency = "BAM",
                categoryId = CategoryId,
                paymentMethod = "Card",
                cardId,
                description = "Kasko insurance",
            });

        public async Task<int> CountExpensesAsync()
        {
            await using var db = await TestDatabase.OpenConnectionAsync();

            return await db.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM Expenses WHERE UserId = @userId", new { userId });
        }

        public void Dispose()
        {
            client.Dispose();
            app.Dispose();
        }
    }
}
