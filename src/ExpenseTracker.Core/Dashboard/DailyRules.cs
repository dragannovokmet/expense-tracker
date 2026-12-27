namespace ExpenseTracker.Core.Dashboard;

/// <summary>The daily amounts of a month, in KM (US-DSH-01).</summary>
public static class DailyRules
{
    /// <summary>
    /// What was spent per day that has passed, today included (AC3). It is an ordinary amount, so it is rounded half up.
    /// <c>null</c> in a future month, which has no such day (AC8).
    /// </summary>
    public static decimal? Average(decimal spent, MonthProgress progress) =>
        progress.DaysPassed == 0 ? null : Math.Round(spent / progress.DaysPassed, 2, MidpointRounding.AwayFromZero);

    /// <summary>
    /// How much can be spent on each day that is left, today included (AC4). What is planned and not paid is taken off
    /// first. The amount is a limit, so it is cut and never rounded up, and it is never negative (AC6). <c>null</c>
    /// without a budget (AC9) and outside the current month (AC7, AC8).
    /// </summary>
    /// <param name="budget">The overall budget, or <c>null</c> without one.</param>
    /// <param name="spent">What was spent in the month.</param>
    /// <param name="stillToPay">The planned items of the month that are not paid. Only those in KM (AC24).</param>
    /// <param name="progress">How far the month has come.</param>
    public static decimal? LeftPerDay(decimal? budget, decimal spent, decimal stillToPay, MonthProgress progress)
    {
        if (budget is not { } amount || progress.DaysLeft is not { } days)
        {
            return null;
        }

        var free = Math.Max(0m, amount - spent - stillToPay);
        return Math.Truncate(free * 100m / days) / 100m;
    }
}
