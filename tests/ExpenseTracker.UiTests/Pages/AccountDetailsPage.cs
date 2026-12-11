using ExpenseTracker.UiTests.Components;
using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Pages;

/// <summary>Page object for the details of one account: its data, its cards and what can be done with them.</summary>
public sealed class AccountDetailsPage(IPage page)
{
    public static string PathOf(Guid id) => $"/accounts/{id}";

    public ILocator Title => page.GetByTestId("account-title");
    public ILocator NotFound => page.GetByTestId("account-not-found");
    public ILocator Archived => page.GetByTestId("account-archived");
    public ILocator Type => page.GetByTestId("account-type");
    public ILocator Currency => page.GetByTestId("account-currency");
    public ILocator Bank => page.GetByTestId("account-bank");
    public ILocator Country => page.GetByTestId("account-country");
    public ILocator Provider => page.GetByTestId("account-provider");
    public ILocator Number => page.GetByTestId("account-number");
    public ILocator RevealButton => page.GetByTestId("reveal-number");
    public ILocator HideButton => page.GetByTestId("hide-number");

    public ILocator EditButton => page.GetByTestId("edit-account");
    public ILocator ArchiveButton => page.GetByTestId("archive-account");
    public ILocator RestoreButton => page.GetByTestId("restore-account");
    public ILocator DeleteButton => page.GetByTestId("delete-account");
    public ILocator ActionError => page.GetByTestId("action-error");
    public ILocator ArchiveInsteadButton => page.GetByTestId("archive-instead");

    public ILocator CardRows => page.GetByTestId("card-row");
    public ILocator CardsEmpty => page.GetByTestId("cards-empty");
    public ILocator AddCardButton => page.GetByTestId("add-card");

    public AccountFormPage Form { get; } = new(page);
    public CardForm CardForm { get; } = new(page);
    public ConfirmDialog Dialog { get; } = new(page);

    /// <summary>The row of the card whose summary contains this text, for example "Visa · Debit · ****1234".</summary>
    public ILocator CardRow(string summary) =>
        CardRows.Filter(new() { Has = page.GetByTestId("card-summary").GetByText(summary, new() { Exact = true }) });

    public async Task GotoAsync(Guid id)
    {
        await page.GotoAsync(PathOf(id));
        await Expect(Title).ToBeVisibleAsync(new() { Timeout = Timeouts.AppLoad });
    }

    /// <summary>Adds a card through the form and waits until the form has closed (the card is saved).</summary>
    public async Task AddCardAsync(string name, string last4, string? type = null, bool? isVirtual = null)
    {
        await AddCardButton.ClickAsync();
        await CardForm.FillAsync(name, last4, type, isVirtual);
        await CardForm.SaveButton.ClickAsync();
        await Expect(CardForm.Form).ToHaveCountAsync(0);
    }
}
