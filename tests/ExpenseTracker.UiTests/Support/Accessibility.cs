using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;

using Microsoft.Playwright;

namespace ExpenseTracker.UiTests.Support;

/// <summary>The automatic accessibility check that every page is measured with (risk R12).</summary>
public static class Accessibility
{
    // The rules of the test plan (5.1): WCAG 2.1 level A and AA.
    private static readonly string[] Wcag21AaTags = ["wcag2a", "wcag2aa", "wcag21a", "wcag21aa"];

    /// <summary>Runs axe on what is on the screen now; <paramref name="state"/> names that state in the failure message.</summary>
    public static async Task AssertNoAccessibilityViolationsAsync(this IPage page, string state)
    {
        // axe must see the final colors, not a moment of a color transition (a button under the mouse fades for
        // 0.15 s). With reduced motion, Bootstrap switches those transitions off.
        // The setting stays on the page until the test ends. A test that measures in the middle of a flow and then
        // checks transitions or animations has to turn it off again (ReducedMotion.NoPreference).
        await page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });

        var result = await page.RunAxe(new AxeRunOptions { RunOnly = new RunOnlyOptions { Type = "tag", Values = [.. Wcag21AaTags] } });

        var report = result.Violations
            .Select(v => $"{v.Id} ({v.Impact}): {v.Help}; elements: {string.Join(" | ", v.Nodes.Select(n => $"{n.Html} {n.Any.FirstOrDefault()?.Message}"))}");
        Assert.That(report, Is.Empty, $"Accessibility violations on: {state}");
    }
}
