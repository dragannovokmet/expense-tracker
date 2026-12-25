using ExpenseTracker.Web;
using ExpenseTracker.Web.Accounts;
using ExpenseTracker.Web.Auth;
using ExpenseTracker.Web.Budgets;
using ExpenseTracker.Web.Categories;
using ExpenseTracker.Web.Expenses;
using ExpenseTracker.Web.Groups;
using ExpenseTracker.Web.Planned;
using ExpenseTracker.Web.Reports;

using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

var apiBaseUrl = builder.Configuration["ApiBaseUrl"]
    ?? throw new InvalidOperationException("ApiBaseUrl is not configured in wwwroot/appsettings.json.");

builder.Services.AddSingleton<SessionEvents>();

// Every request to the API goes through two handlers: the outer one reacts to 401, the inner one makes the
// browser send the session cookie.
builder.Services.AddScoped(sp => new HttpClient(
    new UnauthorizedHandler(sp.GetRequiredService<SessionEvents>())
    {
        InnerHandler = new CredentialsHandler { InnerHandler = new HttpClientHandler() },
    })
{
    BaseAddress = new Uri(apiBaseUrl),
});

builder.Services.AddScoped<AuthApi>();
builder.Services.AddScoped<AccountsApi>();
builder.Services.AddScoped<CategoriesApi>();
builder.Services.AddScoped<ExpensesApi>();
builder.Services.AddScoped<ReportsApi>();
builder.Services.AddScoped<BudgetsApi>();
builder.Services.AddScoped<PlannedApi>();
builder.Services.AddScoped<PlanNotice>();
builder.Services.AddScoped<GroupsApi>();
builder.Services.AddScoped<GroupNotice>();
builder.Services.AddScoped<ExpenseListState>();

// The form needs "now" for its defaults and the date check; tests of Core use a fake one.
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ApiAuthenticationStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<ApiAuthenticationStateProvider>());
builder.Services.AddAuthorizationCore();
builder.Services.AddCascadingAuthenticationState();

await builder.Build().RunAsync();
