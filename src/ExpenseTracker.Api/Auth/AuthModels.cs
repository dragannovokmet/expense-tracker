namespace ExpenseTracker.Api.Auth;

/// <summary>Registration request. Values may be missing; the rules from Core report what is wrong.</summary>
public sealed record RegisterRequest(string? Email, string? Password);

/// <summary>Sign-in request.</summary>
public sealed record SignInRequest(string? Email, string? Password);

/// <summary>The signed-in user. Never contains the password or its hash (TC-AUTH-012).</summary>
public sealed record CurrentUserResponse(string Email);
