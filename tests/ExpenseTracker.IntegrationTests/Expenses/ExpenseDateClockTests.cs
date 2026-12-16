using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace ExpenseTracker.IntegrationTests.Expenses;

/// <summary>
/// The date rules of an expense through the whole API, with a clock the test sets (TC-EXP-006, 007, 008). The rules
/// themselves are unit tests; these tests prove that the API reads "now" from the injected clock and applies the
/// local day. The clock is set as a UTC moment; the expectations are in local time (Europe/Sarajevo), from the
/// table in docs/test-cases/04-expenses.md.
/// </summary>
public sealed class ExpenseDateClockTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Password = "Lozinka123";
    private const string InFuture = "Date cannot be in the future.";

    // TC-EXP-006, boundary values: at 23:59 local the same day is accepted and the next one is not.
    [Fact]
    public async Task At_the_end_of_a_local_day_the_same_day_is_accepted_and_the_next_one_is_not()
    {
        using var session = await StartAsync(new(2026, 11, 30, 22, 59, 0, TimeSpan.Zero)); // 30 Nov 23:59 local

        Assert.Equal(HttpStatusCode.Created, (await session.AddAsync("2026-11-30T23:59")).Status);
        var next = await session.AddAsync("2026-12-01T00:00");
        Assert.Equal(HttpStatusCode.BadRequest, next.Status);
        Assert.Equal(InFuture, next.DateMessage);
    }

    // TC-EXP-006: the rule is about the date, not the time of day.
    [Fact]
    public async Task A_later_time_on_the_same_local_day_is_accepted()
    {
        using var session = await StartAsync(new(2026, 11, 30, 9, 0, 0, TimeSpan.Zero)); // 30 Nov 10:00 local

        Assert.Equal(HttpStatusCode.Created, (await session.AddAsync("2026-11-30T15:00")).Status);
    }

    // TC-EXP-007: after local midnight the UTC date is still the day before; the local date decides.
    [Fact]
    public async Task Just_after_local_midnight_the_local_date_decides()
    {
        using var session = await StartAsync(new(2026, 11, 30, 23, 30, 0, TimeSpan.Zero)); // 1 Dec 00:30 local

        Assert.Equal(HttpStatusCode.Created, (await session.AddAsync("2026-12-01T00:10")).Status);
        var tomorrow = await session.AddAsync("2026-12-02T00:00");
        Assert.Equal(HttpStatusCode.BadRequest, tomorrow.Status);
        Assert.Equal(InFuture, tomorrow.DateMessage);
    }

    // TC-EXP-008: the days the clocks change (summer time starts 29 Mar, ends 25 Oct 2026).
    [Theory]
    [InlineData(2026, 3, 29, 21, 59, "2026-03-29T23:59", "2026-03-30T00:00")]
    [InlineData(2026, 10, 25, 22, 59, "2026-10-25T23:59", "2026-10-26T00:00")]
    public async Task On_the_days_the_clocks_change_the_same_day_is_accepted_and_the_next_is_not(
        int year, int month, int day, int hour, int minute, string accepted, string rejected)
    {
        using var session = await StartAsync(new(year, month, day, hour, minute, 0, TimeSpan.Zero)); // 23:59 local

        Assert.Equal(HttpStatusCode.Created, (await session.AddAsync(accepted)).Status);
        var next = await session.AddAsync(rejected);
        Assert.Equal(HttpStatusCode.BadRequest, next.Status);
        Assert.Equal(InFuture, next.DateMessage);
    }

    /// <summary>
    /// A host of its own with the clock set to the given UTC moment (a fake clock cannot go back, so a test never shares
    /// one), and a new user who is signed in and has the category "Food". The session is made at the time of the test.
    /// </summary>
    private async Task<Session> StartAsync(DateTimeOffset utcNow)
    {
        var clock = new FakeTimeProvider(utcNow);
        var app = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(clock)));
        var user = await factory.CreateUserAsync(Password);
        var client = app.CreateClient();
        using (var login = await ApiFactory.SignInAsync(client, user.Email!, Password))
        {
            Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        }

        using var created = await client.PostAsJsonAsync("/api/categories", new { name = "Food" }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        using var json = JsonDocument.Parse(await created.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

        return new Session(app, client, json.RootElement.GetProperty("id").GetGuid());
    }

    private sealed class Session(IDisposable app, HttpClient client, Guid categoryId) : IDisposable
    {
        public async Task<(HttpStatusCode Status, string? DateMessage)> AddAsync(string date)
        {
            using var response = await client.PostAsJsonAsync(
                "/api/expenses",
                new { amount = 10m, currency = "BAM", date, categoryId, paymentMethod = "Card" },
                TestContext.Current.CancellationToken);
            if (response.StatusCode != HttpStatusCode.BadRequest)
            {
                return (response.StatusCode, null);
            }

            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

            return (response.StatusCode, json.RootElement.GetProperty("errors").GetProperty("date")[0].GetString());
        }

        public void Dispose()
        {
            client.Dispose();
            app.Dispose();
        }
    }
}
