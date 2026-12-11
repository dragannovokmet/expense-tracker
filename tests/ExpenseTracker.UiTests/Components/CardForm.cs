using Microsoft.Playwright;

namespace ExpenseTracker.UiTests.Components;

/// <summary>The form for adding or changing a card, on the account details page.</summary>
public sealed class CardForm(IPage page)
{
    public ILocator Form => page.GetByTestId("card-form");
    public ILocator Name => page.GetByLabel("Card name");
    public ILocator Last4 => page.GetByLabel("Last 4 digits");
    public ILocator Type => page.GetByLabel("Card type");
    public ILocator Virtual => page.GetByLabel("Virtual card");
    public ILocator SaveButton => page.GetByTestId("card-save");
    public ILocator CancelButton => page.GetByTestId("card-cancel");
    public ILocator NameError => page.GetByTestId("card-name-error");
    public ILocator Last4Error => page.GetByTestId("card-last4-error");
    public ILocator FormError => page.GetByTestId("card-form-error");

    public async Task FillAsync(string name, string last4, string? type = null, bool? isVirtual = null)
    {
        await Name.FillAsync(name);
        await Last4.FillAsync(last4);

        if (type is not null)
        {
            await Type.SelectOptionAsync(type);
        }

        if (isVirtual is { } virtualCard)
        {
            await Virtual.SetCheckedAsync(virtualCard);
        }
    }
}
