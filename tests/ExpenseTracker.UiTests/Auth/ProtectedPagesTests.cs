using System.Reflection;

using ExpenseTracker.UiTests.Components;
using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

using Microsoft.AspNetCore.Components;

namespace ExpenseTracker.UiTests.Auth;

[TestFixture]
[Parallelizable(ParallelScope.Self)]
public sealed class ProtectedPagesTests : UiTestBase
{
    // Written down from US-AUTH-01 and US-AUTH-02, not read from the code: these are the only pages for signed-out users.
    private static readonly string[] PublicRoutes = ["/login", "/register"];

    // EP: every page of the app, found by reading the @page routes of the web project, so a new page is tested without
    // anybody remembering to add it here (like the OpenAPI inventory for the API in TC-AUTH-028).
    // Decision for /not-found (2026-12-05): it stays protected like every page without [AllowAnonymous]. It shows no
    // data, but "closed by default" is the rule, and a signed-out user who mistypes an address is sent to sign-in.
    public static IEnumerable<string> ProtectedRoutes() =>
        AllRoutes().Where(route => !PublicRoutes.Contains(route));

    private static IEnumerable<string> AllRoutes() =>
        typeof(ExpenseTracker.Web.Pages.NotFound).Assembly.GetTypes()
            .SelectMany(type => type.GetCustomAttributes<RouteAttribute>())
            .Select(attribute => attribute.Template)
            .Distinct()
            .Order();

    [Test]
    public void Every_route_of_the_app_is_a_plain_path_the_test_can_open()
    {
        // A route with a parameter ("/accounts/{id}") cannot be opened without data: extend the test when the first one is added.
        Assert.That(AllRoutes().Where(route => route.Contains('{')), Is.Empty);
        Assert.That(AllRoutes(), Is.SupersetOf(PublicRoutes), "The public pages must exist.");
    }

    [TestCaseSource(nameof(ProtectedRoutes))]
    [Property("TestCase", "TC-AUTH-027")]
    public async Task Protected_page_needs_sign_in(string route)
    {
        var login = new LoginPage(Page);

        // Signed out: the sign-in page.
        await Page.GotoAsync(route);
        await login.WaitUntilOpenAsync();

        // Signed in: the page opens ("/" is the start page and leads on to the expense list).
        await CreateSignedInUserAsync();
        await Page.GotoAsync(route);
        var expected = route == "/" ? "/expenses" : route;
        await Expect(Page).ToHaveURLAsync($"{TestSettings.WebBaseUrl}{expected}", new() { Timeout = Timeouts.AppLoad });
        await Expect(new NavBar(Page).CurrentUser).ToBeVisibleAsync(new() { Timeout = Timeouts.AppLoad });
        await Expect(login.Heading).ToHaveCountAsync(0);
    }
}
