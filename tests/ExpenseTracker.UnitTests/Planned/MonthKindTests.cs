using System.Globalization;

using ExpenseTracker.Core.Planned;
using Microsoft.Extensions.Time.Testing;

namespace ExpenseTracker.UnitTests.Planned;

public sealed class MonthKindTests
{
    // TC-PLN-052 (the rule), boundary values: the month changes at local midnight, not at UTC midnight.
    // In winter Sarajevo is one hour ahead of UTC.
    [Theory]
    [InlineData("2026-11-30T22:59:00Z", "2026-11-01", MonthKind.Current)]
    [InlineData("2026-11-30T22:59:00Z", "2026-12-01", MonthKind.Future)]
    [InlineData("2026-11-30T23:00:00Z", "2026-11-01", MonthKind.Past)]
    [InlineData("2026-11-30T23:00:00Z", "2026-12-01", MonthKind.Current)]
    [InlineData("2026-11-30T23:00:00Z", "2027-01-01", MonthKind.Future)]
    // Any day stands for its month.
    [InlineData("2026-12-15T12:00:00Z", "2026-12-31", MonthKind.Current)]
    [InlineData("2026-12-15T12:00:00Z", "2025-12-15", MonthKind.Past)]
    public void The_month_is_compared_with_the_local_month_of_the_clock(string utc, string month, MonthKind kind)
    {
        var clock = new FakeTimeProvider(DateTimeOffset.Parse(utc, CultureInfo.InvariantCulture));

        Assert.Equal(kind, MonthKinds.Of(DateOnly.Parse(month, CultureInfo.InvariantCulture), clock));
    }
}
