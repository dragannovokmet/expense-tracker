using Microsoft.Playwright;

namespace ExpenseTracker.UiTests.Support;

/// <summary>Every request of one method to an address fails with a server error, and the API never sees it.</summary>
public static class FailedAnswer
{
    public static async Task OnAsync(IPage page, string method, string address)
    {
        var held = await HeldAnswer.OnAsync(page, method, address, 500, "{}");
        held.Release();
    }
}
