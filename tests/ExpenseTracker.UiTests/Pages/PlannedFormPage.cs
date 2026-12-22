using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Pages;

/// <summary>
/// Page object for the form of a planned item, on <c>/planned/new</c> and <c>/planned/{id}</c>. Fields are found by
/// their label.
/// </summary>
public sealed class PlannedFormPage(IPage page)
{
    public ILocator Form => page.GetByTestId("planned-form");
    public ILocator Month => page.GetByTestId("planned-form-month");
    public ILocator Description => page.GetByLabel("Description");
    public ILocator Amount => page.GetByLabel("Amount");
    public ILocator Currency => page.GetByLabel("Currency");
    public ILocator Category => page.GetByLabel("Category");
    public ILocator ExpectedDate => page.GetByLabel("Expected date");
    public ILocator PaymentMethod => page.GetByLabel("Payment method");
    public ILocator Account => page.GetByLabel("Account");
    public ILocator Card => page.GetByLabel("Card");
    public ILocator Note => page.GetByLabel("Note");
    public ILocator SaveButton => page.GetByTestId("save");
    public ILocator CancelButton => page.GetByTestId("cancel");

    public ILocator DescriptionError => page.GetByTestId("description-error");
    public ILocator AmountError => page.GetByTestId("amount-error");
    public ILocator CategoryError => page.GetByTestId("category-error");
    public ILocator DateError => page.GetByTestId("date-error");
    public ILocator FormError => page.GetByTestId("form-error");
    public ILocator ReloadButton => page.GetByTestId("reload");
    public ILocator LoadError => page.GetByTestId("planned-form-load-error");
    public ILocator RetryButton => page.GetByTestId("planned-form-retry");

    public static string NewAddress(string month) => $"/planned/new?month={month}";

    public static string AddressOf(Guid id) => $"/planned/{id}";

    public async Task GotoNewAsync(string month) => await OpenAsync(NewAddress(month));

    public async Task GotoAsync(Guid id) => await OpenAsync(AddressOf(id));

    public Task ShownAsync() => Expect(Form).ToBeVisibleAsync(new() { Timeout = Timeouts.AppLoad });

    /// <summary>Fills what every item needs; the other fields keep their values.</summary>
    public async Task FillAsync(string description, string amount, string category)
    {
        await Description.FillAsync(description);
        await Amount.FillAsync(amount);
        await ChooseAsync(Category, category);
    }

    public static Task ChooseAsync(ILocator select, string label) =>
        select.SelectOptionAsync(new SelectOptionValue { Label = label });

    /// <summary>Pastes into the amount field, which stops a typed third decimal but not a pasted one.</summary>
    public Task PasteAmountAsync(string text) => new ExpenseFormPage(page).PasteAmountAsync(text);

    private async Task OpenAsync(string address)
    {
        await page.GotoAsync(address);
        await ShownAsync();
    }
}
