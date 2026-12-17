using ExpenseTracker.UiTests.Support;

namespace ExpenseTracker.UiTests.Expenses;

/// <summary>
/// Base class for the expense tests: every test has its own signed-in user and sets its data up through the API
/// (<see cref="Expenses"/>, <see cref="Accounts"/>, <see cref="Categories"/>), then checks the behavior under test in the UI.
/// </summary>
public abstract class ExpensesUiTestBase : UiTestBase
{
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

    /// <summary>The id of one of the predefined categories of the user (Food, Fuel, ...).</summary>
    protected async Task<Guid> CategoryIdAsync(string name) => (await Categories.FindAsync(name)).Id;
}
