using Microsoft.Playwright;

namespace ExpenseTracker.ApiTests.Accounts;

/// <summary>US-AUTH-04 for cards: a user adds cards to, and changes cards of, their own accounts only.</summary>
public sealed class CardAccessTests : AccountApiTestBase
{
    // TC-ACC-074, decision table: every card operation works on the user's own account and card (control)
    // and answers 404 for another user's bank account, online account and card, which stay as they were.
    [Test]
    public async Task Another_users_accounts_and_cards_cannot_be_used_for_cards()
    {
        var other = await NewUserAsync();
        var ownAccount = await AddOkAsync(Me, Bank(UniqueName(), UcDomestic));
        var ownCard = await AddCardOkAsync(Me, ownAccount, Card("Own", "1111"));
        var foreignBank = await AddOkAsync(other, Bank(UniqueName(), UcDomestic));
        var foreignOnline = await AddOkAsync(other, Online(UniqueName()));
        var foreignCard = await AddCardOkAsync(other, foreignBank, Card("Foreign", "2222"));
        var before = await StoredCardAsync(foreignCard);

        Assert.That((await AddCardAsync(Me, ownAccount, Card("Added", "3333"))).Status, Is.EqualTo(201));
        Assert.That((await ChangeCardAsync(Me, ownCard, Card("Own renamed", "1111", "Debit"))).Status, Is.EqualTo(200));
        Assert.That((await CardActionAsync(Me, ownCard, "archive")).Status, Is.EqualTo(204));
        Assert.That((await CardActionAsync(Me, ownCard, "restore")).Status, Is.EqualTo(204));
        Assert.That((await Me.Api.DeleteAsync($"/api/cards/{ownCard}")).Status, Is.EqualTo(204));

        var attempts = new Dictionary<string, IAPIResponse>
        {
            ["add to a bank account"] = await AddCardAsync(Me, foreignBank, Card("Intruder", "3333")),
            ["add to an online account"] = await AddCardAsync(Me, foreignOnline, Card("Intruder", "3333")),
            ["edit"] = await ChangeCardAsync(Me, foreignCard, Card("Taken over", "2222", "Debit")),
            ["archive"] = await CardActionAsync(Me, foreignCard, "archive"),
            ["restore"] = await CardActionAsync(Me, foreignCard, "restore"),
            ["delete"] = await Me.Api.DeleteAsync($"/api/cards/{foreignCard}"),
        };

        Assert.Multiple(() =>
        {
            foreach (var (operation, response) in attempts)
            {
                Assert.That(response.Status, Is.EqualTo(404), operation);
            }
        });
        Assert.That(await StoredCardAsync(foreignCard), Is.EqualTo(before), "The foreign card is unchanged.");
        Assert.That(await CountCardsAsync(foreignBank), Is.EqualTo(1));
        Assert.That(await CountCardsAsync(foreignOnline), Is.Zero);
    }

    // TC-ACC-074: the owner check comes before validation, so an invalid change of another user's card
    // answers 404 without field errors, and an invalid card for another user's account does too.
    [Test]
    public async Task Invalid_card_requests_for_another_users_resources_answer_404_without_field_errors()
    {
        var other = await NewUserAsync();
        var foreignAccount = await AddOkAsync(other, Bank(UniqueName(), UcDomestic));
        var foreignCard = await AddCardOkAsync(other, foreignAccount, Card("Foreign", "2222"));

        var change = await ChangeCardAsync(Me, foreignCard, Card("", "12"));
        var add = await AddCardAsync(Me, foreignAccount, Card("", "12"));

        Assert.That(change.Status, Is.EqualTo(404));
        Assert.That(add.Status, Is.EqualTo(404));
        Assert.That(await change.TextAsync(), Does.Not.Contain("errors"));
        Assert.That(await add.TextAsync(), Does.Not.Contain("errors"));
    }
}
