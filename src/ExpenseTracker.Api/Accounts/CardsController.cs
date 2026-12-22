using System.Security.Claims;

using ExpenseTracker.Api.Categories;
using ExpenseTracker.Core.Accounts;
using ExpenseTracker.Infrastructure.Accounts;
using ExpenseTracker.Infrastructure.Persistence;

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ExpenseTracker.Api.Accounts;

/// <summary>
/// Cards of the signed-in user's accounts (US-ACC-03). The cards of an account are in the account details.
/// A card or an account of another user is answered exactly like one that does not exist: 404 (US-AUTH-04/AC4),
/// before anything in the request is checked.
/// </summary>
[ApiController]
public sealed class CardsController(AppDbContext db, AccountUsage usage) : ControllerBase
{
    // Messages that only API clients see: the form prevents these cases.
    public const string InvalidTypeMessage = "Card type must be Debit, Credit, Charge or Prepaid.";
    public const string MoveMessage = "A card cannot be moved to another account.";

    public const string HasExpensesMessage = "This card has expenses. Archive it instead.";
    public const string UsedByPlanMessage =
        "This card is used by planned expenses. Change them first, or archive it instead.";

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    /// <summary>
    /// Cards that can be chosen for a new expense: active cards of active accounts (US-ACC-03/AC13, AC14).
    /// </summary>
    [HttpGet("api/cards/for-new-expense")]
    [ProducesResponseType<List<CardResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ForNewExpense()
    {
        var cards = await db.Cards
            .Where(c => !c.IsArchived && db.Accounts.Any(a => a.Id == c.AccountId && a.UserId == UserId && !a.IsArchived))
            .OrderBy(c => c.Name)
            .ToListAsync();

        return Ok(cards.Select(ToResponse).ToList());
    }

    /// <summary>Adds a card to an account (US-ACC-03/AC1). Cards with the same digits are allowed (AC10 is a form question).</summary>
    [HttpPost("api/accounts/{accountId:guid}/cards")]
    [ProducesResponseType<CardResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Add(Guid accountId, CardRequest request)
    {
        if (!await db.Accounts.AnyAsync(a => a.Id == accountId && a.UserId == UserId))
        {
            return NotFound();
        }

        if (Validate(request, typeRequired: false) is not { } valid)
        {
            return ValidationProblem(ModelState);
        }

        var card = new Card
        {
            AccountId = accountId,
            Name = valid.Name,
            Last4 = valid.Last4,
            Type = valid.Type,
            IsVirtual = valid.IsVirtual,
        };
        db.Cards.Add(card);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(Add), new { accountId }, ToResponse(card));
    }

    /// <summary>Changes name, type, virtual flag and last digits. A card never moves to another account (AC8, AC11).</summary>
    [HttpPut("api/cards/{id:guid}")]
    [ProducesResponseType<CardResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Change(Guid id, CardRequest request)
    {
        var card = await FindAsync(id);
        if (card is null)
        {
            return NotFound();
        }

        var valid = Validate(request, typeRequired: true);

        if (request.AccountId is { } accountId && accountId != card.AccountId)
        {
            ModelState.AddModelError("accountId", MoveMessage);
        }

        if (valid is null || !ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        card.Name = valid.Name;
        card.Last4 = valid.Last4;
        card.Type = valid.Type;
        card.IsVirtual = valid.IsVirtual;
        await db.SaveChangesAsync();

        return Ok(ToResponse(card));
    }

    /// <summary>Archives a card. Archiving an archived card changes nothing.</summary>
    [HttpPost("api/cards/{id:guid}/archive")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<IActionResult> Archive(Guid id) => SetArchivedAsync(id, true);

    /// <summary>Restores an archived card. Restoring an active card changes nothing.</summary>
    [HttpPost("api/cards/{id:guid}/restore")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<IActionResult> Restore(Guid id) => SetArchivedAsync(id, false);

    /// <summary>Deletes a card, only while it has no expenses (US-ACC-03/AC12, AC13).</summary>
    [HttpDelete("api/cards/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid id)
    {
        // Locked, so a planned item cannot start to use the card between the check and the delete (TC-PLN-012).
        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.LockUserDataAsync(UserId);

        var card = await FindAsync(id);
        if (card is null)
        {
            return NotFound();
        }

        if (await usage.CardHasExpensesAsync(card.Id))
        {
            return Problem(detail: HasExpensesMessage, statusCode: StatusCodes.Status409Conflict);
        }

        if (await usage.CardHasPlannedExpensesAsync(card.Id))
        {
            return Problem(detail: UsedByPlanMessage, statusCode: StatusCodes.Status409Conflict);
        }

        db.Cards.Remove(card);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return NoContent();
    }

    internal static CardResponse ToResponse(Card c) =>
        new(c.Id, c.AccountId, c.Name, c.Type.ToString(), c.Last4, c.IsVirtual, c.IsArchived);

    private async Task<IActionResult> SetArchivedAsync(Guid id, bool archived)
    {
        var card = await FindAsync(id);
        if (card is null)
        {
            return NotFound();
        }

        card.IsArchived = archived;
        await db.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>A card is the user's when its account is.</summary>
    private Task<Card?> FindAsync(Guid id) =>
        db.Cards.SingleOrDefaultAsync(c => c.Id == id && db.Accounts.Any(a => a.Id == c.AccountId && a.UserId == UserId));

    /// <summary>Adds every problem to the model state under the name of its field. Returns <c>null</c> when something is wrong.</summary>
    private ValidCard? Validate(CardRequest request, bool typeRequired)
    {
        // Only a new card gets Debit when no type is sent (US-ACC-03/AC4). A change must send the type,
        // so a Credit card is never turned into Debit by a request that left it out. An empty or unknown type is an error.
        var type = request.Type switch
        {
            null when !typeRequired => CardType.Debit,
            nameof(CardType.Debit) => CardType.Debit,
            nameof(CardType.Credit) => CardType.Credit,
            nameof(CardType.Charge) => CardType.Charge,
            nameof(CardType.Prepaid) => CardType.Prepaid,
            _ => (CardType?)null,
        };

        AddError("name", CardRules.ValidateName(request.Name));
        AddError("last4", CardRules.ValidateLastDigits(request.Last4));

        if (type is null)
        {
            ModelState.AddModelError("type", InvalidTypeMessage);
        }

        return ModelState.IsValid
            ? new ValidCard(request.Name!.Trim(), request.Last4!.Trim(), type!.Value, request.IsVirtual)
            : null;
    }

    private void AddError(string field, string? message)
    {
        if (message is not null)
        {
            ModelState.AddModelError(field, message);
        }
    }

    private sealed record ValidCard(string Name, string Last4, CardType Type, bool IsVirtual);
}
