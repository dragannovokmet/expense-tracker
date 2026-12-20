namespace ExpenseTracker.Web.Reports;

// The answer of GET /api/reports (see src/ExpenseTracker.Api/Reports/ReportModels.cs for the meaning of the fields).
public sealed record ReportResponse(string Period, DateOnly From, DateOnly To, IReadOnlyList<CurrencyReport> Currencies);

public sealed record CurrencyReport(
    string Currency,
    decimal Total,
    int Count,
    IReadOnlyList<CategoryLine> Categories,
    IReadOnlyList<AccountLine> Accounts);

public sealed record CategoryLine(
    Guid Id, string Name, string Color, bool IsArchived, decimal Amount, int Count, decimal Share);

/// <summary><c>Id</c> and <c>Name</c> are <c>null</c> for the expenses without an account ("No account").</summary>
public sealed record AccountLine(
    Guid? Id, string? Name, bool IsArchived, decimal Amount, int Count, decimal Share);

public sealed record ReportResult(ReportResponse? Report, string? Error);
