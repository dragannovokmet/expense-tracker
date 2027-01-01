using System.Globalization;

namespace ExpenseTracker.Core.Planned;

/// <summary>
/// What may be done in a past, current or future month and in which state (US-PLN-02, US-PLN-04, US-PLN-05).
/// Every method returns the message of the refusal, or <c>null</c> when the operation is allowed.
/// </summary>
public static class PlanOperationRules
{
    public const string ClosedMonthMessage = "This month is closed.";
    public const string PaidInCurrentMonthMessage = "A paid item of the current month cannot be deleted.";
    public const string DeleteAllFutureOnlyMessage = "All items can be deleted only in a future month.";
    public const string AlreadyPaidMessage = "This item is already paid.";
    public const string SkippedMessage = "This item is skipped.";

    public static string? Add(MonthKind month) => month == MonthKind.Past ? ClosedMonthMessage : null;

    /// <summary>In a past month only the note can be changed (US-PLN-05/AC2, AC3). The state does not matter.</summary>
    /// <param name="month">The kind of the month of the item.</param>
    /// <param name="onlyNoteChanged">Every field except the note is the same as before.</param>
    public static string? Change(MonthKind month, bool onlyNoteChanged) =>
        month == MonthKind.Past && !onlyNoteChanged ? ClosedMonthMessage : null;

    public static string? Delete(MonthKind month, PlannedState state) => month switch
    {
        MonthKind.Past => ClosedMonthMessage,
        MonthKind.Current when state == PlannedState.Paid => PaidInCurrentMonthMessage,
        _ => null,
    };

    public static string? DeleteAll(MonthKind month) =>
        month == MonthKind.Future ? null : DeleteAllFutureOnlyMessage;

    /// <summary>
    /// Only items the user was asked about are deleted together (US-PLN-04/AC23, US-PLN-05/AC19). An item that was
    /// added after the question refuses the whole delete; one that is already gone does not matter.
    /// </summary>
    /// <param name="month">The month whose items are deleted.</param>
    /// <param name="existing">The items of the month now.</param>
    /// <param name="confirmed">The items the user saw in the question.</param>
    public static string? DeleteConfirmed(DateOnly month, IEnumerable<Guid> existing, IEnumerable<Guid> confirmed) =>
        existing.Except(confirmed).Any()
            ? $"An item was added to {MonthName(month)} in the meantime. Nothing was deleted."
            : null;

    /// <summary>Paying, skipping and undoing a skip are allowed in every month (US-PLN-02/AC8, AC9).</summary>
    public static PlanTransition Pay(PlannedState state) => state switch
    {
        PlannedState.Planned => new(PlannedState.Paid, null),
        PlannedState.Skipped => new(state, SkippedMessage),
        _ => new(state, AlreadyPaidMessage),
    };

    /// <summary>Skipping a skipped item changes nothing and is not an error (US-PLN-02/AC16).</summary>
    public static PlanTransition Skip(PlannedState state) => state == PlannedState.Paid
        ? new(state, AlreadyPaidMessage)
        : new(PlannedState.Skipped, null);

    /// <summary>Undoing the skip of a planned item changes nothing and is not an error (US-PLN-02/AC16).</summary>
    public static PlanTransition UndoSkip(PlannedState state) => state == PlannedState.Paid
        ? new(state, AlreadyPaidMessage)
        : new(PlannedState.Planned, null);

    /// <summary>Whether items can be copied into the target month (US-PLN-04/AC7, AC10 to AC12).</summary>
    /// <param name="kind">The kind of the target month.</param>
    /// <param name="target">The target month.</param>
    /// <param name="targetHasItems">The target month has at least one item, in any state.</param>
    /// <param name="replace">The request says that existing items may be deleted first.</param>
    public static string? Copy(MonthKind kind, DateOnly target, bool targetHasItems, bool replace)
    {
        if (kind == MonthKind.Past)
        {
            return ClosedMonthMessage;
        }

        // Also when the month has no items: a request to replace is refused outside a future month.
        if (replace)
        {
            return DeleteAll(kind);
        }

        return targetHasItems ? HasPlanMessage(target) : null;
    }

    /// <summary>For example "January 2027 already has a plan.".</summary>
    public static string HasPlanMessage(DateOnly month) => $"{MonthName(month)} already has a plan.";

    private static string MonthName(DateOnly month) => month.ToString("MMMM yyyy", CultureInfo.InvariantCulture);
}

/// <summary>The state after the operation; with an error it is the unchanged state.</summary>
public sealed record PlanTransition(PlannedState State, string? Error);
