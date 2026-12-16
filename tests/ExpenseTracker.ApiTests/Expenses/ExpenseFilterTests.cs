namespace ExpenseTracker.ApiTests.Expenses;

/// <summary>US-EXP-04: filters and search of the expense list.</summary>
public sealed class ExpenseFilterTests : ExpenseApiTestBase
{
    private string _food = null!;

    [SetUp]
    public async Task FindCategory()
    {
        _food = await CategoryIdAsync(Me, "Food");
    }

    // TC-EXP-044 (API part): the category filter also finds the expenses of an archived category.
    [Test]
    public async Task Category_filter_returns_the_chosen_categories_also_when_one_is_archived()
    {
        var fuel = await CategoryIdAsync(Me, "Fuel");
        var travel = await CategoryIdAsync(Me, "Travel");
        var inFood = await AddExpenseOkAsync(Me, Body(_food, date: November(3)));
        var inFuel = await AddExpenseOkAsync(Me, Body(fuel, date: November(2)));
        var inTravel = await AddExpenseOkAsync(Me, Body(travel, date: November(1)));
        await ArchiveCategoryAsync(Me, travel);

        Assert.That(await ListedIdsAsync(Me, $"categoryId={_food}"), Is.EqualTo(new[] { inFood }));
        Assert.That(await ListedIdsAsync(Me, $"categoryId={_food}&categoryId={travel}"), Is.EqualTo(new[] { inFood, inTravel }));
        Assert.That(await ListedIdsAsync(Me, $"categoryId={fuel}"), Is.EqualTo(new[] { inFuel }));
    }

    // TC-EXP-045 (API part): the payment method filter.
    [Test]
    public async Task Payment_method_filter_returns_only_the_chosen_methods()
    {
        var methods = new[] { "Cash", "Card", "MobileWallet", "OnlineAccount", "BankTransfer", "Other" };
        var ids = new Dictionary<string, string>();
        for (var i = 0; i < methods.Length; i++)
        {
            ids[methods[i]] = await AddExpenseOkAsync(Me, Body(_food, paymentMethod: methods[i], date: November(1 + i)));
        }

        Assert.That(await ListedIdsAsync(Me, "paymentMethod=Cash"), Is.EqualTo(new[] { ids["Cash"] }));
        Assert.That(
            await ListedIdsAsync(Me, "paymentMethod=Card&paymentMethod=MobileWallet"),
            Is.EqualTo(new[] { ids["MobileWallet"], ids["Card"] }));
    }

    // TC-EXP-047 (API part): the search covers merchant, description and note, in any letter case.
    [Test]
    public async Task Search_finds_the_text_in_merchant_description_and_note()
    {
        var merchant = await AddExpenseOkAsync(Me, Body(_food, merchant: "Bingo", date: November(1)));
        var description = await AddExpenseOkAsync(Me, Body(_food, description: "bingo kartica", date: November(2)));
        var note = await AddExpenseOkAsync(Me, Body(_food, note: "BINGO", date: November(3)));
        await AddExpenseOkAsync(Me, Body(_food, merchant: "Konzum", date: November(4)));

        var found = await ListedIdsAsync(Me, "search=bingo&sort=date&direction=asc");

        Assert.That(found, Is.EqualTo(new[] { merchant, description, note }));
    }

    // TC-EXP-047, boundary values: a search of 100 characters is fine, 101 is rejected.
    [Test]
    public async Task A_search_of_100_characters_works_and_101_is_rejected()
    {
        await AddExpenseOkAsync(Me, Body(_food));

        var ok = await ReadListAsync(await ListAsync(Me, "search=" + new string('a', 100)));
        var tooLong = await ListAsync(Me, "search=" + new string('a', 101));

        Assert.That(ok.Items, Is.Empty);
        await AssertRejectedAsync(tooLong, "search", "Search can have at most 100 characters.");
    }

