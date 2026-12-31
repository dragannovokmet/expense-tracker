using System.Globalization;

using ExpenseTracker.SampleData;

// Registers a new user and gives them three months of invented expenses, with accounts, cards, budgets, a plan and a
// group. For exploratory sessions (docs/exploratory/README.md). The API has to be running.
//   dotnet run --project tools/ExpenseTracker.SampleData              the same data all day
//   dotnet run --project tools/ExpenseTracker.SampleData -- 7         other data (the seed is 7)

const string Password = "Sample1234";

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

var seed = 1;
if (args.Length > 1 || (args.Length == 1 && !int.TryParse(args[0], out seed)))
{
    Console.Error.WriteLine("Usage: dotnet run --project tools/ExpenseTracker.SampleData [-- <seed>]. The seed is a whole number.");
    return 2;
}

var time = TimeProvider.System;
var baseUrl = Environment.GetEnvironmentVariable("API_BASE_URL") ?? "http://localhost:5180";
var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Sarajevo");
var now = TimeZoneInfo.ConvertTime(time.GetUtcNow(), zone);

using var http = new HttpClient { BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/") };

// A new user every time: a repeated run never mixes with the notes and the data of an earlier session.
var email = $"sample-{now:yyyyMMdd-HHmmss}@example.com";

try
{
    var expenses = await new SampleUser(new ApiClient(http), seed, DateOnly.FromDateTime(now.DateTime)).CreateAsync(email, Password);

    Console.WriteLine($"Email:    {email}");
    Console.WriteLine($"Password: {Password}");
    Console.WriteLine($"Seed:     {seed}");
    Console.WriteLine($"Expenses: {expenses.Count}");
    Console.WriteLine();

    // Added up here from what was sent, not read from the app, so the reports can be compared with it.
    Console.WriteLine("Expected totals (compare with Reports, Month):");
    foreach (var month in expenses.GroupBy(e => e.Date.ToString("yyyy-MM")))
    {
        var totals = month.GroupBy(e => e.Currency).OrderBy(c => c.Key, StringComparer.Ordinal)
            .Select(c => $"{(c.Key == "BAM" ? "KM" : c.Key)} {c.Sum(e => e.Amount):N2} ({c.Count()})");
        Console.WriteLine($"  {month.Key}: {string.Join(", ", totals)}");
    }

    return 0;
}
catch (HttpRequestException ex)
{
    Console.Error.WriteLine($"The API at {baseUrl} does not answer. Start the app first (README, Use the app by hand). {ex.Message}");
    return 1;
}
catch (SampleDataException ex)
{
    Console.Error.WriteLine($"The data is not complete. The user {email} may have a part of it. {ex.Message}");
    return 1;
}