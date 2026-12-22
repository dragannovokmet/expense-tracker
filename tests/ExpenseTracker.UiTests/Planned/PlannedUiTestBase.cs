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

    [SetUp]
    public void CreatePlannedPage()
    {
        Plan = new PlannedPage(Page);
        Planned = new PlannedApi(Context.APIRequest);
        Budgets = new BudgetsApi(Context.APIRequest);
    }
}
