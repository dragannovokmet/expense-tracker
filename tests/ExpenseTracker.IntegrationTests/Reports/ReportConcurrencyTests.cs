using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using ExpenseTracker.Infrastructure.Persistence;

using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ExpenseTracker.IntegrationTests.Reports;

/// <summary>
/// A report reads the expenses first and the names of their categories and accounts after them. Error guessing: an
/// expense, and then the category or the account it used, are deleted in between.
/// </summary>
public sealed class ReportConcurrencyTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Password = "Lozinka123";

    // Just before the names are read, and just before the first sum: the lock must be there from the start, not only
    // around the names.
    [Theory]
    [InlineData("Expenses", "accounts")]
    [InlineData("Categories", "categories")]
    [InlineData("Accounts", "accounts")]
    public async Task What_an_expense_uses_cannot_be_deleted_in_the_middle_of_a_report(string table, string path)
    {
        var gate = new BeforeReadOf(table);
        using var app = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.ConfigureDbContext<AppDbContext>(options => options.AddInterceptors(gate))));
        var user = await factory.CreateUserAsync(Password);
        using var client = app.CreateClient();
        using (var login = await ApiFactory.SignInAsync(client, user.Email!, Password))
        {
            Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        }

        // A second category, so deleting the first one never leaves the user without an active category.
        await AddAsync("categories", new { name = "Food" });
        var categoryId = await AddAsync("categories", new { name = "Used category" });
        var accountId = await AddAsync(
            "accounts", new { type = "Online", name = "Used account", currency = "BAM", provider = "PayPal" });
        var expenseId = await AddAsync("expenses", new
        {
            amount = 25m,
            currency = "BAM",
            date = "2026-11-16T12:00",
            categoryId,
            accountId,
            paymentMethod = "Card",
        });
        var usedId = path == "categories" ? categoryId : accountId;

        Task? delete = null;
        gate.Action = async readerSession =>
        {
            delete = DeleteExpenseThenWhatItUsedAsync();
            await BeforeReadOf.DoneOrBlockedByAsync(delete, readerSession);
        };

        using var report = await client.GetAsync(
            "/api/reports?period=month&date=2026-11-16", TestContext.Current.CancellationToken);
        var body = await report.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        // The report is of the moment before the delete: the expense with both names.
        Assert.True(report.StatusCode == HttpStatusCode.OK, body);
        Assert.Contains("\"Used category\"", body);
        Assert.Contains("\"Used account\"", body);
        Assert.NotNull(delete);
        await delete;

        async Task DeleteExpenseThenWhatItUsedAsync()
        {
            using var expense = await client.DeleteAsync($"/api/expenses/{expenseId}", TestContext.Current.CancellationToken);
            using var used = await client.DeleteAsync($"/api/{path}/{usedId}", TestContext.Current.CancellationToken);
            Assert.Equal((HttpStatusCode.NoContent, HttpStatusCode.NoContent), (expense.StatusCode, used.StatusCode));
        }

        async Task<Guid> AddAsync(string kind, object item)
        {
            using var response = await client.PostAsJsonAsync($"/api/{kind}", item, TestContext.Current.CancellationToken);
            var text = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
            Assert.True(response.StatusCode == HttpStatusCode.Created, text);
            using var json = JsonDocument.Parse(text);

            return json.RootElement.GetProperty("id").GetGuid();
        }
    }
}
