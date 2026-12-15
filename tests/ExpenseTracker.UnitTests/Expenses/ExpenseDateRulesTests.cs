using ExpenseTracker.Core.Expenses;
using Microsoft.Extensions.Time.Testing;

namespace ExpenseTracker.UnitTests.Expenses;

public sealed class ExpenseDateRulesTests
{
    // Copied from US-EXP-01/AC10 and AC20, and the notes of AC20.
    private const string InFuture = "Date cannot be in the future.";
    private const string DoesNotExist =
        "This time does not exist in your time zone because of the daylight saving time change.";
    private const string NotValid = "Date is not valid.";
    private const string Required = "Date is required.";

    // The table in docs/test-cases/04-expenses.md, checked with .NET outside the app. The clock is set
    // as a UTC moment; the expectations are written in local time.
    private static FakeTimeProvider ClockAtUtc(int year, int month, int day, int hour, int minute) =>
        new(new DateTimeOffset(year, month, day, hour, minute, 0, TimeSpan.Zero));

    // TC-EXP-006, boundary values: the end of the local day.
    [Fact]
    public void At_23_59_the_same_local_day_is_accepted_and_the_next_one_is_not()
    {
        var clock = ClockAtUtc(2026, 11, 30, 22, 59); // 30 Nov 23:59 local

        var sameDay = ExpenseDateRules.Resolve(new DateTime(2026, 11, 30, 23, 59, 0), clock);
        var nextDay = ExpenseDateRules.Resolve(new DateTime(2026, 12, 1, 0, 0, 0), clock);

        Assert.Null(sameDay.Error);
        Assert.Equal(new DateTimeOffset(2026, 11, 30, 23, 59, 0, TimeSpan.FromHours(1)), sameDay.Date);
        Assert.Equal(InFuture, nextDay.Error);
    }

    // TC-EXP-006, AC19: the rule is about the date, not the time of day.
    [Fact]
    public void A_later_time_on_the_same_local_day_is_accepted()
    {
        var clock = ClockAtUtc(2026, 11, 30, 9, 0); // 30 Nov 10:00 local

        Assert.Null(ExpenseDateRules.Resolve(new DateTime(2026, 11, 30, 15, 0, 0), clock).Error);
    }

    // TC-EXP-007: after local midnight the UTC date is still the day before.
    [Fact]
    public void Just_after_local_midnight_the_local_date_decides_not_the_utc_date()
    {
        var clock = ClockAtUtc(2026, 11, 30, 23, 30); // 1 Dec 00:30 local

        var today = ExpenseDateRules.Resolve(new DateTime(2026, 12, 1, 0, 10, 0), clock);
        var tomorrow = ExpenseDateRules.Resolve(new DateTime(2026, 12, 2, 0, 0, 0), clock);

        Assert.Null(today.Error);
        Assert.Equal(InFuture, tomorrow.Error);
        Assert.Equal(new DateOnly(2026, 12, 1), ExpenseDateRules.Today(clock));
    }

    // TC-EXP-008: the days daylight saving time starts (+02:00 from 03:00) and ends (+01:00 from 03:00).
    [Theory]
    [InlineData(2026, 3, 29, 21, 59, 2026, 3, 29, 2026, 3, 30)]
    [InlineData(2026, 10, 25, 22, 59, 2026, 10, 25, 2026, 10, 26)]
    public void On_the_days_the_clocks_change_the_same_day_is_accepted_and_the_next_is_not(
        int cy, int cm, int cd, int ch, int cmin, int ay, int am, int ad, int ry, int rm, int rd)
    {
        var clock = ClockAtUtc(cy, cm, cd, ch, cmin); // 23:59 local

        Assert.Null(ExpenseDateRules.Resolve(new DateTime(ay, am, ad, 23, 59, 0), clock).Error);
        Assert.Equal(InFuture, ExpenseDateRules.Resolve(new DateTime(ry, rm, rd, 0, 0, 0), clock).Error);
    }

    // TC-EXP-009: a time that does not exist.
    [Fact]
    public void A_time_that_does_not_exist_is_rejected()
    {
        var clock = ClockAtUtc(2026, 6, 1, 12, 0);

        var result = ExpenseDateRules.Resolve(new DateTime(2026, 3, 29, 2, 30, 0), clock);

        Assert.Equal(DoesNotExist, result.Error);
        Assert.Null(result.Date);
    }

