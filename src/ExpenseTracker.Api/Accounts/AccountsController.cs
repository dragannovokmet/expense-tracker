using System.Security.Claims;

using ExpenseTracker.Api.Categories;
using ExpenseTracker.Core.Accounts;
using ExpenseTracker.Infrastructure.Accounts;
using ExpenseTracker.Infrastructure.Persistence;

using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ExpenseTracker.Api.Accounts;

/// <summary>
/// Bank and online accounts of the signed-in user (US-ACC-01, US-ACC-04, US-ACC-05).
/// An account of another user is answered exactly like one that does not exist: 404 (US-AUTH-04/AC4).
/// </summary>
[ApiController]
[Route("api/accounts")]
public sealed class AccountsController(AppDbContext db, AccountUsage usage) : ControllerBase
{
    // Messages that only API clients see: the form prevents these cases (US-ACC-01 notes).
    public const string InvalidTypeMessage = "Account type must be Bank or Online.";
    public const string TypeChangeMessage = "Account type cannot be changed.";
    public const string RecognizedBankMessage = "Bank name is set automatically for this account number.";
    public const string NotForOnlineMessage = "This field is not used for online accounts.";
    public const string NotForBankMessage = "This field is not used for bank accounts.";

    // Messages from the acceptance criteria.
    public const string DuplicateNumberMessage = "You already have an account with this number.";
    public const string DuplicateNameMessage = "You already have an account with this name.";
    public const string CurrencyHasExpensesMessage = "Currency cannot be changed for an account with expenses.";
    public const string HasExpensesMessage = "This account has expenses. Archive it instead.";
    public const string UsedByPlanMessage =
        "This account is used by planned expenses. Change them first, or archive it instead.";

