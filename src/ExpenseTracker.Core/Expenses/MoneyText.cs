using System.Globalization;

using ExpenseTracker.Core.Accounts;

namespace ExpenseTracker.Core.Expenses;

/// <summary>
/// How an amount is written on a page: the currency first, two decimals, a comma between thousands and a point before
/// the decimals (<c>KM 1,234.50</c>). The expense list, the reports and the budget use this one format
/// (US-REP-01/AC21). Until localization (Phase 5) it is the same in every language. It is not an input format: the
/// amount field does not accept the thousands separator (US-EXP-01/AC18).
/// </summary>
public static class MoneyText
{
    public static string Format(decimal amount, string currency) =>
        $"{CurrencyLabels.Display(currency)} {amount.ToString("N2", CultureInfo.InvariantCulture)}";
}
