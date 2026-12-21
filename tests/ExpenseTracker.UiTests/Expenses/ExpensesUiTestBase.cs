using ExpenseTracker.UiTests.Support;

namespace ExpenseTracker.UiTests.Expenses;

/// <summary>
/// Base class for the expense tests: every test has its own signed-in user and sets its data up through the API
/// (<see cref="Expenses"/>, <see cref="Accounts"/>, <see cref="Categories"/>), then checks the behavior under test in the UI.
/// </summary>
public abstract class ExpensesUiTestBase : UiTestBase
{
    private static readonly TimeZoneInfo Sarajevo = TimeZoneInfo.FindSystemTimeZoneById("Europe/Sarajevo");

    protected ExpensesApi Expenses { get; private set; } = null!;
    protected AccountsApi Accounts { get; private set; } = null!;
    protected CategoriesApi Categories { get; private set; } = null!;

    [SetUp]
    public async Task SignInNewUser()
    {
        await CreateSignedInUserAsync();
        Expenses = new ExpensesApi(Context.APIRequest);
        Accounts = new AccountsApi(Context.APIRequest);
        Categories = new CategoriesApi(Context.APIRequest);
    }

    /// <summary>
    /// Sets "now" of the browser to a local time of the user (Europe/Sarajevo), before the page is opened. The clock
    /// keeps running from there. It does not change the time zone of the browser.
    /// </summary>
    protected async Task SetLocalNowAsync(int year, int month, int day, int hour = 12, int minute = 0)
    {
        var local = new DateTime(year, month, day, hour, minute, 0, DateTimeKind.Unspecified);
        await SetNowAsync(TimeZoneInfo.ConvertTimeToUtc(local, Sarajevo));
    }

    protected Task SetNowAsync(DateTime utc) =>
        Page.Clock.InstallAsync(new() { TimeDate = DateTime.SpecifyKind(utc, DateTimeKind.Utc) });

    /// <summary>The id of one of the predefined categories of the user (Food, Fuel, ...).</summary>
    protected async Task<Guid> CategoryIdAsync(string name) => (await Categories.FindAsync(name)).Id;
}
