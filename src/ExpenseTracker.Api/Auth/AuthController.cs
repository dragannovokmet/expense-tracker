using System.Globalization;

using ExpenseTracker.Core.Users;
using ExpenseTracker.Infrastructure.Categories;
using ExpenseTracker.Infrastructure.Identity;
using ExpenseTracker.Infrastructure.Persistence;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ExpenseTracker.Api.Auth;

/// <summary>
/// Registration, sign-in, sign-out and the current user (US-AUTH-01 to US-AUTH-03).
/// Errors are returned as ProblemDetails (RFC 9457); validation messages are listed under the field name.
/// </summary>
[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    AppUserManager userManager,
    SignInManager<AppUser> signInManager,
    AppDbContext db,
    TimeProvider timeProvider) : ControllerBase
{
    public const string DuplicateEmailMessage = "An account with this email already exists.";
    public const string InvalidCredentialsMessage = "Invalid email or password.";
    public const string LockedOutMessage = "Too many failed attempts. Try again in 5 minutes.";

    /// <summary>Creates an account and signs the new user in (US-AUTH-01/AC1).</summary>
    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType<CurrentUserResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        if (EmailRules.Validate(request.Email) is { } emailError)
        {
            ModelState.AddModelError("email", emailError);
        }

        // The password is checked exactly as typed: it is never trimmed.
        if (PasswordRules.Validate(request.Password) is { } passwordError)
        {
            ModelState.AddModelError("password", passwordError);
        }

        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var email = EmailRules.Normalize(request.Email!);
        var user = new AppUser { UserName = email, Email = email };

        IdentityResult result;
        try
        {
            result = await CreateWithCategoriesAsync(user, request.Password!);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            // Two registrations with the same email at the same moment: both passed Identity's check,
            // and the unique index in the database stopped the second one (TC-AUTH-033).
            return DuplicateEmail();
        }

        if (!result.Succeeded)
        {
            if (result.Errors.Any(e => e.Code is "DuplicateEmail" or "DuplicateUserName"))
            {
                return DuplicateEmail();
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError("password", error.Description);
            }

            return ValidationProblem(ModelState);
        }

        await signInManager.SignInAsync(user, isPersistent: false);

        return Created("/api/auth/me", new CurrentUserResponse(email));
    }

    /// <summary>Signs a user in (US-AUTH-02).</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType<CurrentUserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Login(SignInRequest request)
    {
        var email = EmailRules.Normalize(request.Email ?? string.Empty);
        var user = await userManager.FindByEmailAsync(email);

        // An unknown email gets exactly the same answer as a wrong password (US-AUTH-02/AC4).
        if (user is null || string.IsNullOrEmpty(request.Password))
        {
            return InvalidCredentials();
        }

        var result = await signInManager.PasswordSignInAsync(user, request.Password, isPersistent: false, lockoutOnFailure: true);

        if (result.IsLockedOut)
        {
            return LockedOut(user);
        }

        if (!result.Succeeded)
        {
            return InvalidCredentials();
        }

        return Ok(new CurrentUserResponse(user.Email!));
    }

    /// <summary>Ends the current session only; other sessions of the user stay (US-AUTH-03).</summary>
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout()
    {
        // Signs out of the cookie scheme, which also removes the session from the database,
        // so a saved copy of the cookie no longer works (US-AUTH-03/AC3).
        await HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
        return NoContent();
    }

    /// <summary>The signed-in user, or 401 without a valid session.</summary>
    [HttpGet("me")]
    [ProducesResponseType<CurrentUserResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Me()
    {
        var user = await userManager.GetUserAsync(User);
        return user is null ? Unauthorized() : Ok(new CurrentUserResponse(user.Email!));
    }

    /// <summary>
    /// The user and their predefined categories (US-CAT-01/AC1) are saved together: a user is never
    /// left without categories. Identity saves through the same context, so it joins the transaction.
    /// </summary>
    private async Task<IdentityResult> CreateWithCategoriesAsync(AppUser user, string password)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();

        var result = await userManager.CreateAsync(user, password);
        if (result.Succeeded)
        {
            db.Categories.AddRange(Category.PredefinedFor(user.Id));
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }

        // Without a commit, disposing the transaction rolls it back.
        return result;
    }

    private IActionResult DuplicateEmail()
    {
        ModelState.AddModelError("email", DuplicateEmailMessage);
        return ValidationProblem(statusCode: StatusCodes.Status409Conflict, modelStateDictionary: ModelState);
    }

    private ObjectResult InvalidCredentials() =>
        Problem(detail: InvalidCredentialsMessage, statusCode: StatusCodes.Status401Unauthorized);

    private ObjectResult LockedOut(AppUser user)
    {
        // Retry-After tells the client in how many seconds it may try again.
        var secondsLeft = user.LockoutEnd is { } end
            ? Math.Max(1, (int)Math.Ceiling((end - timeProvider.GetUtcNow()).TotalSeconds))
            : 1;
        Response.Headers.RetryAfter = secondsLeft.ToString(CultureInfo.InvariantCulture);

        return Problem(detail: LockedOutMessage, statusCode: StatusCodes.Status429TooManyRequests);
    }
}
