using System.Globalization;
using System.Net.Http.Json;

using ExpenseTracker.Core.Reports;
using ExpenseTracker.Web.Accounts;

namespace ExpenseTracker.Web.Reports;

/// <summary>Calls the report endpoint of the API (/api/reports).</summary>
public sealed class ReportsApi(HttpClient http)
{
    public const string LoadFailedMessage = "Could not load the report. Try again.";

    public async Task<ReportResult> GetAsync(ReportPeriodKind kind, DateOnly date)
    {
        var period = kind switch
        {
            ReportPeriodKind.Day => "day",
            ReportPeriodKind.Week => "week",
            _ => "month",
        };

        try
        {
            using var response = await http.GetAsync(
                $"api/reports?period={period}&date={date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}");

            // A 401 has already been handled by UnauthorizedHandler (the user is sent to the sign-in page).
            if (!response.IsSuccessStatusCode)
            {
                return new ReportResult(null, LoadFailedMessage);
            }

            var report = await response.Content.ReadFromJsonAsync<ReportResponse>();

            return report is null ? new ReportResult(null, LoadFailedMessage) : new ReportResult(report, null);
        }
        catch (Exception ex) when (ApiCalls.IsCommunicationFailure(ex))
        {
            return new ReportResult(null, LoadFailedMessage);
        }
    }
}
