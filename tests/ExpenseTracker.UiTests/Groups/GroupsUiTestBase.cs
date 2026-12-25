using ExpenseTracker.UiTests.Pages;
using ExpenseTracker.UiTests.Support;

namespace ExpenseTracker.UiTests.Groups;

/// <summary>
/// Base class for the group tests: every test has its own signed-in user and sets its data up through the API.
/// </summary>
public abstract class GroupsUiTestBase : UiTestBase
{
    protected GroupsApi Groups { get; private set; } = null!;

    protected GroupsPage List { get; private set; } = null!;

    protected GroupFormPage Form { get; private set; } = null!;

    protected GroupPage Group { get; private set; } = null!;

    protected AddExpensesPage Choose { get; private set; } = null!;

    [SetUp]
    public async Task SignInNewUser()
    {
        await CreateSignedInUserAsync();
        Groups = new GroupsApi(Context.APIRequest);
        List = new GroupsPage(Page);
        Form = new GroupFormPage(Page);
        Group = new GroupPage(Page);
        Choose = new AddExpensesPage(Page);
    }

    /// <summary>An expense with a fixed date in the past, added through the API.</summary>
    protected async Task<Guid> SpendAsync(
        decimal amount, int day = 10, string currency = "BAM", string category = "Food", string? merchant = null)
    {
        var categoryId = (await new CategoriesApi(Context.APIRequest).FindAsync(category)).Id;

        return await new ExpensesApi(Context.APIRequest).AddAsync(
            amount, categoryId, currency, $"2026-11-{day:00}T12:00", "Cash", merchant: merchant);
    }

    protected Task<Guid> BingoAsync() => SpendAsync(35.58m, 11, merchant: "Bingo");

    protected Task<Guid> PharmacyAsync() => SpendAsync(25.00m, 12, category: "Health", merchant: "Pharmacy");

    protected string Address(string path) => $"{TestSettings.WebBaseUrl}{path}";
}
