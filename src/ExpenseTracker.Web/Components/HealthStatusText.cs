namespace ExpenseTracker.Web.Components;

/// <summary>
/// Turns the answer of <c>GET /health</c> into the text shown in the footer. The API answers with one of three
/// words (also when it is unhealthy: status 503 with the body "Unhealthy"). Anything else, such as the HTML page
/// of a proxy or an error page, is not a health report and must not end up on the screen.
/// </summary>
public static class HealthStatusText
{
    public const string Unavailable = "Unavailable";

    public static string From(string? body) => body?.Trim() switch
    {
        "Healthy" => "Healthy",
        "Degraded" => "Degraded",
        "Unhealthy" => "Unhealthy",
        _ => Unavailable,
    };
}