    // TC-EXP-048 (API part): the search ignores diacritics and letter case; đ matches d and dj. Control: Konzum.
    [TestCase("Čišćenje", "cisc")]
    [TestCase("Čišćenje", "čišć")]
    [TestCase("Čišćenje", "CISC")]
    [TestCase("Đurđevak", "durdevak")]
    [TestCase("Đurđevak", "djurdjevak")]
    [TestCase("Djurdjevak", "đurđ")]
    public async Task Search_ignores_diacritics_and_letter_case(string stored, string term)
    {
        var expected = await AddExpenseOkAsync(Me, Body(_food, description: stored, date: November(2)));
        await AddExpenseOkAsync(Me, Body(_food, merchant: "Konzum", date: November(1)));

        Assert.That(await ListedIdsAsync(Me, "search=" + Enc(term)), Is.EqualTo(new[] { expected }));
    }

    // TC-EXP-049: characters that mean something in SQL LIKE are searched as text.
    [TestCase("50%", "Popust 50%")]
    [TestCase("a_b", "a_b")]
    [TestCase("O'Brien", "O'Brien")]
    public async Task Search_treats_special_characters_as_text(string term, string expectedMerchant)
    {
        foreach (var merchant in new[] { "Popust 50%", "Popust 500", "a_b", "axb", "O'Brien" })
        {
            await AddExpenseOkAsync(Me, Body(_food, merchant: merchant));
        }

        var list = await ReadListAsync(await ListAsync(Me, "search=" + Enc(term)));

        Assert.That(list.Items.Select(i => i.Merchant), Is.EqualTo(new[] { expectedMerchant }));
    }

    [Test]
    public async Task A_search_with_a_bracket_finds_nothing_and_is_not_an_error()
    {
        await AddExpenseOkAsync(Me, Body(_food, merchant: "a"));

        var list = await ReadListAsync(await ListAsync(Me, "search=" + Enc("[a]")));

        Assert.That(list.Items, Is.Empty);
    }

    // The search does not match across two fields: merchant "xa" and description "bz" are not "a b".
    [Test]
    public async Task A_search_with_a_line_break_does_not_match_across_two_fields()
    {
        await AddExpenseOkAsync(Me, Body(_food, merchant: "xa", description: "bz"));

        var list = await ReadListAsync(await ListAsync(Me, "search=" + Enc("a\nb")));

        Assert.That(list.Items, Is.Empty);
    }

    // TC-EXP-054 (API part): "No account" finds cash and card payments without an account.
    [Test]
    public async Task No_account_filter_returns_expenses_without_an_account()
    {
        var uc = await AddOkAsync(Me, Bank(UniqueName(), UcDomestic));
        await AddExpenseOkAsync(Me, Body(_food, accountId: uc, date: November(1)));
        var cash = await AddExpenseOkAsync(Me, Body(_food, paymentMethod: "Cash", date: November(2)));
        var card = await AddExpenseOkAsync(Me, Body(_food, paymentMethod: "Card", date: November(3)));

        Assert.That(await ListedIdsAsync(Me, "noAccount=true"), Is.EqualTo(new[] { card, cash }));
    }

    // TC-EXP-055 (API part): the account filter, with "No account", also for an archived account.
    [Test]
    public async Task Account_filter_returns_the_chosen_accounts_also_when_one_is_archived()
    {
        var uc = await AddOkAsync(Me, Bank(UniqueName(), UcDomestic));
        var inAccount = await AddOkAsync(Me, Bank(UniqueName(), InDomestic));
        var onUc = await AddExpenseOkAsync(Me, Body(_food, accountId: uc, date: November(1)));
        var onIn = await AddExpenseOkAsync(Me, Body(_food, accountId: inAccount, date: November(2)));
        var none = await AddExpenseOkAsync(Me, Body(_food, paymentMethod: "Cash", date: November(3)));
        Assert.That((await PostActionAsync(Me, inAccount, "archive")).Status, Is.EqualTo(204));

        Assert.That(await ListedIdsAsync(Me, $"accountId={uc}"), Is.EqualTo(new[] { onUc }));
        Assert.That(await ListedIdsAsync(Me, $"accountId={uc}&accountId={inAccount}"), Is.EqualTo(new[] { onIn, onUc }));
        Assert.That(await ListedIdsAsync(Me, $"accountId={uc}&noAccount=true"), Is.EqualTo(new[] { none, onUc }));
        Assert.That(await ListedIdsAsync(Me, $"accountId={inAccount}"), Is.EqualTo(new[] { onIn }));
    }

