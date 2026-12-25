using ExpenseTracker.Web.Expenses;

namespace ExpenseTracker.Web.Groups;

/// <summary>A group as the form sends it. <c>From</c> and <c>To</c> are dates such as <c>2026-11-01</c>, empty means none.</summary>
public sealed record GroupRequest(string Name, string Note, string From, string To);

/// <summary>A group in the list.</summary>
public sealed record GroupSummary(
    Guid Id,
    string Name,
    string Note,
    DateOnly? From,
    DateOnly? To,
    int ExpenseCount,
    IReadOnlyList<CurrencyTotal> Totals);

/// <summary>A group with all its expenses, newest first.</summary>
public sealed record GroupDetails(
    Guid Id,
    string Name,
    string Note,
    DateOnly? From,
    DateOnly? To,
    IReadOnlyList<ExpenseDetails> Expenses,
    IReadOnlyList<CurrencyTotal> Totals);

public sealed record GroupListResult(IReadOnlyList<GroupSummary> Groups, string? Error);

/// <summary>The outcome of loading one group: the group, or a message. <c>NotFound</c> means it does not exist.</summary>
public sealed record GroupResult(GroupDetails? Group, string? Error, bool NotFound = false);
