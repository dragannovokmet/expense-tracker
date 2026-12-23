namespace ExpenseTracker.Web.Planned;

/// <summary>The items chosen for a copy (US-PLN-04). Nothing is chosen in advance (AC14).</summary>
public sealed class CopySelection
{
    private readonly HashSet<Guid> chosen = [];

    public int Count => chosen.Count;

    public IReadOnlyList<Guid> Ids => [.. chosen];

    public bool Contains(Guid id) => chosen.Contains(id);

    public void Set(Guid id, bool isChosen)
    {
        if (isChosen)
        {
            chosen.Add(id);
        }
        else
        {
            chosen.Remove(id);
        }
    }

    public void SelectAll(IEnumerable<Guid> ids) => chosen.UnionWith(ids);

    /// <summary>Drops what is no longer in the month, after the plan was read again (AC19).</summary>
    public void KeepOnly(IEnumerable<Guid> existing) => chosen.IntersectWith(existing);
}
