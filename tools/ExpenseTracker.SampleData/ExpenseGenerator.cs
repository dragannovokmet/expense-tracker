using Bogus;

namespace ExpenseTracker.SampleData;

/// <summary>What the expenses are linked to: the IDs that the API gave.</summary>
public sealed record SampleAccounts(
    Guid Current, Guid CurrentCard, Guid CreditCard, Guid Savings, Guid Euro, Guid EuroCard, Guid Online, Guid Old, Guid OldCard,
    Guid Formula, Guid FormulaCard);

/// <summary>An expense in the form the API expects. <c>Date</c> is local time without an offset.</summary>
public sealed record SampleExpense(
    decimal Amount,
    string Currency,
    DateTime Date,
    string Category,
    string PaymentMethod,
    Guid? AccountId = null,
    Guid? CardId = null,
    string Merchant = "",
    string Description = "",
    string Note = "");

/// <summary>
/// Invents the expenses of three months: the current month up to today and the two months before it. The same seed and
/// the same day give the same expenses. The merchants are invented.
/// </summary>
public sealed class ExpenseGenerator(int seed, DateOnly today, SampleAccounts accounts)
{
    public const string ArchivedCategory = "Stari hobi";
    public const string LocalCategory = "Kućni ljubimci";
    public const string BillsCategory = "Kućni računi";
    public const string FormulaCategory = "@home";

    private sealed record Kind(string Category, decimal Min, decimal Max, float Weight, string[] Merchants);

    private static readonly Kind[] Kinds =
    [
        new("Food", 2.50m, 95m, 0.46f, ["Market Lipa", "Pekara Zrno", "Mesnica Čengić", "Pijaca Đurđevak", "Restoran Kod Šljive"]),
        new("Fuel", 30m, 140m, 0.10f, ["Pumpa Sjever", "Pumpa Most"]),
        new("Health", 4m, 80m, 0.08f, ["Apoteka Žalfija", "Ordinacija Osmijeh"]),
        new("Clothing", 15m, 220m, 0.07f, ["Butik Ćilim", "Obuća Korak"]),
        new("Entertainment", 5m, 60m, 0.13f, ["Kino Zvijezda", "Kafić Predah", "Knjižara Šapat"]),
        new("Other", 1m, 70m, 0.10f, ["Papirnica Olovka", "Cvjećara Đul"]),
        new(LocalCategory, 6m, 65m, 0.06f, ["Pet shop Šapa"]),
    ];

    private readonly Faker faker = new() { Random = new Randomizer(seed) };

    public DateOnly FirstMonth { get; } = new DateOnly(today.Year, today.Month, 1).AddMonths(-2);

    public IReadOnlyList<SampleExpense> Generate()
    {
        List<SampleExpense> expenses = [];

        // Every month has the same fixed payments, on days that every month has.
        for (var month = FirstMonth; month <= today; month = month.AddMonths(1))
        {
            expenses.Add(new(650m, "BAM", At(month, 1, 9), "Housing", "BankTransfer", accounts.Current, Description: "Rent"));
            expenses.Add(new(Money(70, 130), "BAM", At(month, 10, 18), "Bills", "BankTransfer", accounts.Current, Merchant: "Elektro Dolina", Description: "Electricity"));
            expenses.Add(new(45m, "BAM", At(month, 15, 12), "Bills", "BankTransfer", accounts.Current, Merchant: "Telekom Vrh", Description: "Internet"));
            expenses.Add(new(9.99m, "EUR", At(month, 20, 7), "Entertainment", "Card", accounts.Euro, accounts.EuroCard, "Strim TV", "Subscription"));
        }

        for (var day = FirstMonth; day < today; day = day.AddDays(1))
        {
            for (var i = faker.Random.Int(1, 3); i > 0; i--)
            {
                expenses.Add(Daily(day));
            }
        }

        expenses.AddRange(Special());
        expenses.AddRange(ForExport());

        // An expense cannot be in the future, and the fixed payments of this month may still be ahead.
        return [.. expenses.Where(e => DateOnly.FromDateTime(e.Date) < today || e.Date == today.ToDateTime(TimeOnly.MinValue)).OrderBy(e => e.Date)];
    }

    private SampleExpense Daily(DateOnly day)
    {
        var kind = faker.Random.WeightedRandom(Kinds, [.. Kinds.Select(k => k.Weight)]);
        var date = day.ToDateTime(new TimeOnly(faker.Random.Int(7, 22), faker.Random.Int(0, 59)));
        var expense = new SampleExpense(
            Money(kind.Min, kind.Max), "BAM", date, kind.Category, "Cash",
            Merchant: faker.PickRandom(kind.Merchants),
            Note: faker.Random.Bool(0.15f) ? faker.Lorem.Sentence() : "");

        return faker.Random.Int(1, 10) switch
        {
            <= 3 => expense,
            <= 7 => expense with { PaymentMethod = "Card", AccountId = accounts.Current, CardId = accounts.CurrentCard },
            8 => expense with { PaymentMethod = "Card", AccountId = accounts.Current, CardId = accounts.CreditCard },
            9 => expense with { PaymentMethod = "MobileWallet", AccountId = accounts.Current, CardId = accounts.CurrentCard },
            _ => expense with { PaymentMethod = "OnlineAccount", AccountId = accounts.Online },
        };
    }

