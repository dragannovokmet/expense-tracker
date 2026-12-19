namespace ExpenseTracker.ApiTests.Reports;

/// <summary>US-REP-01: which expenses belong to a day, a week and a month, and which requests are rejected.</summary>
public sealed class ReportPeriodTests : ReportApiTestBase
{
    private string _food = null!;

    [SetUp]
    public async Task FindCategory()
    {
        _food = await CategoryIdAsync(Me, "Food");
    }

    private Task<string> AddAsync(decimal amount, string date, string currency = "BAM") =>
        AddExpenseOkAsync(Me, Body(_food, amount, currency, date, "Cash"));

    // TC-REP-002 (AC2), boundary values: a day runs from 00:00 to 23:59.
    [Test]
    public async Task A_day_runs_from_00_00_to_23_59()
    {
        await AddAsync(1m, "2026-11-15T23:59");
        await AddAsync(2m, "2026-11-16T00:00");
        await AddAsync(4m, "2026-11-16T23:59");
        await AddAsync(8m, "2026-11-17T00:00");

        var report = await ReportAsync(Me, "day", "2026-11-16");

        Assert.That(report, Has.Property(nameof(ReportData.From)).EqualTo("2026-11-16")
            .And.Property(nameof(ReportData.To)).EqualTo("2026-11-16")
            .And.Property(nameof(ReportData.Period)).EqualTo("day"));
        Assert.That(report["BAM"], Has.Property(nameof(CurrencyData.Total)).EqualTo(6m)
            .And.Property(nameof(CurrencyData.Count)).EqualTo(2));
    }

    // TC-REP-004 (AC3, AC5), boundary values: a week is Monday to Sunday, also over a change of year.
    [Test]
    public async Task A_week_is_Monday_to_Sunday_for_every_day_of_the_week()
    {
        await AddAsync(1m, "2026-11-15T12:00"); // Sunday before
        await AddAsync(2m, "2026-11-16T00:00"); // Monday
        await AddAsync(4m, "2026-11-22T23:59"); // Sunday
        await AddAsync(8m, "2026-11-23T00:00"); // Monday after

        foreach (var date in new[] { "2026-11-16", "2026-11-18", "2026-11-22" })
        {
            var report = await ReportAsync(Me, "week", date);

            Assert.That(report.From, Is.EqualTo("2026-11-16"), date);
            Assert.That(report.To, Is.EqualTo("2026-11-22"), date);
            Assert.That(report["BAM"].Total, Is.EqualTo(6m), date);
        }
    }

    [Test]
    public async Task A_week_over_the_change_of_year_is_not_cut()
    {
        await AddAsync(1m, "2025-12-28T12:00"); // Sunday before
        await AddAsync(2m, "2025-12-31T12:00");
        await AddAsync(4m, "2026-01-01T12:00");
        await AddAsync(8m, "2026-01-05T12:00"); // Monday after

        var report = await ReportAsync(Me, "week", "2026-01-01");

        Assert.That(report.From, Is.EqualTo("2025-12-29"));
        Assert.That(report.To, Is.EqualTo("2026-01-04"));
        Assert.That(report["BAM"].Total, Is.EqualTo(6m));
    }

    // TC-REP-005 (AC4), boundary values: a month in a leap year.
    [Test]
    public async Task A_month_runs_from_the_first_to_the_last_day_also_in_a_leap_year()
    {
        await AddAsync(1m, "2024-01-31T23:59");
        await AddAsync(2m, "2024-02-01T00:00");
        await AddAsync(4m, "2024-02-29T23:59");
        await AddAsync(8m, "2024-03-01T00:00");

        var report = await ReportAsync(Me, "month", "2024-02-10");

        Assert.That(report.From, Is.EqualTo("2024-02-01"));
        Assert.That(report.To, Is.EqualTo("2024-02-29"));
        Assert.That(report["BAM"], Has.Property(nameof(CurrencyData.Total)).EqualTo(6m)
            .And.Property(nameof(CurrencyData.Count)).EqualTo(2));
    }

