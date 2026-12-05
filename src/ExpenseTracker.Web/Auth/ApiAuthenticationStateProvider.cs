using System.Security.Claims;

using Microsoft.AspNetCore.Components.Authorization;

namespace ExpenseTracker.Web.Auth;

/// <summary>
/// Tells Blazor who is signed in. The real session lives in the API (the cookie is HttpOnly, so this code cannot
/// read it): the first time the state is needed, the provider asks <c>GET /api/auth/me</c> and remembers the answer.
/// Hiding pages here is only for the user's convenience. What actually protects the data is the API, which
/// answers 401 to every request without a valid session.
/// </summary>
public sealed class ApiAuthenticationStateProvider : AuthenticationStateProvider, IDisposable
{
    private static readonly AuthenticationState Anonymous = new(new ClaimsPrincipal(new ClaimsIdentity()));

    private readonly AuthApi _api;
    private readonly SessionEvents _events;
    private Task<AuthenticationState>? _state;

    public ApiAuthenticationStateProvider(AuthApi api, SessionEvents events)
    {
        _api = api;
        _events = events;
        _events.SessionRejected += OnSessionRejected;
    }

    public override Task<AuthenticationState> GetAuthenticationStateAsync() => _state ??= LoadAsync();

    public void MarkSignedIn(string email) => Set(CreateState(email));

    public void MarkSignedOut() => Set(Anonymous);

    public void Dispose() => _events.SessionRejected -= OnSessionRejected;

    private async Task<AuthenticationState> LoadAsync() =>
        await _api.GetCurrentUserEmailAsync() is { } email ? CreateState(email) : Anonymous;

    // The API rejected a request: the session is gone. If we still believed the user was signed in, correct that,
    // which makes the router send them to the sign-in page. A state that is not ready yet, or is anonymous,
    // is left alone (otherwise the 401 of the "who am I" check itself would start another check).
    private void OnSessionRejected()
    {
        if (_state is { IsCompletedSuccessfully: true } state && state.Result.User.Identity?.IsAuthenticated == true)
        {
            MarkSignedOut();
        }
    }

    private void Set(AuthenticationState state)
    {
        _state = Task.FromResult(state);
        NotifyAuthenticationStateChanged(_state);
    }

    private static AuthenticationState CreateState(string email) =>
        new(new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, email)], authenticationType: "session")));
}
