using Microsoft.Playwright;

namespace ExpenseTracker.UiTests.Support;

/// <summary>The test plan asks for a usable page on a phone: nothing may be off the side of the screen.</summary>
public static class ScreenWidth
{
    /// <summary>Measures the page and every scrolling box of a table: a table that only scrolls inside its box counts too.</summary>
    public static async Task AssertNothingWiderThanTheScreenAsync(this IPage page)
    {
        var overflow = await page.EvaluateAsync<string[]>(
            "() => [document.documentElement, ...document.querySelectorAll('.table-responsive')]" +
            ".filter(e => e.scrollWidth > e.clientWidth)" +
            ".map(e => `${e.tagName} ${e.querySelector('[data-testid]')?.dataset.testid}: ${e.scrollWidth} > ${e.clientWidth}`)");
        Assert.That(overflow, Is.Empty);
    }

    /// <summary>Scrolls to the element and checks that all of it is on the screen: Playwright calls a button off the side "visible".</summary>
    public static async Task AssertCanBeSeenWholeAsync(this ILocator element)
    {
        // To the middle: at the edge of the screen a part of a pixel can stay out, and the ratio is then 0.996 and not 1.
        // At once: Bootstrap scrolls smoothly, and what is measured next would still be moving.
        await element.EvaluateAsync("e => e.scrollIntoView({ block: 'center', behavior: 'instant' })");
        await Assertions.Expect(element).ToBeInViewportAsync(new() { Ratio = 1 });
    }

    /// <summary>
    /// On a phone a table is a list, and every cell has the name of its column in front. A long value must not squeeze
    /// that name into two lines ("Merc / hant").
    /// </summary>
    public static async Task AssertColumnNamesAreInOneLineAsync(this ILocator table)
    {
        // The name is drawn by CSS (::before), so it has no element of its own: the room it has is compared with the
        // room its text needs in one line. Its height says nothing, it is stretched to the height of the value.
        var names = await table.EvaluateAsync<ColumnName[]>("""
            table => [...table.querySelectorAll('td[data-label]:not(:empty)')].map(cell => {
                const style = getComputedStyle(cell, '::before');
                const context = document.createElement('canvas').getContext('2d');
                context.font = `${style.fontWeight} ${style.fontSize} ${style.fontFamily}`;
                return { text: cell.dataset.label, width: parseFloat(style.width), needed: context.measureText(cell.dataset.label).width };
            })
            """);
        Assert.That(names, Is.Not.Empty, "Check: the table must have cells with the name of their column.");
        Assert.That(names.Where(n => !(n.Width >= n.Needed - 1)).Select(n => $"{n.Text}: {n.Width} of {n.Needed} px"), Is.Empty);
    }

    private sealed class ColumnName
    {
        public string Text { get; set; } = string.Empty;

        public double Width { get; set; }

        public double Needed { get; set; }
    }
}
