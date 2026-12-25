using System.Globalization;

using ExpenseTracker.Core.Expenses;
using ExpenseTracker.Core.Text;

namespace ExpenseTracker.Core.Groups;

/// <summary>
/// Name and period of a group of expenses (US-GRP-01/AC3 to AC5, AC9, AC11, AC18). The note follows the note of
/// an expense: <see cref="ExpenseTextRules.ValidateNote"/>.
/// </summary>
public static class GroupRules
{
    public const int NameMaxLength = 50;

    public const string NameRequiredMessage = "Name is required.";
    public static readonly string NameTooLongMessage = $"Name can have at most {NameMaxLength} characters.";
    public const string NameLineBreakMessage = "Name cannot contain line breaks or tabs.";
    public const string NameInvisibleMessage = "Name cannot contain invisible characters.";

    public static string? ValidateName(string? name) =>
        TextRules.ValidateRequired(
            name,
            NameMaxLength,
            new(NameRequiredMessage, NameLineBreakMessage, NameInvisibleMessage, NameTooLongMessage));

    /// <summary>The form in which names are compared, the same as for categories (US-GRP-01/AC4).</summary>
    public static string NormalizeName(string name) => TextNormalizer.Normalize(name);

    /// <summary>
    /// The start or the end of the period, written as <c>2026-11-01</c>. Both are optional: empty means no date.
    /// </summary>
    public static GroupDateResult ParseDate(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return new(null, null);
        }

        return DateOnly.TryParseExact(
            text.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? new(date, null)
            : new(null, ExpenseDateRules.NotValidMessage);
    }

    /// <summary>A period can be one day, or open on either side (US-GRP-01/AC5, AC11).</summary>
    public static string? ValidatePeriod(DateOnly? from, DateOnly? to) => ExpenseListRules.ValidatePeriod(from, to);
}

/// <summary>A date of the period, or the message why the value is not a date.</summary>
public sealed record GroupDateResult(DateOnly? Date, string? Error);
