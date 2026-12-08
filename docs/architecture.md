# Architecture

A single-page web app (Blazor WebAssembly) calls a separate REST API, which is the only part that talks to the database. This document shows the layers and follows one request, so a tester knows where each behavior lives and at which level it can be tested.

## Layers

```mermaid
flowchart TD
    Web["ExpenseTracker.Web<br>Blazor WebAssembly, runs in the browser<br>http://localhost:5190"]
    Api["ExpenseTracker.Api<br>ASP.NET Core Web API<br>http://localhost:5180"]
    Infra["ExpenseTracker.Infrastructure<br>EF Core, Identity, session store"]
    Core["ExpenseTracker.Core<br>domain rules, no infrastructure"]
    Db[("SQL Server")]

    Web -- "HTTP + session cookie" --> Api
    Api --> Infra
    Infra --> Db
    Web -.-> Core
    Api -.-> Core
    Infra -.-> Core
```

Solid arrows are calls at run time, dotted arrows are project references to the shared rules. `Core` holds the email, password and return-address rules. The web app uses them to show a problem at once; the API checks input again, because a client can be bypassed.

## One request: sign-in

```mermaid
sequenceDiagram
    actor U as User
    participant W as Web (browser)
    participant A as API
    participant D as Database

    U->>W: Email, password, "Sign in"
    W->>W: EmailRules.Validate
    W->>A: OPTIONS /api/auth/login (CORS preflight)
    A-->>W: Origin allowed, credentials allowed
    W->>A: POST /api/auth/login
    A->>D: Find the user, check the password hash and lockout
    alt Wrong email or password
        A-->>W: 401 "Invalid email or password."
    else Locked out
        A-->>W: 429 with Retry-After
    else Success
        A->>D: Store the session (UserSessions)
        A-->>W: 200, Set-Cookie expense_tracker_session
        W->>W: Mark signed in, ReturnUrlRules.Resolve
        W-->>U: Requested page, or /expenses
    end
```

On the web side the request goes through `Login.razor` → `AuthApi` → `UnauthorizedHandler` → `CredentialsHandler`. In the API it is handled by `AuthController` with Identity (`AppUserManager`, `SignInManager`).

## Session

- The cookie holds only a session key. The session itself is a row in `UserSessions` (`DbTicketStore`), so signing out deletes it and a copied cookie stops working. Other sessions of the same user stay.
- The cookie is `HttpOnly` (page scripts cannot read it), `SameSite=Lax`, and `Secure` everywhere except Development and Test on `http://localhost`.
- A session ends after 7 days without activity. An expired session is refused at once; its row is deleted by a background service that runs when the API starts and then once a day (`ExpiredSessionCleanupService`).
- The two ports are different **origins**, so the API allows the web origin with credentials (CORS) and `CredentialsHandler` asks the browser to send the cookie. They are the same **site**, so `SameSite=Lax` still sends it. A deployment on two different sites would need a new decision.

## Who is signed in

The web app cannot read the cookie, so it asks `GET /api/auth/me` once and remembers the answer (a 401 here is normal for a signed-out visitor). A 401 on any other request means the session is gone, and the user is sent to the sign-in page. Sign-out counts only when the server confirms it (204, or 401 because the session was already gone).

## Protected by default

- **API:** a fallback authorization policy requires a user on every endpoint. Only health, registration and sign-in are public (plus the API description in Development and Test).
- **Web:** `[Authorize]` applies to every page; sign-in and registration opt out. This is for the user's convenience only: the API is what protects the data.
- **Test-only endpoints** (`/api/test/*`) are mapped only in the Test environment and require a session.

## Where to test what

| Behavior | Level |
|---|---|
| Email, password and return-address rules | Unit |
| Web handling of API answers and failures | Unit (fake HTTP handler) |
| Lockout timing, session store, database constraints, cookie attributes | Integration |
| Status codes, protection of every endpoint | API |
| User flows, redirects, messages | UI |
