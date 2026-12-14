using ExpenseTracker.Core.Categories;

namespace ExpenseTracker.UnitTests.Categories;

public sealed class CategoryOrderTests
{
    private static List<string> Sorted(params string[] names) => [.. CategoryOrder.Sort(names, name => name)];

    // TC-CAT-003, expected order from the test case.
    [Fact]
    public void Names_are_sorted_without_regard_to_case_and_diacritics_with_Other_last()
    {
        var sorted = Sorted("zoo", "Other", "Cipele", "apple", "Čaj", "Ćevapi", "Banana", "Dom", "Đački dom");

        Assert.Equal(["apple", "Banana", "Čaj", "Ćevapi", "Cipele", "Đački dom", "Dom", "zoo", "Other"], sorted);
    }

    // TC-CAT-003: a renamed "Other" is sorted like any category.
    [Fact]
    public void Renamed_Other_takes_its_place_in_the_alphabet()
    {
        Assert.Equal(["Dom", "Razno", "zoo"], Sorted("zoo", "Razno", "Dom"));
    }

    // TC-CAT-003: "other" in any case is last.
    [Theory]
    [InlineData("other")]
    [InlineData("OTHER")]
    public void Category_named_other_is_last_in_any_case(string other)
    {
        Assert.Equal(["Dom", "zoo", other], Sorted(other, "zoo", "Dom"));
    }

    // US-CAT-01/AC3: "dj" is sorted as two letters, not as the "d" it matches in a comparison.
    [Fact]
    public void Dj_is_sorted_as_written()
    {
        Assert.Equal(["Dim", "Djak", "Dom"], Sorted("Dom", "Djak", "Dim"));
    }

    // TC-CAT-001, the expected order of the predefined categories.
    [Fact]
    public void Predefined_categories_are_in_the_documented_order()
    {
        var sorted = Sorted([.. CategoryCatalog.Predefined.Select(c => c.Name)]);

        Assert.Equal(
            ["Bills", "Clothing", "Entertainment", "Food", "Fuel", "Health", "Housing", "Travel", "Other"],
            sorted);
    }
}
