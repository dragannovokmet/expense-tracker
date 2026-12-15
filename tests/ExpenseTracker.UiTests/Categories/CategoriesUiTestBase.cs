using ExpenseTracker.UiTests.Support;

namespace ExpenseTracker.UiTests.Categories;

/// <summary>
/// Base class for the category tests: every test has its own signed-in user, who starts with the predefined
/// categories, and sets its data up through the API (<see cref="Categories"/>).
/// </summary>
public abstract class CategoriesUiTestBase : UiTestBase
{
    protected CategoriesApi Categories { get; private set; } = null!;

    [SetUp]
    public async Task SignInNewUser()
    {
        await CreateSignedInUserAsync();
        Categories = new CategoriesApi(Context.APIRequest);
    }
}
