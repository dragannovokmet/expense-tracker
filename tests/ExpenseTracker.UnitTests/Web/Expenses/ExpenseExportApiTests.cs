using System.Net;

using ExpenseTracker.UnitTests.Web.Auth;
using ExpenseTracker.Web.Expenses;

namespace ExpenseTracker.UnitTests.Web.Expenses;

/// <summary>A failed export is a message and never a file (TC-CSV-010, error guessing).</summary>
public sealed class ExpenseExportApiTests
{
    // Copied from US-CSV-01/AC10.
    private const string Failed = "Could not export the expenses. Try again.";

    private static Task<ExpenseExportResult> ExportAsync(FakeHandler handler) =>
        new ExpensesApi(FakeHandler.Client(handler)).ExportAsync(ExpenseListQuery.Default);

    private static HttpResponseMessage File(string? disposition)
    {
        var response = FakeHandler.Json(HttpStatusCode.OK, "Date;Amount", "text/csv");
        if (disposition is not null)
        {
            response.Content.Headers.Add("Content-Disposition", disposition);
        }

        return response;
    }

    [Fact]
    public async Task The_file_has_the_name_the_server_gave_it()
    {
        var result = await ExportAsync(
            FakeHandler.Always(() => File("attachment; filename=expenses-2026-12-17.csv")));

        Assert.Null(result.Error);
        Assert.Equal("expenses-2026-12-17.csv", result.FileName);
        Assert.Equal("Date;Amount"u8.ToArray(), result.Content);
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.BadRequest)]
    public async Task An_error_answer_is_a_message_and_no_file(HttpStatusCode status)
    {
        var result = await ExportAsync(FakeHandler.Always(() => FakeHandler.Json(status, "{}")));

        Assert.Equal((Failed, (byte[]?)null), (result.Error, result.Content));
    }

    [Fact]
    public async Task A_lost_connection_or_no_answer_in_time_gives_the_same_message()
    {
        foreach (var exception in new Exception[] { FakeHandler.Unreachable(), FakeHandler.Timeout() })
        {
            var result = await ExportAsync(FakeHandler.Throwing(exception));

            Assert.Equal((Failed, (byte[]?)null), (result.Error, result.Content));
        }
    }

    [Fact]
    public async Task An_answer_without_a_file_name_is_a_failure()
    {
        var result = await ExportAsync(FakeHandler.Always(() => File(null)));

        Assert.Equal((Failed, (byte[]?)null), (result.Error, result.Content));
    }
}
