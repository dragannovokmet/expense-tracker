namespace ExpenseTracker.Core.Expenses;

/// <summary>
/// How a payment method is written for the user, on the pages and in the exported file (US-CSV-01/AC11). The API
/// uses the names of <see cref="PaymentMethod"/>.
/// </summary>
public static class PaymentMethodLabels
{
    public static string Display(PaymentMethod method) => method switch
    {
        PaymentMethod.MobileWallet => "Mobile wallet",
        PaymentMethod.OnlineAccount => "Online account",
        PaymentMethod.BankTransfer => "Bank transfer",
        _ => method.ToString(),
    };
}
