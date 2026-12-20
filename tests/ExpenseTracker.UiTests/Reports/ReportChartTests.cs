using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Reports;

/// <summary>US-REP-03: the chart of the categories, and the table that says the same in words.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class ReportChartTests : ReportsUiTestBase
{
    [SetUp]
    public Task SetClock() => SetLocalNowAsync(2026, 11, 18);

    // TC-REP-026 (UI part): the length, color and order of the bars; each currency is scaled to its own largest amount.
    [Test]
    [Property("TestCase", "TC-REP-026")]
    public async Task Bars_have_the_right_length_color_and_order_in_every_currency()
    {
        var (food, fuel, bills, travel) = (await CategoryAsync("Food"), await CategoryAsync("Fuel"),
            await CategoryAsync("Bills"), await CategoryAsync("Travel"));
        await Expenses.AddAsync(200m, food, date: "2026-11-10T12:00");
        await Expenses.AddAsync(100m, fuel, date: "2026-11-11T12:00");
        await Expenses.AddAsync(0.01m, bills, date: "2026-11-12T12:00");
        await Expenses.AddAsync(5m, travel, "EUR", "2026-11-13T12:00");

        await Reports.GotoAsync();

        Assert.That(await Reports.Sections.CountAsync(), Is.EqualTo(2), "one chart per currency");
        // The full length is the largest amount of the currency; the smallest bar is 2% of it (its real share is 0.005%).
        Assert.That(await BarsAsync("BAM"), Is.EqualTo(new[]
        {
            ("Food", "100", "#2E7D32"), ("Fuel", "50", "#E65100"), ("Bills", "2", "#1565C0"),
        }));
        Assert.That(await BarsAsync("EUR"), Is.EqualTo(new[] { ("Travel", "100", "#00796B") }));
    }

    private async Task<(string? Category, string? Length, string? Fill)[]> BarsAsync(string currency)
    {
        var bars = await Reports.Bars(currency).AllAsync();
        var result = new List<(string?, string?, string?)>();
        foreach (var bar in bars)
        {
            result.Add((await bar.GetAttributeAsync("data-category"), await bar.GetAttributeAsync("data-length"), await bar.GetAttributeAsync("fill")));
        }

        return [.. result];
    }

    // TC-REP-027, error guessing: two categories of one color are told apart by the text next to the bars,
    // also when the system colors replace the colors of the page.
    [Test]
    [Property("TestCase", "TC-REP-027")]
    public async Task Categories_of_the_same_color_are_told_apart_by_their_names_and_amounts()
    {
        var food = await CategoryAsync("Food");
        var snacks = await Categories.AddAsync("Snacks", "#2E7D32");
        await Expenses.AddAsync(30m, food, date: "2026-11-10T12:00");
        await Expenses.AddAsync(20m, snacks, date: "2026-11-11T12:00");
        await Reports.GotoAsync();

        await Expect(Reports.Bars("BAM").First).ToHaveAttributeAsync("fill", "#2E7D32");
        await Expect(Reports.Bars("BAM").Last).ToHaveAttributeAsync("fill", "#2E7D32");
        await Expect(Reports.ChartNames("BAM")).ToHaveTextAsync(["Food", "Snacks"]);
        await Expect(Reports.ChartAmounts("BAM")).ToHaveTextAsync(["KM 30.00", "KM 20.00"]);

        // Control: in forced colors mode the colors of the bars are gone, the names and amounts are still there.
        await Page.EmulateMediaAsync(new() { ForcedColors = ForcedColors.Active });
        await Expect(Reports.ChartNames("BAM").First).ToBeVisibleAsync();
        await Expect(Reports.ChartNames("BAM")).ToHaveTextAsync(["Food", "Snacks"]);
        await Expect(Reports.ChartAmounts("BAM")).ToHaveTextAsync(["KM 30.00", "KM 20.00"]);
    }

    // TC-REP-028: the same names and amounts are available as a table; the chart is hidden from a screen reader.
    [Test]
    [Property("TestCase", "TC-REP-028")]
    public async Task The_data_of_the_chart_is_available_as_a_table_and_the_chart_is_not_read()
    {
        var (food, fuel, bills) = (await CategoryAsync("Food"), await CategoryAsync("Fuel"), await CategoryAsync("Bills"));
        await Expenses.AddAsync(200m, food, date: "2026-11-10T12:00");
        await Expenses.AddAsync(100m, fuel, date: "2026-11-11T12:00");
        await Expenses.AddAsync(0.01m, bills, date: "2026-11-12T12:00");
        await Reports.GotoAsync();

        var table = Reports.CategoryTable("KM");
        await Expect(table).ToBeVisibleAsync();
        await Expect(table.GetByRole(AriaRole.Columnheader)).ToHaveTextAsync(["Category", "Amount", "Expenses", "Share"]);
        await Expect(table.GetByRole(AriaRole.Row)).ToHaveCountAsync(4); // header + 3 categories
        await Expect(table.GetByTestId("category-name")).ToHaveTextAsync([new System.Text.RegularExpressions.Regex("Food"),
            new System.Text.RegularExpressions.Regex("Fuel"), new System.Text.RegularExpressions.Regex("Bills")]);
        await Expect(table.GetByTestId("category-amount")).ToHaveTextAsync(["KM 200.00", "KM 100.00", "KM 0.01"]);

        // The chart says the same in the same order, and is hidden from the accessibility tree.
        await Expect(Reports.ChartAmounts("BAM")).ToHaveTextAsync(["KM 200.00", "KM 100.00", "KM 0.01"]);
        await Expect(Reports.Chart("BAM")).ToHaveAttributeAsync("aria-hidden", "true");
        await Expect(Reports.Section("BAM").GetByRole(AriaRole.Img)).ToHaveCountAsync(0);
    }
}
