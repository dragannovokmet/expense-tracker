using Microsoft.Playwright;

namespace ExpenseTracker.UiTests.Support;

/// <summary>Pastes text the way a user does, in every browser.</summary>
public static class Pasting
{
    /// <summary>
    /// Replaces the value of the field with a pasted text. Typing and pasting are different events in the browser, and
    /// <c>FillAsync</c> acts like typing. The text is copied with the keyboard from a temporary field: only Chromium lets
    /// a test write to the clipboard directly.
    /// </summary>
    public static async Task PasteAsync(this ILocator field, string text)
    {
        var page = field.Page;
        await page.EvaluateAsync(
            """
            text => {
                const source = document.createElement('textarea');
                source.id = 'paste-source';
                source.value = text;
                document.body.append(source);
                source.focus();
                source.select();
            }
            """, text);
        await page.Keyboard.PressAsync("ControlOrMeta+C");
        await page.EvaluateAsync("() => document.getElementById('paste-source').remove()");

        await field.ClearAsync();
        await field.FocusAsync();
        await page.Keyboard.PressAsync("ControlOrMeta+V");
        await Assertions.Expect(field).ToHaveValueAsync(text);
    }
}
