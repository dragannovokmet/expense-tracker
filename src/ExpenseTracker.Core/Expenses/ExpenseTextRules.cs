namespace ExpenseTracker.Core.Expenses;

/// <summary>
/// Merchant, description and note (US-EXP-01/AC12), and the messages of the other fields the API
/// checks (AC22, AC23). These texts may contain any characters; only the length is limited. The
/// length is in UTF-16 code units, as the database column and the browser count it.
/// </summary>
public static class ExpenseTextRules
{
    public const int MerchantMaxLength = 100;
    public const int DescriptionMaxLength = 100;
    public const int NoteMaxLength = 1000;

    public static readonly string MerchantTooLongMessage = $"Merchant can have at most {MerchantMaxLength} characters.";
    public static readonly string DescriptionTooLongMessage =
        $"Description can have at most {DescriptionMaxLength} characters.";
    public static readonly string NoteTooLongMessage = $"Note can have at most {NoteMaxLength} characters.";

    public const string CategoryArchivedMessage = "This category is archived.";
    public const string AccountArchivedMessage = "This account is archived.";
    public const string CardArchivedMessage = "This card is archived.";

    /// <summary>For example "Payment method is required.".</summary>
    public static string RequiredMessage(string field) => $"{field} is required.";

    /// <summary>Spaces around the text are removed; a text of only spaces is empty.</summary>
    public static string Clean(string? text) => text?.Trim() ?? string.Empty;

    public static string? ValidateMerchant(string? merchant) =>
        Clean(merchant).Length > MerchantMaxLength ? MerchantTooLongMessage : null;

    public static string? ValidateDescription(string? description) =>
        Clean(description).Length > DescriptionMaxLength ? DescriptionTooLongMessage : null;

    public static string? ValidateNote(string? note) =>
        Clean(note).Length > NoteMaxLength ? NoteTooLongMessage : null;
}
