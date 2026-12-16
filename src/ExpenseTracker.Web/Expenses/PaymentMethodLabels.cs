using ExpenseTracker.Core.Expenses;

namespace ExpenseTracker.Web.Expenses;

/// <summary>How a payment method is written for the user. The API uses the names of <see cref="PaymentMethod"/>.</summary>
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
