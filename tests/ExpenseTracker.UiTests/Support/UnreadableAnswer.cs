using Microsoft.Playwright;

namespace ExpenseTracker.UiTests.Support;

/// <summary>
/// The real answer of the API with an encoding that does not exist (<c>charset=bogus</c>), so the app cannot read it.
/// Another kind of failure than an error status or an answer that is not JSON: reading it throws a different exception.
/// </summary>
public sealed class UnreadableAnswer
{
    /// <summary>Until <c>false</c>, answers cannot be read. After that the requests go to the API as usual.</summary>
    public bool Active { get; set; } = true;

    public static async Task<UnreadableAnswer> OnAsync(IPage page, string address)
    {
        var unreadable = new UnreadableAnswer();
        await page.RouteAsync(url => url.Contains(address), async route =>
        {
            if (!unreadable.Active)
            {
                await route.ContinueAsync();
                return;
            }

            var answer = await route.FetchAsync();
            await route.FulfillAsync(new()
            {
                Response = answer,
                Headers = new Dictionary<string, string>(answer.Headers) { ["content-type"] = "application/json; charset=bogus" },
            });
        });

        return unreadable;
    }
}
