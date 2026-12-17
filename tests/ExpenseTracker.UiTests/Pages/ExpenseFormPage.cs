using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Pages;

/// <summary>
/// Page object for the expense form. The same form is on the new expense page and, for changes, on the expense
/// details page (<c>/expenses/{id}</c>), so its locators are in one place. Fields are found by their label.
/// </summary>
public sealed class ExpenseFormPage(IPage page)
{
    public const string NewPath = "/expenses/new";

    public ILocator Heading => page.GetByTestId("new-expense-title");
    public ILocator Form => page.GetByTestId("expense-form");
    public ILocator Amount => page.GetByLabel("Amount");
    public ILocator Currency => page.GetByLabel("Currency");
    public ILocator DateAndTime => page.GetByLabel("Date and time");
    public ILocator Category => page.GetByLabel("Category");
    public ILocator PaymentMethod => page.GetByLabel("Payment method");
    public ILocator Account => page.GetByLabel("Account");
    public ILocator Card => page.GetByLabel("Card");
    public ILocator Merchant => page.GetByLabel("Merchant");
    public ILocator Description => page.GetByLabel("Description");
    public ILocator Note => page.GetByLabel("Note");
    public ILocator SaveButton => page.GetByTestId("save");
    public ILocator CancelButton => page.GetByTestId("cancel");

    public ILocator AmountError => page.GetByTestId("amount-error");
    public ILocator CurrencyError => page.GetByTestId("currency-error");
    public ILocator DateError => page.GetByTestId("date-error");
    public ILocator CategoryError => page.GetByTestId("category-error");
    public ILocator MerchantError => page.GetByTestId("merchant-error");
    public ILocator DescriptionError => page.GetByTestId("description-error");
    public ILocator NoteError => page.GetByTestId("note-error");
    public ILocator AccountError => page.GetByTestId("account-error");
    public ILocator CardError => page.GetByTestId("card-error");
    public ILocator FormError => page.GetByTestId("form-error");
    public ILocator ReloadButton => page.GetByTestId("reload");

    /// <summary>The option texts of a list (the first, "Choose a category" or "Not chosen", included).</summary>
    public static async Task<IReadOnlyList<string>> OptionsOfAsync(ILocator select) =>
        [.. (await select.Locator("option").AllTextContentsAsync()).Select(t => t.Trim())];

    public async Task GotoAsync()
    {
        await page.GotoAsync(NewPath);
        await Expect(Heading).ToBeVisibleAsync(new() { Timeout = Timeouts.AppLoad });
        await Expect(Form).ToBeVisibleAsync(new() { Timeout = Timeouts.AppLoad });
    }

    /// <summary>Fills the amount and picks the category by its name (the other fields keep their defaults).</summary>
    public async Task FillAsync(string amount, string category)
    {
        await Amount.FillAsync(amount);
        await Category.SelectOptionAsync(new SelectOptionValue { Label = category });
    }

    /// <summary>
    /// Pastes the text into the amount field with the clipboard and Ctrl+V. Typing and pasting are different events in the
    /// browser: the field stops a typed third decimal (and so does <c>FillAsync</c>, which acts like typing), but a pasted
    /// value arrives whole, so the rule of the form has to catch it when the form is saved.
    /// </summary>
    public async Task PasteAmountAsync(string text)
    {
        await page.Context.GrantPermissionsAsync(["clipboard-read", "clipboard-write"]);
        await page.EvaluateAsync("value => navigator.clipboard.writeText(value)", text);
        await Amount.ClearAsync();
        await Amount.FocusAsync();
        await page.Keyboard.PressAsync("ControlOrMeta+V");
        await Expect(Amount).ToHaveValueAsync(text);
    }

    /// <summary>Types the text key by key, like a user (unlike <c>FillAsync</c>, which sets a value in one step).</summary>
    public async Task TypeAmountAsync(string text)
    {
        await Amount.ClearAsync();
        await Amount.PressSequentiallyAsync(text);
    }
}
