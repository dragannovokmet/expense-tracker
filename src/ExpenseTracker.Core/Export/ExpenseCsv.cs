using System.Globalization;
using System.Text;

using ExpenseTracker.Core.Expenses;

namespace ExpenseTracker.Core.Export;

/// <summary>One expense as it is written to the file. Names are the ones the user gave; <c>null</c> when there is none.</summary>
/// <param name="Date">Written as the local date and time; the offset is left out.</param>
public sealed record ExpenseCsvRow(
    DateTimeOffset Date,
    decimal Amount,
    string Currency,
    string Category,
    PaymentMethod PaymentMethod,
    string? Account,
    string? CardName,
    string? CardLast4,
    string Merchant,
    string Description,
    string Note,
    string? Group);

/// <summary>
/// The CSV file of the expense export (US-CSV-01): UTF-8 with BOM, separator <c>;</c>, decimal comma and no
/// thousands separator, CRLF after every record, so Excel with the regional settings used in BiH opens it with a
/// double click. An account number is never part of it.
/// </summary>
public static class ExpenseCsv
{
    private const char Separator = ';';
    private const string EndOfRecord = "\r\n";

    private static readonly string[] Header =
    [
        "Date", "Amount", "Currency", "Category", "Payment method", "Account", "Card", "Merchant", "Description",
        "Note", "Group",
    ];

    // Excel and other spreadsheets read a cell that starts with one of these as a formula (CSV injection).
    private static readonly char[] FormulaStarts = ['=', '+', '-', '@', '\t', '\r', '\n'];

    private static readonly char[] NeedsQuotes = [Separator, '"', '\r', '\n'];

    public static string FileName(DateOnly today) =>
        $"expenses-{today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}.csv";

    /// <summary>The bytes of the file: the BOM, the header row and one record per row, in the given order.</summary>
    public static byte[] ToBytes(IEnumerable<ExpenseCsvRow> rows) =>
        [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(Write(rows))];

    /// <summary>The text of the file, without the BOM.</summary>
    public static string Write(IEnumerable<ExpenseCsvRow> rows)
    {
        var text = new StringBuilder();
        AppendRecord(text, Header);

        foreach (var row in rows)
        {
            AppendRecord(
                text,
                row.Date.DateTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
                row.Amount.ToString("0.00", CultureInfo.InvariantCulture).Replace('.', ','),
                Text(row.Currency),
                Text(row.Category),
                PaymentMethodLabels.Display(row.PaymentMethod),
                Text(row.Account),
                Text(row.CardName is null ? null : $"{row.CardName} ****{row.CardLast4}"),
                Text(row.Merchant),
                Text(row.Description),
                Text(row.Note),
                Text(row.Group));
        }

        return text.ToString();
    }

    /// <summary>A text, never run as a formula: an apostrophe in front makes it text.</summary>
    private static string Text(string? value) =>
        string.IsNullOrEmpty(value) ? string.Empty
        : FormulaStarts.Contains(value[0]) ? "'" + value
        : value;

    // The apostrophe is already there, so it ends up inside the quotation marks.
    private static void AppendRecord(StringBuilder text, params IReadOnlyList<string> values) =>
        text.AppendJoin(Separator, values.Select(Quote)).Append(EndOfRecord);

    private static string Quote(string value) =>
        value.IndexOfAny(NeedsQuotes) < 0 ? value : $"\"{value.Replace("\"", "\"\"")}\"";
}
