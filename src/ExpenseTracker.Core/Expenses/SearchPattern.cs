using System.Text;
using ExpenseTracker.Core.Text;

namespace ExpenseTracker.Core.Expenses;

/// <summary>
/// The expense search (US-EXP-04/AC9, AC10, AC20). The text of merchant, description and note is
/// normalized once, when the expense is saved (<see cref="BuildSearchText"/>), and the search term is
/// normalized the same way. In SQL <c>LIKE</c>, <c>%</c>, <c>_</c> and <c>[</c> mean something
/// special, so they are escaped and searched as text.
/// </summary>
public static class SearchPattern
{
    /// <summary>The escape character for <c>LIKE ... ESCAPE</c>.</summary>
    public const char Escape = '\\';

    // Merchant, description and note may contain line breaks, so the separator would not be unique.
    // Line breaks inside a field (and inside a search term) become spaces, so only the separator is one.
    private const char FieldSeparator = '\n';

    public static string BuildSearchText(string? merchant, string? description, string? note) =>
        string.Join(
            FieldSeparator,
            Prepare(merchant),
            Prepare(description),
            Prepare(note));

    /// <summary>The pattern for <c>LIKE</c> with <see cref="Escape"/>: the term anywhere in the text.</summary>
    public static string ToLikePattern(string term)
    {
        var normalized = Prepare(term);
        var pattern = new StringBuilder(normalized.Length + 2).Append('%');
        foreach (var character in normalized)
        {
            if (character is '%' or '_' or '[' or Escape)
            {
                pattern.Append(Escape);
            }

            pattern.Append(character);
        }

        return pattern.Append('%').ToString();
    }

    private static string Prepare(string? text) =>
        TextNormalizer.Normalize(text ?? string.Empty)
            .Replace("\r\n", " ", StringComparison.Ordinal)
            .Replace('\r', ' ')
            .Replace('\n', ' ');
}
