using System.Globalization;

using ExpenseTracker.UiTests.Expenses;
using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

namespace ExpenseTracker.UiTests.Planned;

/// <summary>
/// Base class for the tests of the plan. Every test has its own signed-in user and sets the plan up through the API.
/// The months are in 2090: future ones for the server, which has the real clock, so items can always be added. The
/// clock of the browser is set only where a test needs a certain "today".
/// </summary>
public abstract class PlannedUiTestBase : ExpensesUiTestBase
{
    protected PlannedPage Plan { get; private set; } = null!;
    protected PlannedApi Planned { get; private set; } = null!;
    protected BudgetsApi Budgets { get; private set; } = null!;
    protected PlannedFormPage Form { get; private set; } = null!;

    [SetUp]
    public void CreatePlannedPage()
    {
        Plan = new PlannedPage(Page);
        Planned = new PlannedApi(Context.APIRequest);
        Budgets = new BudgetsApi(Context.APIRequest);
        Form = new PlannedFormPage(Page);
    }

    /// <summary>
    /// Runs a test of the current month of the server. The month is read before and after: when it changed while the
    /// test ran (midnight at the end of a month), a failure says nothing, so the test runs once more, as a new user:
    /// the accounts, expenses and past months of the first run would be in its way.
    /// </summary>
    protected async Task InTheCurrentMonthAsync(Func<string, Task> test)
    {
        var month = CurrentMonth();
        try
        {
            await test(month);
        }
        catch (Exception) when (month != CurrentMonth())
        {
            await CreateSignedInUserAsync();
            await test(CurrentMonth());
        }

        static string CurrentMonth() => TimeZoneInfo
            .ConvertTimeBySystemTimeZoneId(DateTime.UtcNow, "Europe/Sarajevo")
            .ToString("yyyy-MM", CultureInfo.InvariantCulture);
    }
}
