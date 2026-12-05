using ExpenseTracker.Web.Components;

namespace ExpenseTracker.UnitTests.Web.Components;

public class HealthStatusTextTests
{
    // Equivalence partitioning: the three words the health endpoint sends are shown as they are
    // (also surrounded by white space); everything else is "Unavailable".
    [Theory]
    [InlineData("Healthy", "Healthy")]
    [InlineData("Degraded", "Degraded")]
    [InlineData("Unhealthy", "Unhealthy")]
    [InlineData("  Healthy\n", "Healthy")]
    public void Known_words_are_shown(string body, string expected) =>
        Assert.Equal(expected, HealthStatusText.From(body));

    // Error guessing: what comes back when something other than the API answers.
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("<html><body>502 Bad Gateway</body></html>")]
    [InlineData("Internal Server Error")]
    [InlineData("healthy")]
    [InlineData("Healthy and well")]
    public void Anything_else_is_unavailable(string? body) =>
        Assert.Equal("Unavailable", HealthStatusText.From(body));
}
