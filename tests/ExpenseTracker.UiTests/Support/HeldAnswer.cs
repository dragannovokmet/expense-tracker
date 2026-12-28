using Microsoft.Playwright;

namespace ExpenseTracker.UiTests.Support;

/// <summary>
/// Answers every request of one method to an address with an error, but only after it is released. For what happens on
/// the page while a change is running, for example when the user goes to another month.
/// </summary>
public sealed class HeldAnswer
{
    private readonly TaskCompletionSource asked = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource released = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Done when the page has sent the request. With a limit: a page that sends none must fail the test, not hang it.</summary>
    public Task Asked => asked.Task.WaitAsync(TimeSpan.FromMilliseconds(Timeouts.AppLoad));

    public void Release() => released.TrySetResult();

    public static async Task<HeldAnswer> OnAsync(IPage page, string method, string address, int status, string body)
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
            await route.FulfillAsync(new() { Status = status, Body = body, ContentType = "application/json" });
        });

        return held;
    }
}
