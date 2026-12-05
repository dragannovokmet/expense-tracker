using Microsoft.AspNetCore.Components.WebAssembly.Http;

namespace ExpenseTracker.Web.Auth;

/// <summary>
/// Makes the browser send and accept cookies on requests to the API. The web app (port 5190) and the API
/// (port 5180) are different origins, and browsers send no cookies across origins unless asked to ("include").
/// </summary>
public sealed class CredentialsHandler : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        request.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);
        return base.SendAsync(request, cancellationToken);
    }
}
