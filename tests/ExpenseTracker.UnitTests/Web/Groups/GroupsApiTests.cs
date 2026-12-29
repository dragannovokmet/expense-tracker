using System.Net;

using ExpenseTracker.UnitTests.Web.Auth;
using ExpenseTracker.Web.Groups;

namespace ExpenseTracker.UnitTests.Web.Groups;

/// <summary>
/// The pages of groups must show a message and never crash, and never mistake a failure for "No groups yet."
/// (TC-GRP-010, error guessing).
/// </summary>
public sealed class GroupsApiTests
{
    // Copied from US-GRP-01/AC15.
    private const string LoadFailed = "Could not load the groups. Try again.";
    private const string LoadOneFailed = "Could not load the group. Try again.";

    private static GroupsApi Api(HttpMessageHandler handler) => new(FakeHandler.Client(handler));

    [Fact]
    public async Task A_user_without_groups_gets_an_empty_list_and_no_error()
    {
        var result = await Api(FakeHandler.Always(() => FakeHandler.Json(HttpStatusCode.OK, "[]"))).ListAsync();

        Assert.Null(result.Error);
        Assert.Empty(result.Groups);
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError, "{}")]
    [InlineData(HttpStatusCode.OK, "<html></html>")]
    public async Task A_failed_answer_is_a_message_and_not_an_empty_result(HttpStatusCode status, string body)
    {
        var api = Api(FakeHandler.Always(() => FakeHandler.Json(status, body)));

        Assert.Equal(LoadFailed, (await api.ListAsync()).Error);
        var one = await api.GetAsync(Guid.NewGuid());
        Assert.Equal((LoadOneFailed, false), (one.Error, one.NotFound));
    }

    // Not a test case of its own: the group is saved, so an answer without its ID must not be reported as a failure.
    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("<html></html>")]
    public async Task A_save_whose_answer_does_not_name_the_group_is_still_a_success(string body)
    {
        var api = Api(FakeHandler.Always(() => FakeHandler.Json(HttpStatusCode.Created, body)));

        var (result, id) = await api.AddAsync(new GroupRequest("Basket", "", "", ""));

        Assert.True(result.Succeeded);
        Assert.Null(id);
    }

    // The same for an answer that cannot be read at all: with "Could not reach the server" the user would save again
    // and be told that the name is taken.
    [Fact]
    public async Task A_save_whose_answer_has_an_unknown_encoding_is_still_a_success()
    {
        var api = Api(FakeHandler.Always(() => FakeHandler.UnknownCharset(
            HttpStatusCode.Created, """{"id":"0b9a3c1e-5a43-4b7e-9c0e-2f6d1d2c7a10","name":"Basket"}""")));

        var (result, id) = await api.AddAsync(new GroupRequest("Basket", "", "", ""));

        Assert.True(result.Succeeded);
        Assert.Null(id);
    }

    [Fact]
    public async Task A_saved_group_is_named_by_the_answer()
    {
        var api = Api(FakeHandler.Always(() => FakeHandler.Json(HttpStatusCode.Created, """
            {"id":"0b9a3c1e-5a43-4b7e-9c0e-2f6d1d2c7a10","name":"Basket","note":"","from":null,"to":null,
             "expenseCount":0,"totals":[]}
            """)));

        var (result, id) = await api.AddAsync(new GroupRequest("Basket", "", "", ""));

        Assert.True(result.Succeeded);
        Assert.Equal(new Guid("0b9a3c1e-5a43-4b7e-9c0e-2f6d1d2c7a10"), id);
    }

    [Fact]
    public async Task A_group_that_does_not_exist_is_not_a_failed_load()
    {
        var api = Api(FakeHandler.Always(() => FakeHandler.Json(HttpStatusCode.NotFound, "{}")));

        var result = await api.GetAsync(Guid.NewGuid());

        Assert.True(result.NotFound);
        Assert.Null(result.Error);
    }

    [Fact]
    [Trait("TestCase", "TC-GRP-028")]
    public async Task A_refused_add_names_the_expenses_that_cannot_be_added()
    {
        var rejected = Guid.NewGuid();
        var api = Api(FakeHandler.Always(() => FakeHandler.Json(HttpStatusCode.Conflict,
            $$"""{"errors":{"expenseIds":["This expense is already in a group."]},"rejectedExpenseIds":["{{rejected}}"]}""")));

        var result = await api.AddExpensesAsync(Guid.NewGuid(), [rejected, Guid.NewGuid()]);

        Assert.False(result.Succeeded);
        Assert.Equal("This expense is already in a group.", result.FieldErrors["expenseIds"]);
        Assert.Equal([rejected], result.RejectedExpenseIds);
    }
}
