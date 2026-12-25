using System.Globalization;
using System.Text;

using CsvHelper;
using CsvHelper.Configuration;

using ExpenseTracker.ApiTests.Groups;

using Microsoft.Playwright;

namespace ExpenseTracker.ApiTests.Export;

/// <summary>
/// The export of expenses to a CSV file (US-CSV-01, docs/test-cases/09-export.md). Format tests compare the exact
/// text of a record; content tests read the file with CsvHelper, a parser that is not the code that wrote it.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.All)]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class ExportApiTests : GroupApiTestBase
{
    private const string Header =
        "Date;Amount;Currency;Category;Payment method;Account;Card;Merchant;Description;Note;Group";

    // TC-CSV-001.
    [Test]
    public async Task The_export_is_a_file_named_by_today_with_a_header_and_a_row_per_expense()
    {
        var account = await AddOkAsync(Me, Bank("UC", UcDomestic));
        var food = await CategoryIdAsync(Me, "Food");
        await AddExpenseOkAsync(Me, Body(food, 10m, date: November(1), accountId: account));
        await AddExpenseOkAsync(Me, Body(food, 20m, date: November(2)));

        var before = Today();
        var response = await ExportAsync(Me);
        var after = Today();

        Assert.That(response.Status, Is.EqualTo(200));
        Assert.That(response.Headers["content-type"], Is.EqualTo("text/csv; charset=utf-8"));
        Assert.That(
            response.Headers["content-disposition"],
            Does.StartWith($"attachment; filename=expenses-{before}.csv")
                .Or.StartWith($"attachment; filename=expenses-{after}.csv"));
        var records = await RecordsAsync(response);
        Assert.That(string.Join(';', records[0]), Is.EqualTo(Header));
        Assert.That(records.Skip(1).Select(r => r.Length), Is.EqualTo(new[] { 11, 11 }));
        var text = await TextAsync(response);
        Assert.That(text, Does.Not.Contain(UcDomestic).And.Not.Contain(UcIban));
    }

    // TC-CSV-002.
    [Test]
    public async Task The_file_has_all_matching_expenses_of_all_pages_in_the_order_of_the_list()
    {
        for (var i = 1; i <= 21; i++)
        {
            // Amounts in another order than the dates, so the sorting by amount is visible.
            await SpendAsync(Me, (i * 7 % 22) + 1, date: November(i), merchant: "Bingo");
        }

        await SpendAsync(Me, 500m, date: November(5), category: "Fuel", merchant: "Pump");
        await SpendAsync(Me, 600m, date: November(6), category: "Fuel", merchant: "Pump");
        await SpendAsync(Me, 700m, date: "2026-10-05T12:00", merchant: "Bingo");
        var food = await CategoryIdAsync(Me, "Food");
        var filter = $"from=2026-11-01&to=2026-11-30&categoryId={food}&search=bingo&sort=amount&direction=asc";

        var rows = await RowsAsync(Me, filter);

        var listed = new List<ListedExpense>();
        listed.AddRange((await ReadListAsync(await ListAsync(Me, filter + "&page=1"))).Items);
        listed.AddRange((await ReadListAsync(await ListAsync(Me, filter + "&page=2"))).Items);
        Assert.That(listed, Has.Count.EqualTo(21), "setup: the filtered list has two pages");
        Assert.That(
            rows.Select(r => r[1]),
            Is.EqualTo(listed.Select(e => e.Amount.ToString("0.00", CultureInfo.InvariantCulture).Replace('.', ','))));
        Assert.That(rows.Select(r => r[3]).Distinct(), Is.EqualTo(new[] { "Food" }));

        var all = await RowsAsync(Me);
        Assert.That(all, Has.Count.EqualTo(24));
        Assert.That(all.Select(r => r[0]), Is.Ordered.Descending);
    }

    // TC-CSV-003, pairwise of the payment method with the other values of a row.
    [Test]
    public async Task A_row_is_written_with_the_texts_of_the_page()
    {
        var account = await AddOkAsync(Me, Bank("UC", UcDomestic));
        var card = await AddCardOkAsync(Me, account, Card("Visa", "4821"));
        var food = await CategoryIdAsync(Me, "Food");
        var first = await AddExpenseOkAsync(Me, Body(
            food, 35.58m, date: "2026-11-11T14:05", paymentMethod: "MobileWallet", accountId: account, cardId: card,
            merchant: "Bingo", description: "Weekly", note: "Paid"));
        await PutInOkAsync(Me, await AddGroupOkAsync(Me, "Basket"), first);
        var others = new[] { "Cash", "Card", "OnlineAccount", "BankTransfer", "Other" };
        for (var i = 0; i < others.Length; i++)
        {
            var currency = others[i] == "BankTransfer" ? "EUR" : "BAM";
            await AddExpenseOkAsync(
                Me, Body(food, 1m, currency, November(5 - i), others[i]));
        }

        var response = await ExportAsync(Me);

        var lines = (await TextAsync(response)).Split("\r\n");
        Assert.That(lines, Is.EqualTo(new[]
        {
            Header,
            "2026-11-11 14:05;35,58;BAM;Food;Mobile wallet;UC;Visa ****4821;Bingo;Weekly;Paid;Basket",
            "2026-11-05 12:00;1,00;BAM;Food;Cash;;;;;;",
            "2026-11-04 12:00;1,00;BAM;Food;Card;;;;;;",
            "2026-11-03 12:00;1,00;BAM;Food;Online account;;;;;;",
            "2026-11-02 12:00;1,00;EUR;Food;Bank transfer;;;;;;",
            "2026-11-01 12:00;1,00;BAM;Food;Other;;;;;;",
            "",
        }));
    }

    // TC-CSV-003: summer time (+02:00) through the whole way, from the request to the file. 02:30 on 25 October
    // happens twice.
    [TestCase("2026-07-15T14:05", "2026-07-15 14:05")]
    [TestCase("2026-10-25T02:30", "2026-10-25 02:30")]
    public async Task A_date_in_summer_time_is_written_as_the_local_time(string entered, string written)
    {
        await SpendAsync(Me, 5m, date: entered);

        var rows = await RowsAsync(Me);

        Assert.That(rows.Select(r => r[0]), Is.EqualTo(new[] { written }));
    }

    // TC-CSV-004, boundary values.
    [Test]
    public async Task Amounts_have_two_decimals_and_no_thousands_separator()
    {
        var amounts = new[] { 0.01m, 5m, 10.5m, 999.99m, 1000m, 999999.99m };
        foreach (var amount in amounts)
        {
            await SpendAsync(Me, amount);
        }

        var rows = await RowsAsync(Me, "sort=amount&direction=asc");

        Assert.That(
            rows.Select(r => r[1]),
            Is.EqualTo(new[] { "0,01", "5,00", "10,50", "999,99", "1000,00", "999999,99" }));
    }

    // TC-CSV-005.
    [Test]
    public async Task Local_letters_are_written_in_utf8_after_one_bom()
    {
        var created = await Me.Api.PostAsync("/api/categories", new() { DataObject = new { name = "Kućni računi" } });
        Assert.That(created.Status, Is.EqualTo(201), await created.TextAsync());
        await AddExpenseOkAsync(
            Me, Body(await IdAsync(created), description: "Čišćenje, đubrivo, žito, šećer"));

        var response = await ExportAsync(Me);

        var bytes = await response.BodyAsync();
        Assert.That(bytes.Take(3), Is.EqualTo(new byte[] { 0xEF, 0xBB, 0xBF }));
        Assert.That(bytes.Skip(3).Take(3), Is.Not.EqualTo(new byte[] { 0xEF, 0xBB, 0xBF }));
        var row = (await RecordsAsync(response))[1];
        Assert.That((row[3], row[8]), Is.EqualTo(("Kućni računi", "Čišćenje, đubrivo, žito, šećer")));
    }

    // TC-CSV-006.
    [Test]
    public async Task Texts_with_separators_quotes_and_line_breaks_are_read_back_as_entered()
    {
        var notes = new[] { "a;b", "say \"hi\"", "first\nsecond", "\";\"", "a,b", "O'Brien", "plain" };
        var food = await CategoryIdAsync(Me, "Food");
        for (var i = 0; i < notes.Length; i++)
        {
            await AddExpenseOkAsync(Me, Body(food, date: November(i + 1), note: notes[i]));
        }

        var response = await ExportAsync(Me, "direction=asc");

        var records = await RecordsAsync(response);
        Assert.That(records.Select(r => r.Length), Is.All.EqualTo(11));
        Assert.That(records.Skip(1).Select(r => r[9]), Is.EqualTo(notes));
        var text = await TextAsync(response);
        Assert.That(text, Does.Contain(";\"a;b\";\r\n").And.Contain(";\"say \"\"hi\"\"\";\r\n"));
        Assert.That(text, Does.Contain(";a,b;\r\n").And.Contain(";O'Brien;\r\n").And.Contain(";plain;\r\n"));
        Assert.That(text, Does.EndWith("\r\n"));
    }

    // TC-CSV-007, error guessing: CSV injection in every text column.
    [Test]
    public async Task A_text_of_any_column_never_runs_as_a_formula()
    {
        var created = await Me.Api.PostAsync("/api/categories", new() { DataObject = new { name = "@home" } });
        Assert.That(created.Status, Is.EqualTo(201), await created.TextAsync());
        var category = await IdAsync(created);
        var account = await AddOkAsync(Me, Bank("=A1", UcDomestic));
        var card = await AddCardOkAsync(Me, account, Card("+Visa", "4821"));
        var first = await AddExpenseOkAsync(Me, Body(
            category, 5m, date: November(3), accountId: account, cardId: card,
            merchant: "=1+1", description: "+387 65", note: "-5"));
        await PutInOkAsync(Me, await AddGroupOkAsync(Me, "-x"), first);
        await AddExpenseOkAsync(Me, Body(category, 5m, date: November(2), note: "=1;2"));
        await AddExpenseOkAsync(Me, Body(category, 5m, date: November(1), merchant: "a=1", note: "1-1"));

        var response = await ExportAsync(Me);

        var lines = (await TextAsync(response)).Split("\r\n");
        Assert.That(lines[1], Is.EqualTo(
            "2026-11-03 12:00;5,00;BAM;'@home;Card;'=A1;'+Visa ****4821;'=1+1;'+387 65;'-5;'-x"));
        Assert.That(lines[2], Is.EqualTo("2026-11-02 12:00;5,00;BAM;'@home;Card;;;;;\"'=1;2\";"));
        Assert.That(lines[3], Is.EqualTo("2026-11-01 12:00;5,00;BAM;'@home;Card;;;a=1;;1-1;"));
    }

    // TC-CSV-008, boundary values: none and one.
    [Test]
    public async Task Without_matching_expenses_the_file_has_only_the_header_row()
    {
        var newUser = await NewUserAsync();
        await SpendAsync(Me, 10m, merchant: "Bingo");

        foreach (var response in new[] { await ExportAsync(Me, "search=nothing"), await ExportAsync(newUser) })
        {
            Assert.That(response.Status, Is.EqualTo(200));
            Assert.That(await TextAsync(response), Is.EqualTo(Header + "\r\n"));
        }

        Assert.That(await RowsAsync(Me, "search=bingo"), Has.Count.EqualTo(1));
    }

    // TC-CSV-009.
    [Test]
    public async Task Expenses_of_another_user_are_not_exported()
    {
        var other = await NewUserAsync();
        await AddExpenseOkAsync(Me, Body(
            await CategoryIdAsync(Me, "Food"), date: November(1), merchant: "Bingo", note: "mine"));
        var otherFood = await CategoryIdAsync(other, "Food");
        await AddExpenseOkAsync(other, Body(otherFood, date: November(1), merchant: "Bingo", note: "theirs"));
        const string Filter = "from=2026-11-01&to=2026-11-30&search=bingo";

        Assert.That((await RowsAsync(Me, Filter)).Select(r => r[9]), Is.EqualTo(new[] { "mine" }));
        Assert.That((await RowsAsync(other, Filter)).Select(r => r[9]), Is.EqualTo(new[] { "theirs" }));
        Assert.That(await RowsAsync(Me, $"categoryId={otherFood}"), Is.Empty);
    }

    // TC-CSV-011.
    [Test]
    public async Task An_expense_with_only_the_required_fields_has_empty_columns()
    {
        await SpendAsync(Me, 5m, date: "2026-11-01T08:00");

        var lines = (await TextAsync(await ExportAsync(Me))).Split("\r\n");

        Assert.That(lines[1], Is.EqualTo("2026-11-01 08:00;5,00;BAM;Food;Cash;;;;;;"));
    }

    // TC-CSV-015, equivalence partitions: the messages of the expense list (US-EXP-04/AC19).
    [TestCase("from=2026-11-30&to=2026-11-01", "period", "The start of the period cannot be after its end.")]
    [TestCase("minAmount=20&maxAmount=10", "amount", "The minimum amount cannot be greater than the maximum amount.")]
    [TestCase("sort=name", "sort", "Sort must be date or amount.")]
    [TestCase("direction=up", "direction", "Direction must be asc or desc.")]
    [TestCase("paymentMethod=Cheque", "paymentMethod", "Payment method is not valid.")]
    public async Task A_filter_that_is_not_valid_gives_the_message_of_the_list_and_no_file(
        string query, string field, string message) => await AssertNoFileAsync(query, field, message);

    // TC-CSV-015, boundary value: one character too many.
    [Test]
    public async Task A_search_of_101_characters_gives_no_file() =>
        await AssertNoFileAsync(
            "search=" + new string('a', 101), "search", "Search can have at most 100 characters.");

    // TC-CSV-015, controls: the page and noGroup change nothing.
    [Test]
    public async Task The_page_and_noGroup_are_not_filters_of_the_export()
    {
        var grouped = await SpendAsync(Me, 10m, date: November(2), merchant: "Bingo");
        await SpendAsync(Me, 20m, date: November(1), merchant: "Bingo");
        await PutInOkAsync(Me, await AddGroupOkAsync(Me, "Basket"), grouped);

        var file = await TextAsync(await ExportAsync(Me, "search=bingo"));

        Assert.That(file, Does.Contain(";Bingo;;;Basket\r\n"), "the grouped expense is in the file, with its group");
        Assert.That(file.Split("\r\n"), Has.Length.EqualTo(4), "header, two records, end");
        Assert.That(await TextAsync(await ExportAsync(Me, "search=bingo&page=99")), Is.EqualTo(file));
        Assert.That(await TextAsync(await ExportAsync(Me, "search=bingo&page=0&pageSize=7")), Is.EqualTo(file));
        Assert.That(await TextAsync(await ExportAsync(Me, "search=bingo&noGroup=true")), Is.EqualTo(file));
    }

    private async Task AssertNoFileAsync(string query, string field, string message)
    {
        var response = await ExportAsync(Me, query);

        await AssertRejectedAsync(response, field, message);
        Assert.That(response.Headers["content-type"], Does.StartWith("application/problem+json"));
        Assert.That(response.Headers, Does.Not.ContainKey("content-disposition"));
    }

    private static Task<IAPIResponse> ExportAsync(TestUser user, string query = "") =>
        user.Api.GetAsync("/api/expenses/export" + (query.Length == 0 ? string.Empty : "?" + query));

    /// <summary>Today in the user's time zone, computed here and not by the code under test.</summary>
    private static string Today() =>
        TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("Europe/Sarajevo"))
            .ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>The text of the file, without the BOM.</summary>
    private static async Task<string> TextAsync(IAPIResponse response)
    {
        Assert.That(response.Status, Is.EqualTo(200), await response.TextAsync());

        return Encoding.UTF8.GetString(await response.BodyAsync()).TrimStart('\uFEFF');
    }

    /// <summary>All records of the file, the header row first.</summary>
    private static async Task<List<string[]>> RecordsAsync(IAPIResponse response)
    {
        var configuration = new CsvConfiguration(CultureInfo.InvariantCulture) { Delimiter = ";" };
        using var parser = new CsvParser(new StringReader(await TextAsync(response)), configuration);

        var records = new List<string[]>();
        while (await parser.ReadAsync())
        {
            records.Add(parser.Record!);
        }

        return records;
    }

    /// <summary>The records of the expenses, without the header row.</summary>
    private static async Task<List<string[]>> RowsAsync(TestUser user, string query = "") =>
        [.. (await RecordsAsync(await ExportAsync(user, query))).Skip(1)];
}
