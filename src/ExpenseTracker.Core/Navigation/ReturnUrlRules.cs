namespace ExpenseTracker.Core.Navigation;

/// <summary>
/// Decides where the app sends the user after sign-in (US-AUTH-02/AC9). The return address comes from the
/// query string, so anyone can put anything in it. Only an address inside this app is accepted; otherwise
/// the user would be sent to another site right after typing the password (open redirect, TC-AUTH-023).
/// </summary>
public static class ReturnUrlRules
{
    /// <summary>The page shown when there is no return address, or it cannot be trusted.</summary>
    public const string DefaultPath = "/expenses";

    /// <summary>
    /// Joins <paramref name="returnUrl"/> with the address of the app (<paramref name="appBaseUri"/>, for example
    /// <c>http://localhost:5190/</c>) and accepts the result only when it has the same origin (scheme, host and port).
    /// Returns the path and query to navigate to, or <see cref="DefaultPath"/>.
    /// </summary>
    public static string Resolve(string? returnUrl, string appBaseUri)
    {
        if (string.IsNullOrWhiteSpace(returnUrl))
        {
            return DefaultPath;
        }

        // Browsers read a backslash as a slash and silently drop tabs and line breaks, so "/\evil.example" and
        // "/<tab>/evil.example" both mean "//evil.example". .NET does not do that, so such input is refused up front.
        if (returnUrl.Any(c => c == '\\' || char.IsControl(c)))
        {
            return DefaultPath;
        }

        var baseUri = new Uri(appBaseUri);

        // The check is made on the joined address, the way the browser reads it. A text check such as
        // "starts with /" would accept "//evil.example" and "/\evil.example", which browsers read as another site.
        if (!Uri.TryCreate(baseUri, returnUrl, out var target) || !IsSameOrigin(baseUri, target))
        {
            return DefaultPath;
        }

        // A path that starts with "//" would be read as a scheme-relative address, that is, another site.
        return target.PathAndQuery.StartsWith("//", StringComparison.Ordinal) ? DefaultPath : target.PathAndQuery;
    }

    private static bool IsSameOrigin(Uri a, Uri b) =>
        string.Equals(a.Scheme, b.Scheme, StringComparison.OrdinalIgnoreCase)
        && string.Equals(a.Host, b.Host, StringComparison.OrdinalIgnoreCase)
        && a.Port == b.Port;
}
