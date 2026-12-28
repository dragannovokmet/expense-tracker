using ExpenseTracker.Core.Navigation;

namespace ExpenseTracker.UnitTests.Navigation;

public sealed class ReturnUrlRulesTests
{
    private const string AppBase = "http://localhost:5190/";

    // Copied from the acceptance criterion (US-AUTH-02/AC1), not taken from the production code.
    private const string StartPage = "/";

    // TC-AUTH-022 (unit part), equivalence partitioning: addresses inside the app are kept.
    // The answer is what the browser gets, so it is the normalized path: letters in the scheme and host are
    // lower-cased, dot segments are resolved, the fragment is dropped and other characters stay encoded.
    [Theory]
    [InlineData("/", "/")]
    [InlineData("/expenses", "/expenses")]
    [InlineData("/expenses?page=2", "/expenses?page=2")]
    [InlineData("/expenses?a=b&c=d%20e", "/expenses?a=b&c=d%20e")]  // several parameters, encoded space
    [InlineData("/accounts/new", "/accounts/new")]
    [InlineData("http://localhost:5190/categories", "/categories")]  // absolute, same origin
    [InlineData("HTTP://LOCALHOST:5190/accounts", "/accounts")]      // letter case in scheme and host does not matter
    [InlineData(" /accounts", "/accounts")]                          // leading space is ignored
    [InlineData("/expenses#top", "/expenses")]                       // the fragment is dropped (decision)
    [InlineData("/../accounts", "/accounts")]                        // dot segments cannot leave the app
    [InlineData("/a/../../accounts", "/accounts")]
    // "//" after the path is only data in a query parameter, not an address. Over-strict filtering would break it.
    [InlineData("/expenses?next=//evil.example", "/expenses?next=//evil.example")]
    [InlineData("/expenses?next=https://evil.example", "/expenses?next=https://evil.example")]
    // How an address is joined with the app's address (relative forms, as a browser reads them).
    [InlineData("accounts", "/accounts")]                            // no leading slash: relative to the app's root
    [InlineData("?page=2", "/?page=2")]                              // query only: the start page with that query
    [InlineData("http://localhost:5190", "/")]                       // absolute, no path
    // User name in the address: same host, so same origin. Only the path and query are returned, so the user
    // name is dropped and cannot be used to steer the browser.
    [InlineData("http://ana@localhost:5190/accounts", "/accounts")]
    public void Address_inside_the_app_is_accepted(string returnUrl, string expected)
    {
        Assert.Equal(expected, ReturnUrlRules.Resolve(returnUrl, AppBase));
    }

    // TC-AUTH-023, error guessing: encoded characters are not decoded, so they stay part of the path
    // on this site. If the rules ever started decoding, "%2F%2F" would turn into "//" and become an open redirect.
    [Theory]
    [InlineData("/%5Cevil.example", "/%5Cevil.example")]
    [InlineData("/%2F/evil.example", "/%2F/evil.example")]
    [InlineData("%2F%2Fevil.example", "/%2F%2Fevil.example")]
    public void Encoded_slashes_are_not_decoded_and_stay_inside_the_app(string returnUrl, string expected)
    {
        Assert.Equal(expected, ReturnUrlRules.Resolve(returnUrl, AppBase));
    }

    // TC-AUTH-023, error guessing: invisible and look-alike characters are not slashes. The answer is the encoded
    // path, so the browser gets "%E2%80%8B", never the invisible character itself.
    [Theory]
    [InlineData("/\u200b/evil.example", "/%E2%80%8B/evil.example")]   // zero-width space
    [InlineData("/\u00a0/evil.example", "/%C2%A0/evil.example")]      // no-break space
    [InlineData("/\uff0fevil.example", "/%EF%BC%8Fevil.example")]     // full-width solidus
    public void Invisible_and_look_alike_characters_stay_inside_the_app(string returnUrl, string expected)
    {
        Assert.Equal(expected, ReturnUrlRules.Resolve(returnUrl, AppBase));
    }

    // TC-AUTH-023, error guessing: addresses that lead to another site.
    // The path of an attack address is never "/": that is also the answer for a rejected address,
    // so a wrongly accepted address would give the same result and the test could not tell the difference.
    [Theory]
    [InlineData("https://evil.example/accounts")]
    [InlineData("http://evil.example/accounts")]
    [InlineData("//evil.example/accounts")]                  // scheme-relative: the browser keeps the scheme, changes the host
    [InlineData("/\\evil.example/accounts")]               // browsers read the backslash as a slash, so this is "//evil.example"
    [InlineData("\\\\evil.example/accounts")]
    [InlineData("http://localhost:5191/accounts")]  // same host, other port is another origin
    [InlineData("https://localhost:5190/accounts")] // same host and port, other scheme
    [InlineData("http://evil.example:5190/accounts")] // same scheme and port, other host
    [InlineData("http://localhost:5190@evil.example/accounts")] // "localhost:5190" is the user name, the host is evil.example
    [InlineData("/\t/evil.example/accounts")]             // browsers drop the tab, leaving "//evil.example"
    [InlineData("/\n/evil.example/accounts")]
    [InlineData("///evil.example/accounts")]
    // Dot segments are resolved to "//evil.example". Only the check on a path that starts with "//" stops them.
    [InlineData("/..//evil.example")]
    [InlineData("/a/..//evil.example")]
    [InlineData("/.//evil.example")]
    // Other schemes are other origins.
    [InlineData("ftp://localhost:5190/accounts")]
    [InlineData("file:///etc/passwd")]
    [InlineData("mailto:ana@example.com")]
    [InlineData("javascript:alert(1)")]
    [InlineData("data:text/html,x")]
    public void Address_to_another_site_is_replaced_with_the_start_page(string returnUrl)
    {
        Assert.Equal(StartPage, ReturnUrlRules.Resolve(returnUrl, AppBase));
    }

    // TC-AUTH-022 / TC-AUTH-023, equivalence partitioning: no return address at all.
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Missing_address_gives_the_start_page(string? returnUrl)
    {
        Assert.Equal(StartPage, ReturnUrlRules.Resolve(returnUrl, AppBase));
    }

    // TC-AUTH-023, boundary: the default port of a scheme (443 for https, 80 for http) is the same origin whether
    // it is written out or left out. A comparison of the raw text would treat them as different.
    [Theory]
    [InlineData("https://app.example/", "https://app.example:443/accounts", "/accounts")]
    [InlineData("https://app.example:443/", "https://app.example/accounts", "/accounts")]
    [InlineData("http://app.example/", "http://app.example:80/accounts", "/accounts")]
    [InlineData("https://app.example/", "https://app.example:8443/accounts", "/")] // other port: rejected
    public void Default_port_is_the_same_origin_as_no_port(string appBase, string returnUrl, string expected)
    {
        Assert.Equal(expected, ReturnUrlRules.Resolve(returnUrl, appBase));
    }
}
