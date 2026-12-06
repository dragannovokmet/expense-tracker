namespace ExpenseTracker.UiTests.Support;

public static class Timeouts
{
    /// <summary>
    /// The first load of the Blazor WebAssembly app can take longer than the 5 s of a normal Expect, and every
    /// test has a new browser context, so it always loads from scratch. Used only where a page is loaded.
    /// </summary>
    public const float AppLoad = 15_000;
}