    private const string NameIndex = "IX_Accounts_UserId_NormalizedName";
    private const string NumberIndex = "IX_Accounts_UserId_Number_Currency";

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    /// <summary>The user's accounts, by name. <c>status</c> is <c>active</c> (default), <c>archived</c> or <c>all</c>.</summary>
    [HttpGet]
    [ProducesResponseType<List<AccountSummary>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> List([FromQuery] string status = "active")
    {
        var query = db.Accounts.Where(a => a.UserId == UserId);

        switch (status)
        {
            case "active":
                query = query.Where(a => !a.IsArchived);
                break;
            case "archived":
                query = query.Where(a => a.IsArchived);
                break;
            case "all":
                break;
            default:
                ModelState.AddModelError("status", "Status must be active, archived or all.");
                return ValidationProblem(ModelState);
        }

        var accounts = await query.OrderBy(a => a.Name).ToListAsync();

        return Ok(accounts.Select(ToSummary).ToList());
    }

    /// <summary>One account, with its full number (US-ACC-04/AC2).</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<AccountDetails>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid id)
    {
        var account = await FindAsync(id);

        if (account is null)
        {
            return NotFound();
        }

        return Ok(ToDetails(account, await CardsOfAsync(account.Id), await usage.ExpenseCountAsync(account.Id)));
    }

    /// <summary>Adds an account (US-ACC-01, US-ACC-05).</summary>
    [HttpPost]
    [ProducesResponseType<AccountDetails>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Add(AccountRequest request)
    {
        if (Validate(request) is not { } valid)
        {
            return ValidationProblem(ModelState);
        }

        var account = new Account
        {
            UserId = UserId,
            Type = valid.Type,
            Name = valid.Name,
            NormalizedName = AccountRules.NormalizeName(valid.Name),
            Currency = valid.Currency,
        };
        Apply(account, valid);
        db.Accounts.Add(account);

        if (await SaveOrConflictAsync() is { } conflict)
        {
            return conflict;
        }

        return CreatedAtAction(nameof(Get), new { id = account.Id }, ToDetails(account, [], 0));
    }

    /// <summary>Changes an account. The type cannot change (US-ACC-05/AC7).</summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType<AccountDetails>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Change(Guid id, AccountRequest request)
    {
        var account = await FindAsync(id);
        if (account is null)
        {
            return NotFound();
        }

        if (Validate(request) is not { } valid)
        {
            return ValidationProblem(ModelState);
        }

        if (valid.Type != account.Type)
        {
            ModelState.AddModelError("type", TypeChangeMessage);
            return ValidationProblem(ModelState);
        }

        if (valid.Currency != account.Currency && await usage.HasExpensesAsync(account.Id))
        {
            ModelState.AddModelError("currency", CurrencyHasExpensesMessage);
            return ValidationProblem(statusCode: StatusCodes.Status409Conflict, modelStateDictionary: ModelState);
        }

        account.Name = valid.Name;
        account.NormalizedName = AccountRules.NormalizeName(valid.Name);
        account.Currency = valid.Currency;
        Apply(account, valid);

        if (await SaveOrConflictAsync() is { } conflict)
        {
            return conflict;
        }

        return Ok(ToDetails(account, await CardsOfAsync(account.Id), await usage.ExpenseCountAsync(account.Id)));
    }

    /// <summary>Archives an account. Archiving an archived account changes nothing.</summary>
    [HttpPost("{id:guid}/archive")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<IActionResult> Archive(Guid id) => SetArchivedAsync(id, true);

    /// <summary>Restores an archived account. Restoring an active account changes nothing.</summary>
    [HttpPost("{id:guid}/restore")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<IActionResult> Restore(Guid id) => SetArchivedAsync(id, false);

    /// <summary>Deletes an account and its cards, only while it has no expenses (US-ACC-04/AC5, AC6).</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid id)
    {
        // Locked, so a planned item cannot start to use the account between the check and the delete (TC-PLN-012).
        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.LockUserDataAsync(UserId);

        var account = await FindAsync(id);
        if (account is null)
        {
            return NotFound();
        }

        if (await usage.HasExpensesAsync(account.Id))
        {
            return Problem(detail: HasExpensesMessage, statusCode: StatusCodes.Status409Conflict);
        }

        if (await usage.HasPlannedExpensesAsync(account.Id))
        {
            return Problem(detail: UsedByPlanMessage, statusCode: StatusCodes.Status409Conflict);
        }

        // The cards are deleted by the database (cascade).
        db.Accounts.Remove(account);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return NoContent();
    }

    /// <summary>Bank names the user typed themselves, not those of the catalog (US-ACC-02/AC4, AC5).</summary>
    [HttpGet("banks")]
    [ProducesResponseType<List<string>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> OwnBanks()
    {
        var names = await db.Accounts
            .Where(a => a.UserId == UserId && a.BankCode == null && a.BankName != null)
            .Select(a => a.BankName!)
            .ToListAsync();

        return Ok(DistinctNames(names, BankCatalog.All.Select(bank => bank.Name)));
    }

    /// <summary>Providers the user typed themselves, not those of the built-in list (US-ACC-05/AC4).</summary>
    [HttpGet("providers")]
    [ProducesResponseType<List<string>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> OwnProviders()
    {
        var names = await db.Accounts
            .Where(a => a.UserId == UserId && a.Provider != null)
            .Select(a => a.Provider!)
            .ToListAsync();

        return Ok(DistinctNames(names, AccountRules.Providers));
    }

    private async Task<IActionResult> SetArchivedAsync(Guid id, bool archived)
    {
        var account = await FindAsync(id);
        if (account is null)
        {
            return NotFound();
        }

        // Nothing to save when the account is already in that state.
        account.IsArchived = archived;
        await db.SaveChangesAsync();

        return NoContent();
    }

    private Task<Account?> FindAsync(Guid id) =>
        db.Accounts.SingleOrDefaultAsync(a => a.Id == id && a.UserId == UserId);

    /// <summary>
    /// The unique indexes are the final check: two requests at the same moment both pass any check in the
    /// code, and the database stops the second one (TC-ACC-018, TC-ACC-021).
    /// </summary>
    private async Task<IActionResult?> SaveOrConflictAsync()
    {
        try
        {
            await db.SaveChangesAsync();
            return null;
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 } sql)
        {
            string field, message;
            if (sql.Message.Contains(NameIndex, StringComparison.Ordinal))
            {
                (field, message) = ("name", DuplicateNameMessage);
            }
            else if (sql.Message.Contains(NumberIndex, StringComparison.Ordinal))
            {
                (field, message) = ("number", DuplicateNumberMessage);
            }
            else
            {
                throw;
            }

            ModelState.AddModelError(field, message);
            return ValidationProblem(statusCode: StatusCodes.Status409Conflict, modelStateDictionary: ModelState);
        }
    }

    /// <summary>
    /// Checks a request and adds every problem to the model state under the name of its field.
    /// Returns <c>null</c> when something is wrong.
    /// </summary>
    private ValidAccount? Validate(AccountRequest request)
    {
        var type = request.Type switch
        {
            nameof(AccountType.Bank) => AccountType.Bank,
            nameof(AccountType.Online) => AccountType.Online,
            _ => (AccountType?)null,
        };

        if (type is null)
        {
            ModelState.AddModelError("type", InvalidTypeMessage);
        }

        AddError("name", AccountRules.ValidateName(request.Name));

        // A missing currency is not assumed to be KM: only the form has a default.
        AddError("currency", AccountRules.ValidateCurrency(request.Currency));

        string? number = null, country = null, bankCode = null, bankName = null, provider = null;

        if (type == AccountType.Online)
        {
            Reject("number", request.Number, NotForOnlineMessage);
            Reject("country", request.Country, NotForOnlineMessage);
            Reject("bankName", request.BankName, NotForOnlineMessage);
            AddError("provider", AccountRules.ValidateProvider(request.Provider));
            provider = request.Provider?.Trim();
        }
        else if (type == AccountType.Bank)
        {
            Reject("provider", request.Provider, NotForBankMessage);

            var check = AccountNumberRules.Check(request.Number, request.Country);
            AddError("number", check.NumberError);
            AddError("country", check.CountryError);
            number = check.Number;
            country = check.CountryCode;

            var recognized = check.Number is null ? null : BankCatalog.Recognize(check.Number);
            if (recognized is not null)
            {
                Reject("bankName", request.BankName, RecognizedBankMessage);
                bankCode = recognized.Code;
                bankName = recognized.Name;
            }
            else
            {
                AddError("bankName", AccountRules.ValidateBankName(request.BankName));
                bankName = string.IsNullOrWhiteSpace(request.BankName) ? null : request.BankName.Trim();
            }
        }

        if (!ModelState.IsValid)
        {
            return null;
        }

        return new ValidAccount(
            type!.Value, request.Name!.Trim(), request.Currency!, number, country, bankCode, bankName, provider);
    }

    private void AddError(string field, string? message)
    {
        if (message is not null)
        {
            ModelState.AddModelError(field, message);
        }
    }

    private void Reject(string field, string? value, string message)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            ModelState.AddModelError(field, message);
        }
    }

    private static void Apply(Account account, ValidAccount valid)
    {
        account.Number = valid.Number;
        account.Country = valid.Country;
        account.BankCode = valid.BankCode;
        account.BankName = valid.BankName;
        account.Provider = valid.Provider;
    }

    /// <summary>Names compared without letter case, once each, without the names in <paramref name="known"/>.</summary>
    private static List<string> DistinctNames(IEnumerable<string> names, IEnumerable<string> known)
    {
        var knownNames = known.ToHashSet(StringComparer.OrdinalIgnoreCase);

        return [.. names
            .Where(name => !knownNames.Contains(name))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)];
    }

    private static AccountSummary ToSummary(Account a) => new(
        a.Id, a.Type.ToString(), a.Name, a.Currency, a.Country, a.BankName, a.Provider,
        a.Number is null ? null : a.Number[^4..], a.IsArchived);

    /// <summary>The cards of an account, active and archived, by name.</summary>
    private async Task<List<CardResponse>> CardsOfAsync(Guid accountId)
    {
        var cards = await db.Cards.Where(c => c.AccountId == accountId).OrderBy(c => c.Name).ToListAsync();

        return [.. cards.Select(CardsController.ToResponse)];
    }

    private static AccountDetails ToDetails(Account a, IReadOnlyList<CardResponse> cards, int expenseCount) => new(
        a.Id, a.Type.ToString(), a.Name, a.Currency, a.Number, a.Country, a.BankCode, a.BankName, a.Provider,
        a.IsArchived, cards, expenseCount);

    private sealed record ValidAccount(
        AccountType Type,
        string Name,
        string Currency,
        string? Number,
        string? Country,
        string? BankCode,
        string? BankName,
        string? Provider);
}
