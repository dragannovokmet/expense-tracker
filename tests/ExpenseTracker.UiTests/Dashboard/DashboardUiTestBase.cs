using ExpenseTracker.UiTests.Expenses;
using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

namespace ExpenseTracker.UiTests.Dashboard;

/// <summary>
/// Base class for the tests of the dashboard. Every test has its own signed-in user, sets its data up through the API
/// and runs with the clock of the browser on 17 December 2026, unless it sets another one. The API has the real clock:
/// it refuses expenses in its own future, so these tests need a real date after 17 December 2026, and planned items are
/// put in with the seeding endpoint, because December 2026 becomes a past month for it.
/// </summary>
public abstract class DashboardUiTestBase : ExpensesUiTestBase
{
    protected DashboardPage Dashboard { get; private set; } = null!;
    protected BudgetPage BudgetPage { get; private set; } = null!;
    protected BudgetsApi Budgets { get; private set; } = null!;
    protected PlannedApi Planned { get; private set; } = null!;

    [SetUp]
    public void CreateDashboardPage()
    {
        Dashboard = new DashboardPage(Page);
        BudgetPage = new BudgetPage(Page);
        Budgets = new BudgetsApi(Context.APIRequest);
        Planned = new PlannedApi(Context.APIRequest);
    }

    /// <summary>17 days of December have passed and 15 are left, both with today.</summary>
    protected Task SetTodayAsync() => SetLocalNowAsync(2026, 12, 17);

    /// <summary>A cash expense at noon of the day (<c>2026-12-05</c>). Returns its id.</summary>
    protected Task<Guid> SpendAsync(decimal amount, Guid categoryId, string day = "2026-12-05", string currency = "BAM") =>
        Expenses.AddAsync(amount, categoryId, currency, date: $"{day}T12:00", paymentMethod: "Cash");
}
