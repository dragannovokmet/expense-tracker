using ExpenseTracker.Web.Planned;

namespace ExpenseTracker.UnitTests.Web.Planned;

/// <summary>What is chosen for a copy (US-PLN-04/AC14, AC19).</summary>
public sealed class CopySelectionTests
{
    private static readonly Guid A = Guid.NewGuid();
    private static readonly Guid B = Guid.NewGuid();

    // TC-PLN-040, equivalence partitions: nothing, one, cleared, all.
    [Fact]
    public void Nothing_is_chosen_until_the_user_chooses()
    {
        var selection = new CopySelection();
        Assert.Equal(0, selection.Count);

        selection.Set(A, true);
        Assert.Equal([A], selection.Ids);

        selection.Set(A, false);
        Assert.Equal(0, selection.Count);

        selection.SelectAll([A, B]);
        selection.SelectAll([A, B]);
        Assert.Equal(2, selection.Count);
    }

    // TC-PLN-061, error guessing: a deleted item leaves the choice, the others stay.
    [Fact]
    public void An_item_that_is_gone_is_no_longer_chosen()
    {
        var selection = new CopySelection();
        selection.SelectAll([A, B]);

        selection.KeepOnly([A, Guid.NewGuid()]);

        Assert.Equal([A], selection.Ids);
    }
}
