namespace ExpenseTracker.ApiTests.Accounts;

/// <summary>US-ACC-03/AC12-AC14: archive, restore and delete cards.</summary>
public sealed class CardLifecycleTests : AccountApiTestBase
{
    private static async Task<List<string?>> OfferedForNewExpenseAsync(TestUser user, string accountId)
    {
        var response = await user.Api.GetAsync("/api/cards/for-new-expense");
        Assert.That(response.Status, Is.EqualTo(200));

        using var json = System.Text.Json.JsonDocument.Parse(await response.TextAsync());
        return [.. json.RootElement.EnumerateArray()
            .Where(card => card.GetProperty("accountId").GetString() == accountId)
            .Select(card => card.GetProperty("last4").GetString())];
    }

    // TC-ACC-045, state transition: active -> archived -> active, and delete from both states.
    [Test]
    public async Task Card_can_be_archived_restored_and_deleted_from_either_state()
    {
        var account = await AddOkAsync(Me, Bank(UniqueName(), UcDomestic));
        var card = await AddCardOkAsync(Me, account, Card("Visa", "4821"));

        var archive = await CardActionAsync(Me, card, "archive");
        var archived = (await StoredCardAsync(card))!.IsArchived;
        var restore = await CardActionAsync(Me, card, "restore");
        var restored = (await StoredCardAsync(card))!.IsArchived;
        await CardActionAsync(Me, card, "archive");
        var deleteArchived = await Me.Api.DeleteAsync($"/api/cards/{card}");
        var other = await AddCardOkAsync(Me, account, Card("Maestro", "1234"));
        var deleteActive = await Me.Api.DeleteAsync($"/api/cards/{other}");

        Assert.That(archive.Status, Is.EqualTo(204));
        Assert.That(archived, Is.True);
        Assert.That(restore.Status, Is.EqualTo(204));
        Assert.That(restored, Is.False);
        Assert.That(deleteArchived.Status, Is.EqualTo(204));
        Assert.That(deleteActive.Status, Is.EqualTo(204));
        Assert.That(await StoredCardAsync(card), Is.Null);
        Assert.That(await StoredCardAsync(other), Is.Null);
        Assert.That(await CountCardsAsync(account), Is.Zero);
    }

    // TC-ACC-045: archive of an archived card and restore of an active one change nothing; a deleted card is gone.
    [Test]
    public async Task Repeated_archive_and_restore_change_nothing_and_a_deleted_card_is_not_found()
    {
        var account = await AddOkAsync(Me, Bank(UniqueName(), UcDomestic));
        var card = await AddCardOkAsync(Me, account, Card("Visa", "4821"));
        var active = await StoredCardAsync(card);

        var restoreActive = await CardActionAsync(Me, card, "restore");
        var afterRestore = await StoredCardAsync(card);
        await CardActionAsync(Me, card, "archive");
        var archived = await StoredCardAsync(card);
        var archiveAgain = await CardActionAsync(Me, card, "archive");
        var afterArchiveAgain = await StoredCardAsync(card);
        await Me.Api.DeleteAsync($"/api/cards/{card}");

        Assert.That(restoreActive.Status, Is.EqualTo(204));
        Assert.That(afterRestore, Is.EqualTo(active));
        Assert.That(archived, Is.EqualTo(active! with { IsArchived = true }));
        Assert.That(archiveAgain.Status, Is.EqualTo(204));
        Assert.That(afterArchiveAgain, Is.EqualTo(archived));
        Assert.Multiple(async () =>
        {
            Assert.That((await CardActionAsync(Me, card, "archive")).Status, Is.EqualTo(404));
            Assert.That((await CardActionAsync(Me, card, "restore")).Status, Is.EqualTo(404));
            Assert.That((await Me.Api.DeleteAsync($"/api/cards/{card}")).Status, Is.EqualTo(404));
            Assert.That((await ChangeCardAsync(Me, card, Card("Visa", "4821"))).Status, Is.EqualTo(404));
        });
    }

    // TC-ACC-047, state transition: only active cards of active accounts are offered for a new expense.
    [Test]
    public async Task Archived_card_and_cards_of_an_archived_account_are_not_offered_for_new_expenses()
    {
        var account = await AddOkAsync(Me, Bank(UniqueName(), UcDomestic));
        await AddCardOkAsync(Me, account, Card("Visa", "4821"));
        var second = await AddCardOkAsync(Me, account, Card("Maestro", "1234"));

        await CardActionAsync(Me, second, "archive");
        var withArchivedCard = await OfferedForNewExpenseAsync(Me, account);
        await CardActionAsync(Me, second, "restore");
        var afterRestore = await OfferedForNewExpenseAsync(Me, account);
        await PostActionAsync(Me, account, "archive");
        var accountArchived = await OfferedForNewExpenseAsync(Me, account);
        await PostActionAsync(Me, account, "restore");
        var accountRestored = await OfferedForNewExpenseAsync(Me, account);

        Assert.That(withArchivedCard, Is.EqualTo(new[] { "4821" }));
        Assert.That(afterRestore, Is.EquivalentTo(new[] { "4821", "1234" }));
        Assert.That(accountArchived, Is.Empty);
        Assert.That(accountRestored, Is.EquivalentTo(new[] { "4821", "1234" }));
    }

    // TC-ACC-047 and TC-ACC-072: the cards offered are the user's own.
    [Test]
    public async Task Cards_offered_for_new_expenses_belong_to_the_user()
    {
        var other = await NewUserAsync();
        var mine = await AddOkAsync(Me, Online(UniqueName()));
        var theirs = await AddOkAsync(other, Online(UniqueName()));
        await AddCardOkAsync(Me, mine, Card("Mine", "1111"));
        await AddCardOkAsync(other, theirs, Card("Theirs", "2222"));

        Assert.That(await OfferedForNewExpenseAsync(Me, mine), Is.EqualTo(new[] { "1111" }));
        Assert.That(await OfferedForNewExpenseAsync(Me, theirs), Is.Empty);
    }

    // TC-ACC-056: deleting an account deletes its cards.
    [Test]
    public async Task Deleting_an_account_deletes_its_cards()
    {
        var account = await AddOkAsync(Me, Bank(UniqueName(), UcDomestic));
        var card = await AddCardOkAsync(Me, account, Card("Visa", "4821"));
        var otherAccount = await AddOkAsync(Me, Bank(UniqueName(), InDomestic));
        var otherCard = await AddCardOkAsync(Me, otherAccount, Card("Maestro", "9999"));

        var response = await Me.Api.DeleteAsync($"/api/accounts/{account}");

        Assert.That(response.Status, Is.EqualTo(204));
        Assert.That(await StoredAsync(account), Is.Null);
        Assert.That(await StoredCardAsync(card), Is.Null);
        Assert.That(await StoredCardAsync(otherCard), Is.Not.Null, "A card of another account stays.");
    }
}
