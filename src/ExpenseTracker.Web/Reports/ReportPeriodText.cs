using System.Globalization;

using ExpenseTracker.Core.Reports;

namespace ExpenseTracker.Web.Reports;

/// <summary>The period as the page writes it: <c>16 November 2026</c>, <c>16 November 2026 – 22 November 2026</c>, <c>November 2026</c>.</summary>
public static class ReportPeriodText
{
    public static string Format(ReportPeriod period) => period.Kind switch
    {
        ReportPeriodKind.Day => Day(period.From),
        ReportPeriodKind.Week => $"{Day(period.From)} – {Day(period.To)}",
        _ => period.From.ToString("MMMM yyyy", CultureInfo.InvariantCulture),
    };

    private static string Day(DateOnly date) => date.ToString("d MMMM yyyy", CultureInfo.InvariantCulture);
}
