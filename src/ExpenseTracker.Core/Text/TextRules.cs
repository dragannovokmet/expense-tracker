using System.Globalization;
using System.Text;

namespace ExpenseTracker.Core.Text;

/// <summary>The messages of one name field.</summary>
public sealed record NameMessages(string Required, string LineBreak, string Invisible, string TooLong);

/// <summary>
/// Validation shared by the names the user types. A name is one line of visible text. Spaces, tabs
/// and line breaks around it are removed before it is checked and saved; inside it, tabs and line
/// breaks are rejected. Other control and invisible characters are rejected anywhere.
/// </summary>
public static class TextRules
{
    private const int ZeroWidthJoiner = 0x200D;
    private const int EmojiPresentation = 0xFE0F;
    private const int BlackFlag = 0x1F3F4;

    /// <remarks>
    /// The length is in UTF-16 code units, as the <c>maxlength</c> of the browser and the database
    /// column count it, so an emoji usually counts as 2.
    /// </remarks>
    public static string? ValidateRequired(string? text, int maxLength, NameMessages messages)
    {
        // A text of only invisible characters is as empty as a text of only spaces.
        if (string.IsNullOrWhiteSpace(text) || text.EnumerateRunes().All(r => Rune.IsWhiteSpace(r) || IsInvisible(r)))
        {
            return messages.Required;
        }

        return ValidateSingleLine(text, maxLength, messages);
    }

    /// <summary>The same rules for a name that may be left out. The text is not blank.</summary>
    public static string? ValidateSingleLine(string text, int maxLength, NameMessages messages)
    {
        var trimmed = text.Trim();
        var runes = trimmed.EnumerateRunes().ToList();

        if (runes.Any(IsLineBreakOrTab))
        {
            return messages.LineBreak;
        }

        if (runes.All(IsInvisible) || runes.Where((_, i) => IsForbidden(runes, i)).Any())
        {
            return messages.Invisible;
        }

        return trimmed.Length > maxLength ? messages.TooLong : null;
    }

    // U+2028 and U+2029 separate lines but are not control characters.
    private static bool IsLineBreakOrTab(Rune rune) =>
        rune.Value is '\t' or '\n' or '\v' or '\f' or '\r' or 0x85 or 0x2028 or 0x2029;

    // Format characters (zero width space, soft hyphen) and marks have no width of their own.
    private static bool IsInvisible(Rune rune) =>
        Rune.GetUnicodeCategory(rune) is UnicodeCategory.Control or UnicodeCategory.Format
            or UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark;

    private static bool IsForbidden(List<Rune> runes, int index)
    {
        var category = Rune.GetUnicodeCategory(runes[index]);
        if (category == UnicodeCategory.Control)
        {
            return true;
        }

        return category == UnicodeCategory.Format && !IsPartOfEmoji(runes, index);
    }

    // Some emoji are built with format characters: a joiner between two symbols (a family), and
    // tag characters after a black flag (the flag of a region).
    private static bool IsPartOfEmoji(List<Rune> runes, int index)
    {
        if (runes[index].Value == ZeroWidthJoiner)
        {
            return index > 0 && index < runes.Count - 1
                && (IsSymbol(runes[index - 1]) || runes[index - 1].Value == EmojiPresentation)
                && IsSymbol(runes[index + 1]);
        }

        if (!IsTag(runes[index]))
        {
            return false;
        }

        var start = index;
        while (start > 0 && IsTag(runes[start - 1]))
        {
            start--;
        }

        return start > 0 && runes[start - 1].Value == BlackFlag;
    }

    // Modifier symbols include the skin tones.
    private static bool IsSymbol(Rune rune) =>
        Rune.GetUnicodeCategory(rune) is UnicodeCategory.OtherSymbol or UnicodeCategory.ModifierSymbol;

    private static bool IsTag(Rune rune) => rune.Value is >= 0xE0020 and <= 0xE007F;
}