    /// <summary>Hand-picked expenses that are easy to miss with random ones: limits, month ends, archived links and unusual text.</summary>
    private IEnumerable<SampleExpense> Special()
    {
        var second = FirstMonth.AddMonths(1);
        var current = FirstMonth.AddMonths(2);

        // The two sides of midnight between two months.
        yield return new(11.11m, "BAM", current.ToDateTime(TimeOnly.MinValue).AddMinutes(-1), "Food", "Cash", Merchant: "Last minute");
        yield return new(22.22m, "BAM", current.ToDateTime(TimeOnly.MinValue), "Food", "Cash", Merchant: "First minute");

        // The smallest amount, one that needs a thousands separator, and the other currencies.
        yield return new(0.01m, "BAM", At(second, 5, 10), "Other", "Cash", Merchant: "Smallest amount");
        yield return new(1234.50m, "BAM", At(second, 6, 11), "Travel", "BankTransfer", accounts.Savings, Merchant: "Agencija Vidik", Description: "Trip to the sea");
        yield return new(75m, "USD", At(second, 7, 21), "Clothing", "Card", accounts.Current, accounts.CreditCard, "Online shop", "Paid in USD from a KM account");
        yield return new(20m, "CAD", At(second, 8, 21), "Other", "Cash", Description: "Souvenir");

        // Links that are archived after the expenses are added.
        yield return new(35m, "BAM", At(FirstMonth, 12, 17), ArchivedCategory, "Cash", Merchant: "Modelarnica Krilo");
        yield return new(48.60m, "BAM", At(FirstMonth, 13, 17), "Food", "Card", accounts.Old, accounts.OldCard, "Market Lipa");

        // Text that a list, a search or an exported file can get wrong.
        yield return new(6m, "BAM", At(second, 12, 10), "Other", "Cash", Merchant: "50% off_sale", Description: "Quote \" and ; semicolon");
        yield return new(7m, "BAM", At(second, 13, 10), "Other", "Cash", Merchant: "<b>Bold</b>", Description: "🎁 Poklon za Đorđa", Note: "First line\nSecond line");
        yield return new(8m, "BAM", At(second, 14, 10), "Other", "Cash", Merchant: new string('W', 100), Description: "Longest merchant", Note: new string('n', 1000));
    }

    /// <summary>
    /// The texts of TC-CSV-003, 005, 006 and 007, for the manual check of the exported file in Excel (TC-CSV-016).
    /// All on the 16th of the month before this one, so a filter by that day finds them.
    /// </summary>
    private IEnumerable<SampleExpense> ForExport()
    {
        var day = At(FirstMonth.AddMonths(1), 16, 8);

        yield return new(35.58m, "BAM", day, "Food", "MobileWallet", accounts.Current, accounts.CurrentCard, "Market Lipa", "Weekly", "Paid");
        yield return new(12m, "EUR", day.AddMinutes(1), "Other", "BankTransfer", accounts.Euro, Description: "Bank transfer in EUR");
        yield return new(10.50m, "BAM", day.AddMinutes(2), "Other", "Other", Description: "Payment method Other");
        yield return new(40m, "BAM", day.AddMinutes(3), BillsCategory, "Cash", Description: "Čišćenje, đubrivo, žito, šećer");

        string[] notes = ["a;b", "say \"hi\"", "First line\nSecond line", "\";\"", "a,b", "O'Brien", "plain", "=1;2"];
        for (var i = 0; i < notes.Length; i++)
        {
            yield return new(i + 1, "BAM", day.AddMinutes(10 + i), "Other", "Cash", Description: $"Note {i + 1}", Note: notes[i]);
        }

        yield return new(5m, "BAM", day.AddMinutes(30), FormulaCategory, "Card", accounts.Formula, accounts.FormulaCard, "=1+1", "+387 65", "-5");
        yield return new(5m, "BAM", day.AddMinutes(31), "Other", "OnlineAccount", accounts.Online, Merchant: "a=1", Description: "1-1");
    }

    private decimal Money(decimal min, decimal max) => Math.Round(faker.Random.Decimal(min, max), 2);

    private static DateTime At(DateOnly month, int day, int hour) => new(month.Year, month.Month, day, hour, 0, 0);
}