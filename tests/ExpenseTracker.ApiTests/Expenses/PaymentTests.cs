namespace ExpenseTracker.ApiTests.Expenses;

/// <summary>
/// US-EXP-02: payment method, account and card. The whole decision table is a unit test; here one row per
/// outcome proves that the rule is wired into the API (TC-EXP-031) and the stored values are right.
/// </summary>
public sealed class PaymentTests : ExpenseApiTestBase
{
    private string _food = null!;
    private string _uc = null!;
    private string _ucCard = null!;
    private string _inCard = null!;
    private string _airCash = null!;

    [SetUp]
    public async Task CreateAccountsAndCards()
    {
        _food = await CategoryIdAsync(Me, "Food");
        _uc = await AddOkAsync(Me, Bank(UniqueName("UC"), UcDomestic));
        var inAccount = await AddOkAsync(Me, Bank(UniqueName("IN"), InDomestic));
        _ucCard = await AddCardOkAsync(Me, _uc, Card("UC card", "4821"));
        _inCard = await AddCardOkAsync(Me, inAccount, Card("IN card", "1234"));
        _airCash = await AddOkAsync(Me, Online(UniqueName("AirCash"), "AirCash", "BAM"));
    }

    public enum AccountChoice
    {
        None,
        Bank,
        Online,
    }

    public enum CardChoice
    {
        None,
        OfTheAccount,
        OfAnotherAccount,
    }

    // TC-EXP-031 (API), decision table: one row per outcome. A null message means accepted.
    [TestCase("Cash", AccountChoice.None, CardChoice.None, null)]
    [TestCase("Cash", AccountChoice.Bank, CardChoice.None, CashMessage)]
    [TestCase("Cash", AccountChoice.Bank, CardChoice.OfTheAccount, CashMessage)]
    [TestCase("Card", AccountChoice.None, CardChoice.None, null)]
    [TestCase("Card", AccountChoice.Bank, CardChoice.OfTheAccount, null)]
    [TestCase("Card", AccountChoice.Online, CardChoice.None, null)]
    [TestCase("Card", AccountChoice.Bank, CardChoice.OfAnotherAccount, CardMismatchMessage)]
    [TestCase("MobileWallet", AccountChoice.Bank, CardChoice.OfTheAccount, null)]
    [TestCase("MobileWallet", AccountChoice.Bank, CardChoice.OfAnotherAccount, CardMismatchMessage)]
    [TestCase("OnlineAccount", AccountChoice.Online, CardChoice.None, null)]
    [TestCase("OnlineAccount", AccountChoice.Bank, CardChoice.OfTheAccount, null)]
    [TestCase("BankTransfer", AccountChoice.Bank, CardChoice.None, null)]
    [TestCase("BankTransfer", AccountChoice.Online, CardChoice.None, BankTransferMessage)]
    [TestCase("BankTransfer", AccountChoice.Bank, CardChoice.OfTheAccount, BankTransferMessage)]
    [TestCase("Other", AccountChoice.Bank, CardChoice.OfTheAccount, null)]
    [TestCase("Other", AccountChoice.None, CardChoice.None, null)]
    [TestCase("Other", AccountChoice.Bank, CardChoice.OfAnotherAccount, CardMismatchMessage)]
    public async Task Payment_method_account_and_card_follow_the_decision_table(
        string method, AccountChoice account, CardChoice card, string? message)
    {
        var accountId = account switch
        {
            AccountChoice.Bank => _uc,
            AccountChoice.Online => _airCash,
            _ => null,
        };
        var cardId = card switch
        {
            CardChoice.OfTheAccount => _ucCard,
            CardChoice.OfAnotherAccount => _inCard,
            _ => null,
        };

        var response = await AddExpenseAsync(Me, Body(_food, paymentMethod: method, accountId: accountId, cardId: cardId));

        if (message is null)
        {
            Assert.That(response.Status, Is.EqualTo(201), await response.TextAsync());
            var stored = (await StoredExpenseAsync(await IdAsync(response)))!;
            Assert.That(stored.PaymentMethod, Is.EqualTo(method));
            Assert.That(stored.AccountId?.ToString(), Is.EqualTo(accountId));
            Assert.That(stored.CardId?.ToString(), Is.EqualTo(cardId));
        }
        else
        {
            await AssertRejectedAsync(response, "paymentMethod", message);
            Assert.That(await CountExpensesAsync(Me), Is.Zero);
        }
    }

    // TC-EXP-029 (API and database part): a card without an account gives its account.
    [Test]
    public async Task A_card_without_an_account_is_stored_with_the_account_of_the_card()
    {
        var id = await AddExpenseOkAsync(Me, Body(_food, paymentMethod: "Card", cardId: _ucCard));

        var stored = (await StoredExpenseAsync(id))!;
        Assert.That(stored.AccountId?.ToString(), Is.EqualTo(_uc));
        Assert.That(stored.CardId?.ToString(), Is.EqualTo(_ucCard));
    }

    // TC-EXP-030 (API and database part): a card of another account on create; nothing is created.
    [Test]
    public async Task A_card_of_another_account_is_rejected_with_the_message_and_nothing_is_created()
    {
        var response = await AddExpenseAsync(Me, Body(_food, paymentMethod: "Card", accountId: _uc, cardId: _inCard));

        await AssertRejectedAsync(response, "paymentMethod", CardMismatchMessage);
        Assert.That(await CountExpensesAsync(Me), Is.Zero);
    }

    // TC-EXP-024 (API part): a card payment without account or card stays that way, nothing is guessed.
    [Test]
    public async Task A_card_payment_without_account_and_card_is_stored_without_them()
    {
        var id = await AddExpenseOkAsync(Me, Body(_food, paymentMethod: "Card"));

        var stored = (await StoredExpenseAsync(id))!;
        Assert.That(stored.AccountId, Is.Null);
        Assert.That(stored.CardId, Is.Null);
    }

    // TC-EXP-022 (API part): a cash expense with an account is rejected, and the control without one works.
    [Test]
    public async Task A_cash_expense_with_an_account_is_rejected_and_without_one_is_accepted()
    {
        var control = await AddExpenseAsync(Me, Body(_food, paymentMethod: "Cash"));
        var rejected = await AddExpenseAsync(Me, Body(_food, paymentMethod: "Cash", accountId: _uc));

        Assert.That(control.Status, Is.EqualTo(201));
        await AssertRejectedAsync(rejected, "paymentMethod", CashMessage);
        Assert.That(await CountExpensesAsync(Me), Is.EqualTo(1));
    }
}