    private sealed record Seed(string Id, string Category, string Method, bool OnAccount, string Merchant, int Day, decimal Amount);

    // TC-EXP-051 (API part), pairwise selection: every filter is combined with others, and the expected result is
    // computed from the test's own data with plain LINQ, not from the code under test.
    [Test]
    public async Task Combined_filters_return_only_the_expenses_that_match_all_of_them()
    {
        var fuel = await CategoryIdAsync(Me, "Fuel");
        var uc = await AddOkAsync(Me, Bank(UniqueName(), UcDomestic));
        var categories = new Dictionary<string, string> { ["Food"] = _food, ["Fuel"] = fuel };
        var plan = new (string Category, string Method, bool OnAccount, string Merchant, int Day, decimal Amount)[]
        {
            ("Food", "Cash", false, "Bingo", 5, 10),
            ("Food", "Card", true, "Konzum", 8, 20),
            ("Fuel", "Card", false, "Bingo", 11, 30),
            ("Fuel", "Card", true, "Konzum", 14, 40),
            ("Food", "Card", true, "Bingo", 17, 50),
            ("Fuel", "Cash", false, "Konzum", 20, 60),
            ("Food", "Card", false, "Konzum", 23, 70),
            ("Fuel", "Card", true, "Bingo", 26, 80),
        };
        var seeds = new List<Seed>();
        foreach (var p in plan)
        {
            var id = await AddExpenseOkAsync(Me, Body(
                categories[p.Category], amount: p.Amount, date: November(p.Day), paymentMethod: p.Method,
                accountId: p.OnAccount ? uc : null, merchant: p.Merchant));
            seeds.Add(new Seed(id, p.Category, p.Method, p.OnAccount, p.Merchant, p.Day, p.Amount));
        }

        var cases = new (string Query, Func<IEnumerable<Seed>, IEnumerable<Seed>> Expected)[]
        {
            ($"categoryId={_food}&paymentMethod=Card&search=bingo",
                s => s.Where(x => x.Category == "Food" && x.Method == "Card" && x.Merchant == "Bingo").OrderByDescending(x => x.Day)),
            ($"from=2026-11-08&to=2026-11-20&categoryId={fuel}&accountId={uc}",
                s => s.Where(x => x.Day is >= 8 and <= 20 && x.Category == "Fuel" && x.OnAccount).OrderByDescending(x => x.Day)),
            ("paymentMethod=Card&noAccount=true&minAmount=30",
                s => s.Where(x => x.Method == "Card" && !x.OnAccount && x.Amount >= 30).OrderByDescending(x => x.Day)),
            ($"search=konzum&accountId={uc}&sort=amount&direction=desc",
                s => s.Where(x => x.Merchant == "Konzum" && x.OnAccount).OrderByDescending(x => x.Amount)),
            ($"categoryId={_food}&categoryId={fuel}&maxAmount=50&sort=amount&direction=asc",
                s => s.Where(x => x.Amount <= 50).OrderBy(x => x.Amount)),
            ($"from=2026-11-17&to=2026-11-26&paymentMethod=Card&search=bingo&sort=date&direction=asc",
                s => s.Where(x => x.Day is >= 17 and <= 26 && x.Method == "Card" && x.Merchant == "Bingo").OrderBy(x => x.Day)),
        };

        foreach (var (query, expected) in cases)
        {
            Assert.That(
                await ListedIdsAsync(Me, query),
                Is.EqualTo(expected(seeds).Select(x => x.Id).ToList()),
                query);
        }
    }
}
