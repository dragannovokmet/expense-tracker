using ExpenseTracker.UiTests.Expenses;
using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

namespace ExpenseTracker.UiTests.Budgets;

/// <summary>
/// Base class for the budget tests. Every test has its own signed-in user, sets budgets and expenses up through the
/// API, sets the clock of the browser to the "today" it needs and checks the page. The server refuses expenses in its
/// own future and its clock is the real one: the latest expense of these tests is of 1 November 2026, so they need a
/// real date after it (true since they were written, on 2026-12-21).
/// </summary>
public abstract class BudgetUiTestBase : ExpensesUiTestBase
{
    protected BudgetPage Budget { get; private set; } = null!;
    protected BudgetsApi Budgets { get; private set; } = null!;

    [SetUp]
    public void CreateBudgetPage()
    {
        Budget = new BudgetPage(Page);
        Budgets = new BudgetsApi(Context.APIRequest);
    }

    /// <summary>A cash expense of the category, dated at noon of the day (<c>2026-10-05</c>).</summary>
    protected Task SpendAsync(decimal amount, Guid categoryId, string day, string currency = "BAM") =>
        Expenses.AddAsync(amount, categoryId, currency, date: $"{day}T12:00", paymentMethod: "Cash");
}
