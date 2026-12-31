namespace ExpenseTracker.SampleData;

/// <summary>One user with everything an exploratory session needs, so no session starts with typing in data.</summary>
public sealed class SampleUser(ApiClient api, int seed, DateOnly today)
{
    /// <summary>Creates the user and returns every expense that was added, also the one that paid a planned item.</summary>
    public async Task<IReadOnlyList<SampleExpense>> CreateAsync(string email, string password)
    {
        await api.RegisterAsync(email, password);
        await api.AddAsync("api/categories", new { name = ExpenseGenerator.LocalCategory });
        await api.AddAsync("api/categories", new { name = ExpenseGenerator.BillsCategory });
        await api.AddAsync("api/categories", new { name = ExpenseGenerator.FormulaCategory });
        var archivedCategory = await api.AddAsync("api/categories", new { name = ExpenseGenerator.ArchivedCategory });
        var categories = await api.CategoriesAsync();
        var accounts = await AddAccountsAsync();

        var generator = new ExpenseGenerator(seed, today, accounts);
        List<SampleExpense> expenses = [.. generator.Generate()];
        List<Guid> ids = [];
        foreach (var expense in expenses)
        {
            ids.Add(await api.AddAsync("api/expenses", Body(expense, categories)));
        }

        await AddBudgetsAsync(expenses, categories, generator.FirstMonth);
        expenses.Add(await AddPlanAsync(categories, accounts));

        await AddGroupAsync("Vikend na moru", e => e.Category is "Travel" or "Clothing");
        await AddGroupAsync("-x", e => e.Category == ExpenseGenerator.FormulaCategory);

        // Archived last: nothing new can be linked to an archived record.
        await api.PostAsync($"api/categories/{archivedCategory}/archive");
        await api.PostAsync($"api/accounts/{accounts.Old}/archive");

        return expenses;

        async Task AddGroupAsync(string name, Func<SampleExpense, bool> isInGroup)
        {
            var group = await api.AddAsync("api/groups", new { name });
            var expenseIds = expenses.Zip(ids).Where(e => isInGroup(e.First)).Select(e => e.Second).ToList();
            await api.PostAsync($"api/groups/{group}/expenses", new { expenseIds });
        }
    }

    private async Task<SampleAccounts> AddAccountsAsync()
    {
        // Real bank codes, invented numbers with correct check digits (docs/test-cases/02-accounts.md).
        var current = await AddBankAsync("Tekući račun", "BAM", "3380001234567863");
        var savings = await AddBankAsync("Štednja", "BAM", "1540001234567810");
        var euro = await AddBankAsync("Devizni račun", "EUR", "1990001234567814");
        var old = await AddBankAsync("Stari račun", "BAM", "9990001234567842", "Banka Primjer");
        var online = await api.AddAsync("api/accounts", new { type = "Online", name = "AirCash", currency = "BAM", provider = "AirCash" });

        var formula = await api.AddAsync("api/accounts", new { type = "Online", name = "=A1", currency = "BAM", provider = "AirCash" });

        return new(
            current,
            await AddCardAsync(current, "Debitna", "1111", "Debit"),
            await AddCardAsync(current, "Kreditna", "2222", "Credit"),
            savings,
            euro,
            await AddCardAsync(euro, "Virtuelna EUR", "3333", "Prepaid", isVirtual: true),
            online,
            old,
            await AddCardAsync(old, "Stara kartica", "4444", "Debit"),
            formula,
            await AddCardAsync(formula, "+Visa", "4821", "Debit"));
    }

    /// <summary>Budgets set from the spending of the month before this one, so that month shows every kind of state.</summary>
    private async Task AddBudgetsAsync(List<SampleExpense> expenses, IReadOnlyDictionary<string, Guid> categories, DateOnly firstMonth)
    {
        var last = firstMonth.AddMonths(1);
        var spent = expenses
            .Where(e => e.Currency == "BAM" && e.Date.Year == last.Year && e.Date.Month == last.Month)
            .GroupBy(e => e.Category)
            .ToDictionary(c => c.Key, c => c.Sum(e => e.Amount));

        // Of the month before this one: overall about 90 % used, Food over, Housing used up exactly, Bills about half used.
        await SetAsync(null, spent.Values.Sum() / 0.9m);
        await SetAsync("Food", spent["Food"] * 0.8m);
        await SetAsync("Housing", spent["Housing"]);
        await SetAsync("Bills", spent["Bills"] * 2);

        async Task SetAsync(string? category, decimal amount) =>
            await api.PutAsync("api/budgets", new
            {
                month = Month(firstMonth),
                categoryId = category is null ? null : categories[category].ToString(),
                amount = Math.Round(amount, 2),
            });
    }

    /// <summary>A plan with a paid, a skipped and an open item this month, and one of the next month. Returns the expense that paid.</summary>
    private async Task<SampleExpense> AddPlanAsync(IReadOnlyDictionary<string, Guid> categories, SampleAccounts accounts)
    {
        var month = new DateOnly(today.Year, today.Month, 1);
        var end = month.AddMonths(1).AddDays(-1);

        var paid = await PlanAsync(month, "Kasko insurance", 122.54m, "BAM", "Bills", month, "BankTransfer", accounts.Current);
        var skipped = await PlanAsync(month, "Concert tickets", 50m, "BAM", "Entertainment");
        await PlanAsync(month, "Winter tyres", 480m, "BAM", "Other", end);
        await PlanAsync(month, "Hotel deposit", 100m, "EUR", "Travel", end, "Card", accounts.Euro);
        await PlanAsync(month.AddMonths(1), "Rent", 650m, "BAM", "Housing", month.AddMonths(1), "BankTransfer", accounts.Current);

        var payment = new SampleExpense(
            124.10m, "BAM", today.ToDateTime(TimeOnly.MinValue), "Bills", "BankTransfer", accounts.Current, Description: "Kasko insurance");
        await api.PostAsync($"api/planned-expenses/{paid}/pay", Body(payment, categories));
        await api.PostAsync($"api/planned-expenses/{skipped}/skip");

        return payment;

        Task<Guid> PlanAsync(
            DateOnly planned, string description, decimal amount, string currency, string category,
            DateOnly? date = null, string? paymentMethod = null, Guid? accountId = null) =>
            api.AddAsync("api/planned-expenses", new
            {
                month = Month(planned),
                expectedDate = date?.ToString("yyyy-MM-dd"),
                amount,
                currency,
                categoryId = categories[category],
                paymentMethod,
                accountId,
                description,
            });
    }

    private Task<Guid> AddBankAsync(string name, string currency, string number, string? bankName = null) =>
        api.AddAsync("api/accounts", new { type = "Bank", name, currency, number, bankName });

    private Task<Guid> AddCardAsync(Guid accountId, string name, string last4, string type, bool isVirtual = false) =>
        api.AddAsync($"api/accounts/{accountId}/cards", new { name, last4, type, isVirtual });

    private static object Body(SampleExpense e, IReadOnlyDictionary<string, Guid> categories) => new
    {
        e.Amount,
        e.Currency,
        date = e.Date.ToString("yyyy-MM-dd'T'HH:mm"),
        categoryId = categories[e.Category],
        e.PaymentMethod,
        e.AccountId,
        e.CardId,
        e.Merchant,
        e.Description,
        e.Note,
    };

    private static string Month(DateOnly date) => date.ToString("yyyy-MM");
}