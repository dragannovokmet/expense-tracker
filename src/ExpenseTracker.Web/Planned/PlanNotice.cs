namespace ExpenseTracker.Web.Planned;

/// <summary>
/// A message for the plan page from a page that sends the user there, for example that the item they were changing
/// no longer exists (US-PLN-05/AC12). It is shown once: not again after a reload or on another month.
/// </summary>
public sealed class PlanNotice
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