    // TC-EXP-009: a time that happens twice is the first one, with the summer offset.
    [Fact]
    public void A_time_that_happens_twice_is_the_first_one_with_the_summer_offset()
    {
        var clock = ClockAtUtc(2026, 11, 30, 12, 0);

        var result = ExpenseDateRules.Resolve(new DateTime(2026, 10, 25, 2, 30, 0), clock);

        Assert.Null(result.Error);
        Assert.Equal(TimeSpan.FromHours(2), result.Date!.Value.Offset);
        Assert.Equal(new DateTime(2026, 10, 25, 2, 30, 0), result.Date.Value.DateTime);
    }

    // TC-EXP-009 control: 03:00 exists and has the summer offset.
    [Fact]
    public void The_first_time_after_the_skipped_hour_is_accepted_with_the_summer_offset()
    {
        var clock = ClockAtUtc(2026, 6, 1, 12, 0);

        var result = ExpenseDateRules.Resolve(new DateTime(2026, 3, 29, 3, 0, 0), clock);

        Assert.Null(result.Error);
        Assert.Equal(TimeSpan.FromHours(2), result.Date!.Value.Offset);
    }

    // Offsets outside the changes: winter +01:00, summer +02:00.
    [Theory]
    [InlineData(2026, 1, 15, 12, 0, 1)]
    [InlineData(2026, 7, 15, 12, 0, 2)]
    public void The_offset_follows_the_season(int y, int mo, int d, int h, int mi, int hours)
    {
        var clock = ClockAtUtc(2026, 12, 1, 12, 0);

        var result = ExpenseDateRules.Resolve(new DateTime(y, mo, d, h, mi, 0), clock);

        Assert.Equal(TimeSpan.FromHours(hours), result.Date!.Value.Offset);
    }

    // TC-EXP-009 (API only): local time without an offset.
    [Theory]
    [InlineData("2026-03-29T03:00")]
    [InlineData("2026-03-29T03:00:00")]
    [InlineData("2026-03-29T03:00:00.123")]
    public void The_api_date_is_local_time_without_an_offset(string text)
    {
        var clock = ClockAtUtc(2026, 6, 1, 12, 0);

        var result = ExpenseDateRules.Parse(text, clock);

        Assert.Null(result.Error);
        Assert.Equal(TimeSpan.FromHours(2), result.Date!.Value.Offset);
    }

    // TC-EXP-009 (API only), equivalence partitioning of invalid values.
    [Theory]
    [InlineData("2026-03-29T03:00+02:00")]
    [InlineData("2026-03-29T03:00Z")]
    [InlineData("2026-03-29")]
    [InlineData("not a date")]
    [InlineData("2026-13-01T10:00")]
    [InlineData("29.03.2026 03:00")]
    public void An_api_date_with_an_offset_or_not_a_date_is_not_valid(string text)
    {
        var clock = ClockAtUtc(2026, 6, 1, 12, 0);

        Assert.Equal(NotValid, ExpenseDateRules.Parse(text, clock).Error);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void A_missing_api_date_is_required(string? text)
    {
        Assert.Equal(Required, ExpenseDateRules.Parse(text, ClockAtUtc(2026, 6, 1, 12, 0)).Error);
    }

    // The earliest and the latest date a text can hold: neither may crash (a crash would be a 500 in the API).
    [Fact]
    public void The_earliest_date_is_not_valid_and_the_latest_is_in_the_future()
    {
        var clock = ClockAtUtc(2026, 6, 1, 12, 0);

        Assert.Equal(NotValid, ExpenseDateRules.Parse("0001-01-01T00:00", clock).Error);
        Assert.Equal(InFuture, ExpenseDateRules.Parse("9999-12-31T23:59", clock).Error);
    }

    // The order of the checks: a time that does not exist is reported before a date in the future.
    [Fact]
    public void A_future_time_that_does_not_exist_is_reported_as_not_existing()
    {
        var clock = ClockAtUtc(2026, 1, 1, 12, 0);

        Assert.Equal(DoesNotExist, ExpenseDateRules.Resolve(new DateTime(2026, 3, 29, 2, 30, 0), clock).Error);
    }

    // The local date of a stored expense: the local part, not the UTC date.
    [Fact]
    public void The_local_date_of_an_expense_ignores_the_utc_date()
    {
        var date = new DateTimeOffset(2026, 11, 1, 0, 30, 0, TimeSpan.FromHours(1)); // 31 Oct 23:30 UTC

        Assert.Equal(new DateOnly(2026, 11, 1), ExpenseDateRules.LocalDate(date));
    }
}
