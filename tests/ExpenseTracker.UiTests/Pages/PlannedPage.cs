using System.Text.RegularExpressions;

using ExpenseTracker.UiTests.Components;
using ExpenseTracker.UiTests.Support;

using Microsoft.Playwright;

using static Microsoft.Playwright.Assertions;

namespace ExpenseTracker.UiTests.Pages;

/// <summary>One planned item on the page.</summary>
public sealed class PlannedRow(ILocator row)
{
    public ILocator Amount => row.GetByTestId("planned-amount");
    public ILocator Paid => row.GetByTestId("planned-paid");
    public ILocator Difference => row.GetByTestId("planned-difference");
    public ILocator State => row.GetByTestId("planned-state");
    public ILocator Skip => row.GetByTestId("planned-skip");
    public ILocator UndoSkip => row.GetByTestId("planned-undo-skip");
    public ILocator Delete => row.GetByTestId("planned-delete");
    public ILocator Pay => row.GetByTestId("planned-pay");
}

/// <summary>The sums of one currency.</summary>
public sealed class PlannedTotalRow(ILocator row)
{
    public ILocator Planned => row.GetByTestId("planned-total-planned");
    public ILocator Paid => row.GetByTestId("planned-total-paid");
    public ILocator StillToPay => row.GetByTestId("planned-total-left");
}

/// <summary>Choosing the items to copy to the next month.</summary>
public sealed class PlannedCopyPanel(IPage page)
{
    /// <summary>The button of the plan that opens the panel.</summary>
    public ILocator Open => page.GetByTestId("planned-copy");

    public ILocator Panel => page.GetByTestId("copy-panel");
    public ILocator Items => page.GetByTestId("copy-item");
    public ILocator SelectAll => page.GetByTestId("copy-select-all");
    public ILocator Confirm => page.GetByTestId("copy-confirm");
    public ILocator Cancel => page.GetByTestId("copy-cancel");
    public ILocator Error => page.GetByTestId("copy-error");
    public ILocator HasPlanMessage => page.GetByTestId("copy-has-plan-message");
    public ILocator EditExisting => page.GetByTestId("copy-edit-existing");
    public ILocator Replace => page.GetByTestId("copy-replace");

    /// <summary>The checkbox of an item: its label starts with the description.</summary>
    public ILocator Item(string description) =>
        Panel.GetByRole(AriaRole.Checkbox, new() { NameRegex = new Regex($"^{Regex.Escape(description)} ·") });
}

/// <summary>Page object for the planned expenses. It offers locators and actions; assertions are in the tests.</summary>
public sealed class PlannedPage(IPage page)
{
    public const string Path = "/planned";

    public ILocator Title => page.GetByTestId("planned-title");
    public ILocator Month => page.GetByTestId("planned-month");
    public ILocator Previous => page.GetByTestId("planned-previous");
    public ILocator Next => page.GetByTestId("planned-next");
    public ILocator Results => page.GetByTestId("planned-results");
    public ILocator EmptyMessage => page.GetByTestId("planned-empty");
    public ILocator Warnings => page.GetByTestId("planned-warning");
    public ILocator NotCompared => page.GetByTestId("planned-not-compared");
    public ILocator LoadError => page.GetByTestId("planned-error");
    public ILocator RetryButton => page.GetByTestId("planned-retry");
    public ILocator AddLink => page.GetByTestId("planned-add");
    public ILocator Notice => page.GetByTestId("planned-notice");
    public ILocator ActionError => page.GetByTestId("planned-action-error");
    public ILocator DeleteAll => page.GetByTestId("planned-delete-all");
    public ConfirmDialog Dialog { get; } = new(page);
    public PlannedCopyPanel Copy { get; } = new(page);

    public ILocator EditLink(string description) =>
        page.GetByRole(AriaRole.Link, new() { Name = $"Edit {description}", Exact = true });

    /// <summary>The descriptions of the items, in the order on the screen.</summary>
    public ILocator Descriptions => page.GetByTestId("planned-description");

    public PlannedRow Row(string description) => new(page.GetByTestId("planned-row")
        .Filter(new() { Has = page.GetByText(description, new() { Exact = true }) }));

    /// <summary>The sums of a currency as it is written on the page (<c>KM</c>, <c>EUR</c>).</summary>
    public PlannedTotalRow Total(string currency) => new(page.GetByTestId("planned-total")
        .Filter(new() { Has = page.GetByRole(AriaRole.Rowheader, new() { Name = currency, Exact = true }) }));

    /// <summary>Opens the plan of the month, or of the current one, and waits until it is shown.</summary>
    public async Task GotoAsync(string? month = null)
    {
        await OpenAsync(month is null ? Path : $"{Path}?month={month}");
        await ShownAsync();
    }

    /// <summary>Opens an address and waits for the title only, for tests where the plan is not expected to appear.</summary>
    public async Task OpenAsync(string address = Path)
    {
        await page.GotoAsync(address);
        await Expect(Title).ToBeVisibleAsync(new() { Timeout = Timeouts.AppLoad });
    }

    /// <summary>Waits until a plan is on the screen and no other month is loading.</summary>
    public Task ShownAsync() =>
        Expect(Results).ToHaveAttributeAsync("aria-busy", "false", new() { Timeout = Timeouts.AppLoad });

    /// <summary>Waits until the month is on the screen and the page accepts clicks again.</summary>
    public async Task ShowsAsync(string month)
    {
        await Expect(Month).ToHaveTextAsync(month, new() { Timeout = Timeouts.AppLoad });
        await ShownAsync();
    }
}
