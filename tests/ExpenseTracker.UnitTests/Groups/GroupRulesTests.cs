using ExpenseTracker.Core.Expenses;
using ExpenseTracker.Core.Groups;

namespace ExpenseTracker.UnitTests.Groups;

public sealed class GroupRulesTests
{
    // Copied from US-GRP-01/AC3, AC5, AC9, AC10 and AC18.
    private const string NameRequiredMessage = "Name is required.";
    private const string NameTooLongMessage = "Name can have at most 50 characters.";
    private const string LineBreakMessage = "Name cannot contain line breaks or tabs.";
    private const string InvisibleMessage = "Name cannot contain invisible characters.";
    private const string NoteTooLongMessage = "Note can have at most 1000 characters.";
    private const string PeriodMessage = "The start of the period cannot be after its end.";
    private const string DateNotValidMessage = "Date is not valid.";

    private const string Fifty = "12345678901234567890123456789012345678901234567890";

    // TC-GRP-002, boundary value analysis: 1, 50, and 50 with spaces around it.
    [Theory]
    [InlineData("a")]
    [InlineData(Fifty)]
    [InlineData("  " + Fifty + "  ")]
    [InlineData("Put u Mostar, čaršija")]
    public void Name_within_the_limits_is_accepted(string name)
    {
        Assert.Null(GroupRules.ValidateName(name));
    }

    // TC-GRP-002, equivalence partitioning.
    [Theory]
    [InlineData(null, NameRequiredMessage)]
    [InlineData("", NameRequiredMessage)]
    [InlineData("   ", NameRequiredMessage)]
    [InlineData(Fifty + "1", NameTooLongMessage)]
    [InlineData("A\tB", LineBreakMessage)]
    [InlineData("A\nB", LineBreakMessage)]
    [InlineData("A\u200BB", InvisibleMessage)]
    public void Name_that_breaks_a_rule_is_rejected(string? name, string message)
    {
        Assert.Equal(message, GroupRules.ValidateName(name));
    }

    // TC-GRP-003, equivalence partitioning.
    [Theory]
    [InlineData("Basket", " basket ")]
    [InlineData("Čišćenje", "ciscenje")]
    public void Names_that_differ_only_in_case_diacritics_and_spaces_are_duplicates(string existing, string entered)
    {
        Assert.Equal(GroupRules.NormalizeName(existing), GroupRules.NormalizeName(entered));
    }

    // TC-GRP-003, control.
    [Fact]
    public void Different_names_are_not_duplicates()
    {
        Assert.NotEqual(GroupRules.NormalizeName("Basket"), GroupRules.NormalizeName("Basket 2"));
    }

    // TC-GRP-004, boundary value analysis: the note follows the note of an expense.
    [Theory]
    [InlineData(1000, null)]
    [InlineData(1001, NoteTooLongMessage)]
    public void Note_can_have_1000_characters(int length, string? message)
    {
        Assert.Equal(message, ExpenseTextRules.ValidateNote(new string('a', length)));
    }

    // TC-GRP-004, boundary value analysis: one day, two days, the end before the start, one open side.
    [Theory]
    [InlineData("2026-11-01", "2026-11-01", null)]
    [InlineData("2026-11-01", "2026-11-02", null)]
    [InlineData("2026-11-02", "2026-11-01", PeriodMessage)]
    [InlineData("2026-11-01", "", null)]
    [InlineData("", "2026-11-02", null)]
    [InlineData(null, null, null)]
    public void Period_cannot_end_before_it_starts(string? from, string? to, string? message)
    {
        Assert.Equal(message, GroupRules.ValidatePeriod(GroupRules.ParseDate(from).Date, GroupRules.ParseDate(to).Date));
    }

    // TC-GRP-004.
    [Theory]
    [InlineData("2026-02-30")]
    [InlineData("abc")]
    [InlineData("01.11.2026")]
    [InlineData("2026-11-01T10:00")]
    public void Text_that_is_not_a_date_is_rejected(string text)
    {
        var result = GroupRules.ParseDate(text);

        Assert.Equal(DateNotValidMessage, result.Error);
        Assert.Null(result.Date);
    }

    // TC-GRP-004, control.
    [Fact]
    public void Date_is_read_as_written()
    {
        var result = GroupRules.ParseDate(" 2028-02-29 ");

        Assert.Null(result.Error);
        Assert.Equal(new DateOnly(2028, 2, 29), result.Date);
    }
}
