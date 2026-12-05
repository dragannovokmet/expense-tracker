using System.Net;

namespace ExpenseTracker.Web.Auth;

/// <summary>
/// Any 401 from the API means the session is gone (expired, or ended in another tab). The handler tells the
/// sign-in state, which sends the user to the sign-in page. Requests of the sign-in flow itself
/// (login, logout, "who am I") handle their 401 on their own and opt out with <see cref="HandledByCaller"/>.
/// </summary>
public sealed class UnauthorizedHandler(SessionEvents events) : DelegatingHandler
{
    public static readonly HttpRequestOptionsKey<bool> HandledByCaller = new("ExpenseTracker.HandledByCaller");

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var response = await base.SendAsync(request, cancellationToken);

        if (response.StatusCode == HttpStatusCode.Unauthorized
            && !(request.Options.TryGetValue(HandledByCaller, out var handled) && handled))
        {
            events.RaiseSessionRejected();
        }

        return response;
    }
}
