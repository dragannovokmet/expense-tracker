namespace ExpenseTracker.Web.Groups;

/// <summary>
/// A message for the list of groups from a page that sends the user there: the group they were changing no longer
/// exists (US-GRP-01/AC17). It is shown once.
/// </summary>
public sealed class GroupNotice
{
    private string? message;

    public void Set(string text) => message = text;

    public string? Take()
    {
        var text = message;
        message = null;

        return text;
    }
}
