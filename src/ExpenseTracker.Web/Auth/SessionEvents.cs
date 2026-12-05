namespace ExpenseTracker.Web.Auth;

/// <summary>
/// Connects the HTTP layer to the sign-in state. The HTTP handler cannot reach the state provider directly
/// (the provider itself uses the HTTP client), so it raises this event and the provider listens.
/// </summary>
public sealed class SessionEvents
{
    /// <summary>The API answered 401 to a request that expected a valid session.</summary>
    public event Action? SessionRejected;

    public void RaiseSessionRejected() => SessionRejected?.Invoke();
}
