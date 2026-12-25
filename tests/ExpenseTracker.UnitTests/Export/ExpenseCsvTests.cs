using ExpenseTracker.Core.Expenses;
using ExpenseTracker.Core.Export;

namespace ExpenseTracker.UnitTests.Export;

/// <summary>The format of the exported file (US-CSV-01). Expected texts are written here as the story says.</summary>
public sealed class ExpenseCsvTests
{
    private const string Header =
        "Date;Amount;Currency;Category;Payment method;Account;Card;Merchant;Description;Note;Group\r\n";

    private static readonly ExpenseCsvRow Full = new(
        new DateTimeOffset(2026, 11, 11, 14, 5, 0, TimeSpan.FromHours(1)),
        35.58m, "BAM", "Food", PaymentMethod.MobileWallet, "UC", "Visa", "4821", "Bingo", "Weekly", "Paid", "Basket");

    private static readonly ExpenseCsvRow Plain = new(
        new DateTimeOffset(2026, 11, 1, 8, 0, 0, TimeSpan.FromHours(1)),
        5m, "BAM", "Food", PaymentMethod.Cash, null, null, null, "", "", "", null);

    private static string Record(ExpenseCsvRow row) => ExpenseCsv.Write([row])[Header.Length..];

    /// <summary>A record of <see cref="Plain"/> with this note; the note is the tenth of the 11 columns.</summary>
    private static string WithNote(string written) => $"2026-11-01 08:00;5,00;BAM;Food;Cash;;;;;{written};\r\n";

    // TC-CSV-008: without expenses only the header row is written.
    [Fact]
    public void Without_expenses_the_file_is_the_header_row() => Assert.Equal(Header, ExpenseCsv.Write([]));

    // TC-CSV-003.
    [Fact]
    public void A_row_has_every_value_in_its_column() =>
        Assert.Equal(
            "2026-11-11 14:05;35,58;BAM;Food;Mobile wallet;UC;Visa ****4821;Bingo;Weekly;Paid;Basket\r\n",
            Record(Full));

    // TC-CSV-003, boundary values of the offset: the local date and time are written, in summer time too, and in
    // both passes of the hour that happens twice. Neither the UTC time nor the winter offset gives these texts.
    [Theory]
    [InlineData(7, 15, 14, 5, 2, "2026-07-15 14:05")]
    [InlineData(10, 25, 2, 30, 2, "2026-10-25 02:30")]
    [InlineData(10, 25, 2, 30, 1, "2026-10-25 02:30")]
    public void The_local_time_is_written_whatever_the_offset(
        int month, int day, int hour, int minute, int offsetHours, string text)
    {
        var date = new DateTimeOffset(2026, month, day, hour, minute, 0, TimeSpan.FromHours(offsetHours));

        Assert.Equal(text, Record(Plain with { Date = date }).Split(';')[0]);
    }

    // TC-CSV-003: the text of each payment method, as on the page.
    [Theory]
    [InlineData(PaymentMethod.Cash, "Cash")]
    [InlineData(PaymentMethod.Card, "Card")]
    [InlineData(PaymentMethod.MobileWallet, "Mobile wallet")]
    [InlineData(PaymentMethod.OnlineAccount, "Online account")]
    [InlineData(PaymentMethod.BankTransfer, "Bank transfer")]
    [InlineData(PaymentMethod.Other, "Other")]
    public void A_payment_method_is_written_as_on_the_page(PaymentMethod method, string text) =>
        Assert.Equal(text, Record(Plain with { PaymentMethod = method }).Split(';')[4]);

    // TC-CSV-004, boundary values.
    [Theory]
    [InlineData("0.01", "0,01")]
    [InlineData("5", "5,00")]
    [InlineData("10.5", "10,50")]
    [InlineData("999.99", "999,99")]
    [InlineData("1000", "1000,00")]
    [InlineData("999999.99", "999999,99")]
    public void An_amount_has_two_decimals_and_no_thousands_separator(string amount, string text)
    {
        var row = Plain with { Amount = decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture) };

        Assert.Equal(text, Record(row).Split(';')[1]);
    }

    // TC-CSV-006: separators, quotation marks and line breaks stay in one column.
    [Theory]
    [InlineData("a;b", "\"a;b\"")]
    [InlineData("say \"hi\"", "\"say \"\"hi\"\"\"")]
    [InlineData("first\r\nsecond", "\"first\r\nsecond\"")]
    [InlineData("first\nsecond", "\"first\nsecond\"")]
    [InlineData("first\rsecond", "\"first\rsecond\"")]
    [InlineData("\";\"", "\"\"\";\"\"\"")]
    [InlineData("a,b", "a,b")]
    [InlineData("O'Brien", "O'Brien")]
    [InlineData("plain", "plain")]
    public void A_text_is_quoted_only_when_it_has_to_be(string note, string written) =>
        Assert.Equal(WithNote(written), Record(Plain with { Note = note }));

    // TC-CSV-007, equivalence partitions: every start of a formula, and texts that only contain one.
    [Theory]
    [InlineData("=1+1", "'=1+1")]
    [InlineData("+387 65", "'+387 65")]
    [InlineData("-5", "'-5")]
    [InlineData("@home", "'@home")]
    [InlineData("\tindented", "'\tindented")]
    [InlineData("\nsecond line", "\"'\nsecond line\"")]
    [InlineData("\r\nsecond line", "\"'\r\nsecond line\"")]
    [InlineData("=1;2", "\"'=1;2\"")]
    [InlineData("a=1", "a=1")]
    [InlineData("1-1", "1-1")]
    public void A_text_that_would_run_as_a_formula_starts_with_an_apostrophe(string note, string written) =>
        Assert.Equal(WithNote(written), Record(Plain with { Note = note }));

    // TC-CSV-007: the rule applies to every text column; the amount stays a number.
    [Fact]
    public void Every_text_column_is_protected_and_the_amount_is_not_changed()
    {
        var row = new ExpenseCsvRow(
            Plain.Date, 5m, "=X", "@home", PaymentMethod.Card, "=A1", "+Visa", "4821", "=1+1", "+387 65", "-5", "-x");

        Assert.Equal(
            "2026-11-01 08:00;5,00;'=X;'@home;Card;'=A1;'+Visa ****4821;'=1+1;'+387 65;'-5;'-x\r\n", Record(row));
    }

    // TC-CSV-011.
    [Fact]
    public void Empty_values_leave_their_columns_empty() =>
        Assert.Equal("2026-11-01 08:00;5,00;BAM;Food;Cash;;;;;;\r\n", Record(Plain));

    // TC-CSV-005: UTF-8 with one BOM at the start.
    [Fact]
    public void The_file_is_utf8_with_one_bom()
    {
        const string Letters = "Čišćenje, đubrivo, žito, šećer";

        var bytes = ExpenseCsv.ToBytes([Plain with { Description = Letters }]);

        Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF, (byte)'D' }, bytes[..4]);
        Assert.Contains(Letters, System.Text.Encoding.UTF8.GetString(bytes[3..]));
    }

    [Fact]
    public void The_file_name_has_the_given_date() =>
        Assert.Equal("expenses-2026-01-05.csv", ExpenseCsv.FileName(new DateOnly(2026, 1, 5)));
}
