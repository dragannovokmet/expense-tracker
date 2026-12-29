using System.Data.Common;

using Dapper;

using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace ExpenseTracker.IntegrationTests;

/// <summary>
/// Runs the action once, just before the next read of the table. For what happens when data is deleted in the middle of
/// a request: repeating the requests misses that moment in some runs, so the order is forced here.
/// </summary>
public sealed class BeforeReadOf(string table) : DbCommandInterceptor
{
    public Func<int, Task>? Action { get; set; }

    public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        if (Action is { } action && command.CommandText.Contains($"FROM [{table}]", StringComparison.Ordinal))
        {
            Action = null;
            await action(((SqlConnection)command.Connection!).ServerProcessId);
        }

        return result;
    }

    /// <summary>Returns when the task has ended, or when the database holds one of its requests behind a session.</summary>
    public static async Task DoneOrBlockedByAsync(Task task, int sessionId)
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        await using var db = await TestDatabase.OpenConnectionAsync();
        while (!task.IsCompleted
            && await db.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM sys.dm_exec_requests WHERE blocking_session_id = @sessionId",
                new { sessionId }) == 0)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(20), limit.Token);
        }
    }
}
