using System.Globalization;
using System.Text;

namespace ExpenseTracker.Core.Text;

/// <summary>
/// The one form in which texts typed by the user are compared: category names (US-CAT-02/AC2),
/// account names (US-ACC-01/AC14) and, later, the expense search (US-EXP-04/AC10).
/// The text itself is always stored and shown as entered.
/// </summary>
public static class TextNormalizer
{
    /// <summary>
    /// Without surrounding spaces, case and diacritics. <c>đ</c> and <c>dj</c> both become <c>d</c>,
    /// because people often type without diacritics.
    /// </summary>
    public static string Normalize(string text) =>
        RemoveDiacritics(text).Replace("dj", "d", StringComparison.Ordinal);

    /// <summary>
    /// Without surrounding spaces, case and diacritics (<c>đ</c> becomes <c>d</c>), but with
    /// <c>dj</c> kept. Used for sorting, where "Djak" must not be placed as "Dak".
    /// </summary>
    public static string RemoveDiacritics(string text)
    {
        // "đ" has no decomposition into "d" and a mark, so it is replaced by hand.
        var decomposed = text.Trim()
            .ToLowerInvariant()
            .Replace('đ', 'd')
            .Normalize(NormalizationForm.FormD);

        var result = new StringBuilder(decomposed.Length);
        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            {
                result.Append(character);
            }
        }

        return result.ToString().Normalize(NormalizationForm.FormC);
    }
}
