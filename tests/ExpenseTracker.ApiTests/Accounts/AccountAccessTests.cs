using Microsoft.Playwright;

namespace ExpenseTracker.ApiTests.Accounts;

/// <summary>US-AUTH-04 for accounts: a user sees and changes only their own accounts.</summary>
public sealed class AccountAccessTests : AccountApiTestBase
{
    // TC-ACC-072: each user's list contains only their own accounts.
    [Test]
    public async Task List_contains_only_the_accounts_of_the_user()
    {
        var other = await NewUserAsync();
        var mine = new[] { await AddOkAsync(Me, Bank(UniqueName(), UcDomestic)), await AddOkAsync(Me, Online(UniqueName())) };
        var theirs = new[] { await AddOkAsync(other, Bank(UniqueName(), UcDomestic)), await AddOkAsync(other, Online(UniqueName())) };

        Assert.That(await PropertiesAsync(await Me.Api.GetAsync("/api/accounts"), "id"), Is.EquivalentTo(mine));
        Assert.That(await PropertiesAsync(await other.Api.GetAsync("/api/accounts"), "id"), Is.EquivalentTo(theirs));
    }

    // TC-ACC-073, decision table: every operation on the user's own account works (control)
    // and answers 404 for another user's account, which stays as it was.
    [Test]
    public async Task Another_users_account_cannot_be_read_or_changed()
    {
        var other = await NewUserAsync();
        var own = await AddOkAsync(Me, Bank("Own", UcDomestic));
        var foreign = await AddOkAsync(other, Bank("Foreign", UcDomestic));
        var before = await StoredAsync(foreign);

        Assert.That((await GetAccountAsync(Me, own)).Status, Is.EqualTo(200));
        Assert.That((await ChangeAsync(Me, own, Bank("Own renamed", UcDomestic))).Status, Is.EqualTo(200));
        Assert.That((await ChangeAsync(Me, own, Bank("Own renamed", InDomestic))).Status, Is.EqualTo(200));
        Assert.That((await PostActionAsync(Me, own, "archive")).Status, Is.EqualTo(204));
        Assert.That((await PostActionAsync(Me, own, "restore")).Status, Is.EqualTo(204));
        Assert.That((await Me.Api.DeleteAsync($"/api/accounts/{own}")).Status, Is.EqualTo(204));

        var attempts = new Dictionary<string, IAPIResponse>
        {
            ["details"] = await GetAccountAsync(Me, foreign),
            ["edit"] = await ChangeAsync(Me, foreign, Bank("Taken over", UcDomestic)),
            ["change of number"] = await ChangeAsync(Me, foreign, Bank("Foreign", InDomestic)),
            ["archive"] = await PostActionAsync(Me, foreign, "archive"),
            ["restore"] = await PostActionAsync(Me, foreign, "restore"),
            ["delete"] = await Me.Api.DeleteAsync($"/api/accounts/{foreign}"),
        };

        Assert.Multiple(() =>
        {
            foreach (var (operation, response) in attempts)
            {
                Assert.That(response.Status, Is.EqualTo(404), operation);
            }
        });
        Assert.That(await StoredAsync(foreign), Is.EqualTo(before), "The foreign account is unchanged.");
    }

    // TC-ACC-073: the owner check comes before validation, so an invalid or conflicting change
    // of another user's account answers 404 and never reveals field errors or a taken name.
    [Test]
    public async Task Invalid_change_of_another_users_account_answers_404_without_field_errors()
    {
        var other = await NewUserAsync();
        var foreign = await AddOkAsync(other, Bank("Foreign", UcDomestic));
        await AddOkAsync(Me, Bank("Taken", InDomestic));
        var before = await StoredAsync(foreign);

        var invalid = await ChangeAsync(Me, foreign, Bank("", "not a number"));
        var duplicateName = await ChangeAsync(Me, foreign, Bank("Taken", UcDomestic));

        Assert.That(invalid.Status, Is.EqualTo(404));
        Assert.That(duplicateName.Status, Is.EqualTo(404));
        Assert.That(await invalid.TextAsync(), Does.Not.Contain("errors"));
        Assert.That(await StoredAsync(foreign), Is.EqualTo(before));
    }
}
