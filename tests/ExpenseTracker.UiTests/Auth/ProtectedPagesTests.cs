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

    // Written down here: a route with a parameter needs data of its own to be opened. When a new one is added, this
    // test fails until it is added here and in Fill, together with the setup of the data it needs.
    private static readonly string[] RoutesWithParameters = ["/accounts/{Id:guid}", "/categories/{Id:guid}", "/expenses/{Id:guid}", "/groups/{Id:guid}", "/groups/{Id:guid}/add", "/groups/{Id:guid}/edit", "/planned/{Id:guid}", "/planned/{Id:guid}/pay"];

    [Test]
    public void Every_route_of_the_app_is_a_plain_path_or_one_the_test_knows_how_to_open()
    {
        Assert.That(AllRoutes().Where(route => route.Contains('{')), Is.SubsetOf(RoutesWithParameters));
        Assert.That(AllRoutes(), Is.SupersetOf(PublicRoutes), "The public pages must exist.");
    }

    /// <summary>The address of a page: the route with the id of an account, a category or an expense in place of its parameter.</summary>
    private static string Fill(string route, Guid id) => route.Replace("{Id:guid}", id.ToString());

    [TestCaseSource(nameof(ProtectedRoutes))]
    [Property("TestCase", "TC-AUTH-027")]
    public async Task Protected_page_needs_sign_in(string route)
    {
        var login = new LoginPage(Page);

        // Signed out: the sign-in page. A page of an account, a category or an expense is asked for with an id that does not exist: signed-out
        // users are sent away before anything is looked up.
        await Page.GotoAsync(Fill(route, Guid.NewGuid()));
        await login.WaitUntilOpenAsync();

        // Signed in: the page opens ("/" is the start page and leads on to the expense list). A page of an account
        // needs an account of this user, a page of a category a category of this user, and a page of an expense an
        // expense of this user; all are set up through the API.
        await CreateSignedInUserAsync();
        var id = route switch
        {
            _ when !route.Contains('{') => Guid.Empty,
            _ when route.StartsWith("/categories/") => await new CategoriesApi(Context.APIRequest).AddAsync("Kindergarten"),
            _ when route.StartsWith("/groups/") => await new GroupsApi(Context.APIRequest).AddAsync("Basket"),
            _ when route.StartsWith("/planned/") => await new PlannedApi(Context.APIRequest)
                .AddAsync("2090-12", "Kasko insurance", 10m, (await new CategoriesApi(Context.APIRequest).FindAsync("Food")).Id),
            _ when route.StartsWith("/expenses/") => await new ExpensesApi(Context.APIRequest)
                .AddAsync(10m, (await new CategoriesApi(Context.APIRequest).FindAsync("Food")).Id),
            _ => await new AccountsApi(Context.APIRequest).AddOnlineAccountAsync("AirCash - KM"),
        };
        var address = Fill(route, id);
        await Page.GotoAsync(address);
        var expected = route == "/" ? "/expenses" : address;
        await Expect(Page).ToHaveURLAsync($"{TestSettings.WebBaseUrl}{expected}", new() { Timeout = Timeouts.AppLoad });
        await Expect(new NavBar(Page).CurrentUser).ToBeVisibleAsync(new() { Timeout = Timeouts.AppLoad });
        await Expect(login.Heading).ToHaveCountAsync(0);
    }
}
