using ExpenseTracker.Infrastructure.Identity;

using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;

namespace ExpenseTracker.Api.Auth;

public static class AuthenticationSetup
{
    public const string CookieName = "expense_tracker_session";

    /// <summary>How long a session lasts without activity. Every request moves the end forward (sliding expiration).</summary>
    public static readonly TimeSpan SessionLifetime = TimeSpan.FromDays(7);

    /// <summary>
    /// Cookie sign-in with server-side sessions, and authorization that protects every endpoint by default.
    /// </summary>
    public static IServiceCollection AddApiAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        // Secure by default: the browser sends the cookie only over HTTPS. Development and Test run on
        // http://localhost, so their appsettings files set "Auth:CookieSecurePolicy" to SameAsRequest.
        var cookieSecurePolicy = configuration.GetValue("Auth:CookieSecurePolicy", CookieSecurePolicy.Always);

        services.AddAuthentication(IdentityConstants.ApplicationScheme)
            .AddCookie(IdentityConstants.ApplicationScheme, options =>
            {
                options.Cookie.Name = CookieName;

                // JavaScript cannot read the cookie, so a script injected into the page cannot steal it.
                options.Cookie.HttpOnly = true;

                // The web app (port 5190) and the API (port 5180) are the same site: ports do not count.
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.SecurePolicy = cookieSecurePolicy;

                options.ExpireTimeSpan = SessionLifetime;
                options.SlidingExpiration = true;

                // An API answers with a status code. The default is a redirect (302) to a login page,
                // which an API client cannot use (TC-AUTH-028 expects 401).
                options.Events.OnRedirectToLogin = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return Task.CompletedTask;
                };
                options.Events.OnRedirectToAccessDenied = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return Task.CompletedTask;
                };
            });

        // The cookie carries only a session ID; the session lives in the database (DbTicketStore).
        services.AddOptions<CookieAuthenticationOptions>(IdentityConstants.ApplicationScheme)
            .Configure<DbTicketStore>((options, store) => options.SessionStore = store);

        // Every endpoint requires a signed-in user unless it is marked [AllowAnonymous].
        // A new endpoint that someone forgets to mark is therefore closed, not open.
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        return services;
    }
}
