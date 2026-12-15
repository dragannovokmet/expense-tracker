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

Solid arrows are calls at run time, dotted arrows are project references to the shared rules. `Core` holds the rules that both sides use: email, password and return address, and for accounts the number rules (IBAN checks with the IbanNet library), the bank catalog, and the rules for names, providers, card digits and currencies. The web app uses them to show a problem at once; the API checks input again, because a client can be bypassed.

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

## Another request: adding an account

```mermaid
sequenceDiagram
    actor U as User
    participant F as AccountForm (browser)
    participant A as AccountsController
    participant D as Database

    U->>F: Name, number, "Save"
    F->>F: AccountNumberRules.Check, BankCatalog.Recognize
    Note over F: The country follows the IBAN and a recognized bank is filled in, before anything is sent
    F->>A: POST /api/accounts
    A->>A: Same rules again (a client can skip the form)
    A->>D: Insert the account
    alt Same number and currency, or same name, for this user
        D-->>A: Unique index violated
        A-->>F: 409 with the message on the field
    else Saved
        A-->>F: 201
        F-->>U: Account list
    end
```

- **Where the rules are:** in `Core`, once. The form shows the messages at once; the API sends the same messages for clients that skip the form.
- **Duplicates** cannot be seen by the form, so the database decides: unique indexes on (user, number, currency) and (user, name). Two requests at the same moment cannot both win (integration tests).
- **The bank** is not a table. `BankCatalog` is code, organized by country with a source for each code; a bank the user types is kept on their own accounts and offered to them only.
- **Currency** is an ISO code in the API and the database (`BAM`); only the UI says KM (`CurrencyLabels`).
- **Cards** belong to one account and are in the account details. Whether a card or an account has expenses is asked in one place (`AccountUsage`), which answers "no" until expenses exist; deleting is refused with 409 when it answers "yes".
- **Web pieces:** pages `/accounts`, `/accounts/new`, `/accounts/{id}`; components `AccountForm`, `CardForm`, `ConfirmDialog`, `FieldError`; `AccountsApi` turns every answer or failure into a result the page can show.
- **Only in the form:** the question about a card with the same last digits (the API accepts such cards), and the lock of the country while an IBAN is typed.

## Categories

Every user has their own list of categories. They get the 9 predefined ones when they register, and users that existed before categories got them from a migration.

- **Predefined categories are code, not seed data.** The list is in `Core` (`CategoryCatalog`) and is copied to the user in the same transaction as the registration, so a failed copy means no user (integration test). The migration copies it once for existing users and skips a name the user already has.
- **A name is unique per user among active and archived categories**, compared without case, diacritics and surrounding spaces. The name is stored as typed and its normalized form next to it (`NormalizedName`); the unique index is on (user, normalized name). The column has a binary collation (`Latin1_General_100_BIN2`), because the default collation of SQL Server treats different emoji, and also `ß` and `ss`, as equal. The normalization is done in code, so the database only compares bytes. Account names work the same way.
- **The last active category** cannot be archived or deleted. The check runs in a transaction that locks the user's categories (`UPDLOCK, HOLDLOCK` on the unique index), so two requests at the same moment cannot both pass (integration test, repeated 20 times).
- **Colors** come from a fixed palette of 12 (`CategoryPalette`), stored as upper case hex. A new category without a color gets the first unused one, then the least used one. The form shows every color with its name, so the choice does not depend on color alone.
- **Archive and restore** are idempotent. A name typed for a new category that belongs to an archived one is answered with 409 and the id of the archived category, so the form can offer to restore it. Renaming onto an archived name is refused without that offer.
- **Delete** is refused with 409 when the category has expenses (`CategoryUsage`, which answers "no" until expenses exist), as for accounts.
- **The list** is sorted in the API (`CategoryOrder`, culture independent, `Other` last), not in SQL, so the same rule can be unit tested.
- **Web pieces:** pages `/categories`, `/categories/new`, `/categories/{id}`; components `CategoryForm`, `ColorSwatch`, `ConfirmDialog`, `FieldError`; `CategoriesApi`. The API has no "get one category" endpoint yet, so the details page finds the category in the list.
- **Field errors** are tied to their field (`aria-invalid`, `aria-describedby`) in every form of the app.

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
| Email, password and return-address rules; account number, bank catalog, names, card digits; category names, colors, default color and sort order | Unit |
| Web handling of API answers and failures | Unit (fake HTTP handler) |
| Lockout timing, session store, database constraints (unique indexes, cascade delete), cookie attributes; two requests at the same moment (same category name, last two active categories); migrations | Integration |
| Status codes, protection of every endpoint, access to another user's accounts, cards and categories | API |
| User flows, redirects, messages, forms (country follows the IBAN, question about a card, restore of an archived category), accessibility (axe) | UI |
