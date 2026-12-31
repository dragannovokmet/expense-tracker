using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace ExpenseTracker.Web.Components;

/// <summary>
/// Gives the keyboard and the screen reader a new place when the element they were on is gone or was disabled. Called
/// after the render that shows the new place.
/// </summary>
public static class FocusExtensions
{
    /// <summary>Focuses the element, unless the user is on another one already (see <c>js/focus.js</c>).</summary>
    public static ValueTask FocusIfLostAsync(this IJSRuntime js, ElementReference element) =>
        js.InvokeVoidAsync("expenseTracker.focusIfLost", element);

    /// <summary>Focuses the title of the page (its <c>h1</c>), unless the user is on another element already.</summary>
    public static ValueTask FocusTitleIfLostAsync(this IJSRuntime js) =>
        js.InvokeVoidAsync("expenseTracker.focusTitleIfLost");
}
