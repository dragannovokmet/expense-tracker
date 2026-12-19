namespace ExpenseTracker.Api.Reports;

/// <summary>
/// The report of a period (US-REP-01 to US-REP-02). <c>Period</c> is <c>day</c>, <c>week</c> or <c>month</c>;
/// <c>From</c> and <c>To</c> are the first and the last local day of the period, both included. A currency with no
/// expenses in the period is not listed, so a period without expenses has no currencies. Currencies are never
/// added together and come in the order of their ISO code.
/// </summary>
public sealed record ReportResponse(string Period, DateOnly From, DateOnly To, IReadOnlyList<CurrencyReport> Currencies);

/// <param name="Total">The sum of all expenses of the currency in the period.</param>
/// <param name="Count">The number of expenses of the currency in the period.</param>
/// <param name="Categories">The categories with expenses, the largest amount first.</param>
/// <param name="Accounts">The accounts with expenses, the largest amount first; "No account" is last.</param>
public sealed record CurrencyReport(
    string Currency,
    decimal Total,
    int Count,
    IReadOnlyList<CategoryLine> Categories,
    IReadOnlyList<AccountLine> Accounts);

/// <param name="Share">Percent of the total of the currency, one decimal, half up. A positive amount below 0.05% is 0.0.</param>
public sealed record CategoryLine(
    Guid Id, string Name, string Color, bool IsArchived, decimal Amount, int Count, decimal Share);

/// <param name="Id"><c>null</c> for the expenses without an account (shown as "No account"); then <c>Name</c> is <c>null</c> too.</param>
public sealed record AccountLine(
    Guid? Id, string? Name, bool IsArchived, decimal Amount, int Count, decimal Share);
