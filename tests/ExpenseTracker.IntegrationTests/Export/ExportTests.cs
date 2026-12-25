using System.Net;
using System.Net.Http.Json;
using System.Text;

using ExpenseTracker.Core.Expenses;
using ExpenseTracker.Infrastructure.Expenses;
using ExpenseTracker.Infrastructure.Persistence;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace ExpenseTracker.IntegrationTests.Export;

/// <summary>The parts of the export that need a set clock or many stored expenses (US-CSV-01).</summary>
public sealed class ExportTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Password = "Lozinka123";

    // TC-CSV-014, boundary values: the end of a local day, then just after local midnight, when the UTC date is
    // still the day before.
    [Fact]
    public async Task The_file_is_named_by_the_local_date()
    {
        var clock = new FakeTimeProvider(new(2026, 11, 30, 22, 59, 0, TimeSpan.Zero)); // 30 Nov 23:59 local
        using var app = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(clock)));
        using var client = app.CreateClient();
        await SignInNewUserAsync(client);

        using var before = await ExportAsync(client);
        clock.Advance(TimeSpan.FromMinutes(31)); // 1 Dec 00:30 local, 30 Nov 23:30 UTC
        using var after = await ExportAsync(client);

        Assert.Equal("expenses-2026-11-30.csv", before.Content.Headers.ContentDisposition?.FileName);
        Assert.Equal("expenses-2026-12-01.csv", after.Content.Headers.ContentDisposition?.FileName);
    }

    // TC-CSV-002: there is no limit on the number of expenses. It shows only that: it does not catch a query that
    // sends the IDs back with Contains, because EF Core copes with more than SQL Server's 2100 parameters itself.
    [Fact]
    public async Task More_than_2100_expenses_are_all_exported()
    {
        const int Count = 2101;
        using var client = factory.CreateClient();
        var userId = await SignInNewUserAsync(client);
        using var created = await client.PostAsJsonAsync(
            "/api/categories", new { name = "Food" }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var category = await created.Content.ReadFromJsonAsync<Created>(TestContext.Current.CancellationToken);

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Expenses.AddRange(Enumerable.Range(1, Count).Select(i => new Expense
            {
                UserId = userId,
                Amount = i,
                Currency = "BAM",
                Date = new DateTimeOffset(2026, 11, 1, 12, 0, 0, TimeSpan.FromHours(1)),
                CategoryId = category!.Id,
                PaymentMethod = PaymentMethod.Cash,
                SearchText = string.Empty,
                CreatedAt = DateTimeOffset.UtcNow,
            }));
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        using var response = await ExportAsync(client);

        var lines = Encoding.UTF8
            .GetString(await response.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken))
            .Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(Count + 1, lines.Length);
        Assert.All(lines.Skip(1), line => Assert.Contains(";Food;Cash;", line));
    }

    private static async Task<HttpResponseMessage> ExportAsync(HttpClient client)
    {
        var response = await client.GetAsync("/api/expenses/export", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return response;
    }

    private async Task<string> SignInNewUserAsync(HttpClient client)
    {
        var user = await factory.CreateUserAsync(Password);
        using var login = await ApiFactory.SignInAsync(client, user.Email!, Password);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        return user.Id;
    }

    private sealed record Created(Guid Id);
}
