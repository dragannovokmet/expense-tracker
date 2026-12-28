using Microsoft.Playwright;

namespace ExpenseTracker.UiTests.Support;

/// <summary>
/// Holds every request of one method to an address until it is released. Then it gets the given answer, or goes to the
/// real API. For what happens on the page while a change is running, for example when the user goes to another month.
/// </summary>
public sealed class HeldAnswer
{
    private readonly TaskCompletionSource asked = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource released = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Done when the page has sent the request. With a limit: a page that sends none must fail the test, not hang it.</summary>
    public Task Asked => asked.Task.WaitAsync(TimeSpan.FromMilliseconds(Timeouts.AppLoad));

    public void Release() => released.TrySetResult();

    /// <summary>After the release the request gets this answer, and the API never sees it.</summary>
    public static Task<HeldAnswer> OnAsync(IPage page, string method, string address, int status, string body) =>
        HoldAsync(page, method, address,
            route => route.FulfillAsync(new() { Status = status, Body = body, ContentType = "application/json" }));

    /// <summary>After the release the request goes to the API, so the change is really made.</summary>
    public static Task<HeldAnswer> OfApiAsync(IPage page, string method, string address) =>
        HoldAsync(page, method, address, route => route.ContinueAsync());

    private static async Task<HeldAnswer> HoldAsync(IPage page, string method, string address, Func<IRoute, Task> answer)
    {
        var held = new HeldAnswer();
        await page.RouteAsync(url => url.Contains(address), async route =>
        {
            if (route.Request.Method != method)
            {
                await route.FallbackAsync();
                return;
            }

            held.asked.TrySetResult();
            await held.released.Task;
            await answer(route);
        });

        return held;
    }
}
