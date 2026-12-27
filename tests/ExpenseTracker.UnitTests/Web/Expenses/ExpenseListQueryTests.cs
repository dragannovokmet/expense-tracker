using ExpenseTracker.Web.Expenses;

namespace ExpenseTracker.UnitTests.Web.Expenses;

/// <summary>How many kinds of filters are in use (TC-EXP-066, US-EXP-04/AC28).</summary>
public sealed class ExpenseListQueryTests
{
    private static readonly ExpenseListQuery None = ExpenseListQuery.Default;
    private static readonly DateOnly Day = new(2026, 11, 1);

    // Equivalence partitions: every kind alone, also with one of its two fields, and with several values.
    public static TheoryData<string, ExpenseListQuery, int> Queries => new()
    {
        { "no filter", None, 0 },
        { "sorting, page and page size are not filters", None with { Sort = "amount", Direction = "asc", Page = 3, PageSize = 50 }, 0 },
        { "a search of spaces", None with { Search = "  " }, 0 },
        { "from", None with { From = Day }, 1 },
        { "to", None with { To = Day }, 1 },
        { "from and to", None with { From = Day, To = Day }, 1 },
        { "minimum of 0", None with { MinAmount = 0m }, 1 },
        { "maximum", None with { MaxAmount = 10m }, 1 },
        { "minimum and maximum", None with { MinAmount = 5m, MaxAmount = 10m }, 1 },
        { "search", None with { Search = "bingo" }, 1 },
        { "two categories", None with { CategoryIds = [Guid.NewGuid(), Guid.NewGuid()] }, 1 },
        { "two payment methods", None with { PaymentMethods = ["Cash", "Card"] }, 1 },
        { "an account", None with { AccountIds = [Guid.NewGuid()] }, 1 },
        { "no account", None with { NoAccount = true }, 1 },
        { "an account and no account", None with { AccountIds = [Guid.NewGuid()], NoAccount = true }, 1 },
        {
            "all six kinds",
            None with
            {
                From = Day, MinAmount = 5m, Search = "bingo", CategoryIds = [Guid.NewGuid()], PaymentMethods = ["Cash"], NoAccount = true,
            },
            6
        },
    };

    [Theory]
    [MemberData(nameof(Queries))]
    public void Kinds_of_filters_are_counted_and_not_their_values(string filters, ExpenseListQuery query, int expected)
    {
        Assert.True(expected == query.ActiveFilterCount, $"{filters}: {query.ActiveFilterCount} instead of {expected}");
        Assert.Equal(expected > 0, query.HasFilters);
    }
}