    // TC-REP-006 (AC9), (a): 1 Nov 00:30 local is still 31 Oct 23:30 in UTC. It belongs to November.
    [Test]
    public async Task An_expense_after_local_midnight_belongs_to_its_local_date_not_the_utc_date()
    {
        await AddAsync(5m, "2026-11-01T00:30");

        Assert.That((await ReportAsync(Me, "month", "2026-11-15")).Currencies, Has.Count.EqualTo(1));
        Assert.That((await ReportAsync(Me, "month", "2026-10-15")).Currencies, Is.Empty);
        Assert.That((await ReportAsync(Me, "day", "2026-11-01"))["BAM"].Total, Is.EqualTo(5m));
        Assert.That((await ReportAsync(Me, "day", "2026-10-31")).Currencies, Is.Empty);

        var week = await ReportAsync(Me, "week", "2026-11-01");
        Assert.That(week.From, Is.EqualTo("2026-10-26"));
        Assert.That(week["BAM"].Total, Is.EqualTo(5m));
    }

    // TC-REP-006 (AC18), (b): the days the clock changes have 23 and 25 hours. Both expenses of each day are counted.
    [TestCase("2026-03-29")]
    [TestCase("2026-10-25")]
    public async Task A_day_of_23_or_25_hours_counts_both_of_its_expenses(string day)
    {
        await AddAsync(1m, day + "T00:30");
        await AddAsync(2m, day + "T23:30");

        var report = await ReportAsync(Me, "day", day);

        Assert.That(report["BAM"], Has.Property(nameof(CurrencyData.Total)).EqualTo(3m)
            .And.Property(nameof(CurrencyData.Count)).EqualTo(2));
    }

    // TC-REP-011 (API part, AC10): a period without expenses is a normal answer with no currencies.
    [Test]
    public async Task A_period_without_expenses_is_an_empty_report_and_not_an_error()
    {
        await AddAsync(10m, "2026-11-10T12:00");

        var october = await ReportAsync(Me, "month", "2026-10-15");
        var november = await ReportAsync(Me, "month", "2026-11-15");

        Assert.That(october.Currencies, Is.Empty);
        Assert.That(november["BAM"].Total, Is.EqualTo(10m));
    }

    // TC-REP-015 (AC14), equivalence partitions: invalid parameters are rejected with a message under the right field.
    [TestCase("period=year&date=2026-11-16", "period", PeriodMessage)]
    [TestCase("period=Day&date=2026-11-16", "period", PeriodMessage)]
    [TestCase("period=MONTH&date=2026-11-16", "period", PeriodMessage)]
    [TestCase("period=&date=2026-11-16", "period", PeriodMessage)]
    [TestCase("date=2026-11-16", "period", PeriodMessage)]
    [TestCase("period=month", "date", DateRequiredMessage)]
    [TestCase("period=month&date=", "date", DateRequiredMessage)]
    [TestCase("period=month&date=2026-02-30", "date", "Date is not valid.")]
    [TestCase("period=month&date=abc", "date", "Date is not valid.")]
    [TestCase("period=month&date=2026-11-16T10%3A00", "date", "Date is not valid.")]
    public async Task An_invalid_request_is_rejected_and_the_valid_one_is_not(string query, string field, string message)
    {
        // Positive control in the same test: the same user and the same endpoint answer 200 for a valid request.
        Assert.That((await ReportRawAsync(Me, "period=month&date=2026-11-16")).Status, Is.EqualTo(200));

        await AssertRejectedAsync(await ReportRawAsync(Me, query), field, message);
    }

    // TC-REP-017 (API part, AC14), boundary values: the limits of the calendar, never a server error.
    [Test]
    public async Task The_limits_of_the_calendar_give_an_empty_report_or_400_and_never_500()
    {
        Assert.That((await ReportAsync(Me, "week", "0001-01-01")).Currencies, Is.Empty);
        Assert.That((await ReportAsync(Me, "month", "9999-12-31")).Currencies, Is.Empty);

        // 9999-12-31 is a Friday: its week would end after the last supported date.
        await AssertRejectedAsync(await ReportRawAsync(Me, "period=week&date=9999-12-31"), "date", "Date is not valid.");
    }

    // US-REP-01/AC7 notes: the page does not offer the future, but the API answers it with an empty report.
    [Test]
    public async Task A_period_in_the_future_is_an_empty_report()
    {
        var report = await ReportAsync(Me, "month", "2030-06-15");

        Assert.That(report.Currencies, Is.Empty);
        Assert.That(report.From, Is.EqualTo("2030-06-01"));
    }
}
