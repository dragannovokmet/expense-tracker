using System.Globalization;

using ExpenseTracker.Core.Dashboard;

namespace ExpenseTracker.UnitTests.Dashboard;

/// <summary>The table of the split (TC-DSH-019), with the same row numbers.</summary>
public sealed class SpendingSplitTests
{
    private sealed record Category(string Name, decimal Spent);

    private static decimal M(string text) => decimal.Parse(text, CultureInfo.InvariantCulture);

    // "Food 400.00, Bills 150.00" as categories.
    private static IEnumerable<Category> Categories(string text) =>
        text.Split(", ", StringSplitOptions.RemoveEmptyEntries)
            .Select(entry => entry.Split(' '))
            .Select(parts => new Category(parts[0], M(parts[1])));

    private static string Text(SpendingSplit<Category> split)
    {
        var lines = split.Largest.Select(part => Line(part.Category.Name, part.Amount, part.Share));
        if (split.Rest is { } rest)
        {
            lines = lines.Append(Line($"All others ({rest.Count})", rest.Amount, rest.Share));
        }

        return string.Join(", ", lines);

        static string Line(string name, decimal amount, string share) =>
            string.Create(CultureInfo.InvariantCulture, $"{name} {amount:0.00} {share}");
    }

    // Boundary values: five, six and seven categories. Equivalence partitions: equal amounts, "Other" among the largest,
    // equal amounts with "Other", a share under 0.05%, nothing spent.
    [Theory]
    [InlineData( // 1
        "Food 10.00, Bills 10.00, Fuel 10.00",
        "Bills 10.00 33.3%, Food 10.00 33.3%, Fuel 10.00 33.3%")]
    [InlineData( // 2
        "Food 400.00, Housing 300.00, Bills 150.00, Fuel 100.00, Health 50.00",
        "Food 400.00 40.0%, Housing 300.00 30.0%, Bills 150.00 15.0%, Fuel 100.00 10.0%, Health 50.00 5.0%")]
    [InlineData( // 3
        "Food 400.00, Housing 300.00, Bills 150.00, Fuel 100.00, Other 30.00, Health 15.00, Travel 5.00",
        "Food 400.00 40.0%, Housing 300.00 30.0%, Bills 150.00 15.0%, Fuel 100.00 10.0%, Other 30.00 3.0%, All others (2) 20.00 2.0%")]
    [InlineData( // 4
        "Travel 50.00, Food 400.00, Housing 300.00, Bills 150.00, Fuel 100.00, Health 50.00",
        "Food 400.00 38.1%, Housing 300.00 28.6%, Bills 150.00 14.3%, Fuel 100.00 9.5%, Health 50.00 4.8%, All others (1) 50.00 4.8%")]
    [InlineData("Fuel 0.01, Food 1000.00", "Food 1000.00 100.0%, Fuel 0.01 <0.1%")] // 5
    [InlineData("Other 10.00, Travel 10.00", "Travel 10.00 50.0%, Other 10.00 50.0%")] // 6
    [InlineData("", "")] // 7
    public void The_five_largest_are_shown_one_by_one_and_the_rest_together(string spent, string expected) =>
        Assert.Equal(expected, Text(SpendingSplit.Of(Categories(spent), c => c.Spent, c => c.Name)));

    // Row 8. The share of the rest comes from its sum: two shares of 0.04% are "<0.1%" each, but 0.1% together.
    [Fact]
    public void The_share_of_the_rest_is_calculated_from_its_sum() =>
        Assert.EndsWith(
            "All others (2) 0.80 0.1%",
            Text(SpendingSplit.Of(
                Categories("Food 599.20, Housing 100.00, Bills 100.00, Fuel 100.00, Health 100.00, Travel 0.40, Clothing 0.40"),
                c => c.Spent,
                c => c.Name)),
            StringComparison.Ordinal);

    // Rows 9 and 10. The budget of a month also names categories that have a budget and no spending; they are not a part of the split.
    [Theory]
    [InlineData( // 9
        "A 1.00, B 1.00, C 1.00, D 1.00, E 1.00, F 0.00",
        "A 1.00 20.0%, B 1.00 20.0%, C 1.00 20.0%, D 1.00 20.0%, E 1.00 20.0%")]
    [InlineData("Food 0.00, Bills 0.00", "")] // 10
    public void A_category_without_spending_is_not_in_the_split(string spent, string expected) =>
        Assert.Equal(expected, Text(SpendingSplit.Of(Categories(spent), c => c.Spent, c => c.Name)));
}
