using ExpenseTracker.Api.Expenses;

namespace ExpenseTracker.Api.Groups;

/// <summary>
/// Request to add or change a group. Only the name is required. <c>From</c> and <c>To</c> are dates such as
/// <c>2026-11-01</c>. A change sends every field again: one that is left out is cleared.
/// </summary>
public sealed record GroupRequest(string? Name, string? Note, string? From, string? To);

/// <param name="Totals">The sum per currency of the expenses of the group; currencies are never added together.</param>
public sealed record GroupResponse(
    Guid Id,
    string Name,
    string Note,
    DateOnly? From,
    DateOnly? To,
    int ExpenseCount,
    IReadOnlyList<CurrencyTotal> Totals);

/// <param name="Expenses">All of them, newest first.</param>
/// <param name="Totals">The sum per currency of <paramref name="Expenses"/>.</param>
public sealed record GroupDetailsResponse(
    Guid Id,
    string Name,
    string Note,
    DateOnly? From,
    DateOnly? To,
    IReadOnlyList<ExpenseResponse> Expenses,
    IReadOnlyList<CurrencyTotal> Totals);

public sealed record AddGroupExpensesRequest(IReadOnlyList<Guid>? ExpenseIds);
