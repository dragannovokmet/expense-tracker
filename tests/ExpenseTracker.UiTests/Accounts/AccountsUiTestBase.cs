using ExpenseTracker.UiTests.Support;

namespace ExpenseTracker.UiTests.Accounts;

/// <summary>
/// Base class for the account tests: every test has its own signed-in user and sets its data up through the API
/// (<see cref="Accounts"/>), then checks the behavior under test in the UI.
/// </summary>
public abstract class AccountsUiTestBase : UiTestBase
{
    protected AccountsApi Accounts { get; private set; } = null!;

    [SetUp]
    public async Task SignInNewUser()
    {
        await CreateSignedInUserAsync();
        Accounts = new AccountsApi(Context.APIRequest);
    }
}
