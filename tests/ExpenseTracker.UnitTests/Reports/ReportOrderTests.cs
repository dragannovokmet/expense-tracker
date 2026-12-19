using ExpenseTracker.Core.Reports;

namespace ExpenseTracker.UnitTests.Reports;

public sealed class ReportOrderTests
{
    private sealed record Row(string? Name, decimal Amount);

    // TC-REP-020: equal amounts follow the order of the category list: by name without diacritics, "Other" last.
    [Fact]
    public void Equal_category_amounts_are_ordered_by_name_with_Other_last()
    {
        Row[] rows = [new("Other", 10m), new("Travel", 10m), new("Bills", 10m), new("Čišćenje", 10m)];

        var names = ReportOrder.Categories(rows, r => r.Amount, r => r.Name!).Select(r => r.Name);

        Assert.Equal(["Bills", "Čišćenje", "Travel", "Other"], names);
    }

    [Fact]
    public void A_larger_amount_comes_before_the_name_even_for_Other()
    {
        Row[] rows = [new("Bills", 10m), new("Travel", 10m), new("Other", 10.01m), new("Čišćenje", 10m)];

        var names = ReportOrder.Categories(rows, r => r.Amount, r => r.Name!).Select(r => r.Name);

        Assert.Equal(["Other", "Bills", "Čišćenje", "Travel"], names);
    }

    // TC-REP-030: accounts by amount, equal amounts by name, "No account" always last.
    [Fact]
    public void Accounts_follow_the_amount_then_the_name_and_No_account_is_last()
    {
        Row[] rows = [new("UC", 60m), new(null, 20m), new("Wallet", 30m), new("IN", 60m)];

        var names = ReportOrder.Accounts(rows, r => r.Amount, r => r.Name).Select(r => r.Name);

        Assert.Equal(["IN", "UC", "Wallet", null], names);
    }

    // TC-REP-023: "No account" stays last although it is the largest.
    [Fact]
    public void No_account_is_last_even_when_it_has_the_largest_amount()
    {
        Row[] rows = [new(null, 70m), new("UC", 10m)];

        var names = ReportOrder.Accounts(rows, r => r.Amount, r => r.Name).Select(r => r.Name);

        Assert.Equal(["UC", null], names);
    }
}
