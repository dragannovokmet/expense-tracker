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
        W-->>U: Requested page, or the dashboard (/)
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
- **Cards** belong to one account and are in the account details. Whether a card or an account has expenses is asked in one place (`AccountUsage`, queries on `Expenses` and `PlannedExpenses`); deleting is refused with 409 when it answers "yes", and the database refuses it as well (foreign key without cascade).
- **Web pieces:** pages `/accounts`, `/accounts/new`, `/accounts/{id}`; components `AccountForm`, `CardForm`, `ConfirmDialog`, `FieldError`; `AccountsApi` turns every answer or failure into a result the page can show.
- **Only in the form:** the question about a card with the same last digits (the API accepts such cards), and the lock of the country while an IBAN is typed.

## Categories

Every user has their own list of categories. They get the 9 predefined ones when they register, and users that existed before categories got them from a migration.

- **Predefined categories are code, not seed data.** The list is in `Core` (`CategoryCatalog`) and is copied to the user in the same transaction as the registration, so a failed copy means no user (integration test). The migration copies it once for existing users and skips a name the user already has.
- **A name is unique per user among active and archived categories**, compared without case, diacritics and surrounding spaces. The name is stored as typed and its normalized form next to it (`NormalizedName`); the unique index is on (user, normalized name). The column has a binary collation (`Latin1_General_100_BIN2`), because the default collation of SQL Server treats different emoji, and also `ß` and `ss`, as equal. The normalization is done in code, so the database only compares bytes. Account names work the same way.
- **The last active category** cannot be archived or deleted. The check runs in a transaction that locks the user's categories (`UPDLOCK, HOLDLOCK` on the unique index), so two requests at the same moment cannot both pass (integration test, repeated 20 times).
- **Colors** come from a fixed palette of 12 (`CategoryPalette`), stored as upper case hex. A new category without a color gets the first unused one, then the least used one. The form shows every color with its name, so the choice does not depend on color alone.
- **Archive and restore** are idempotent. A name typed for a new category that belongs to an archived one is answered with 409 and the id of the archived category, so the form can offer to restore it. Renaming onto an archived name is refused without that offer.
- **Delete** is refused with 409 when the category has expenses (`CategoryUsage`, queries on `Expenses` and `PlannedExpenses`), as for accounts; the foreign key without cascade is the second guard.
- **The list** is sorted in the API (`CategoryOrder`, culture independent, `Other` last), not in SQL, so the same rule can be unit tested.
- **Web pieces:** pages `/categories`, `/categories/new`, `/categories/{id}`; components `CategoryForm`, `ColorSwatch`, `ConfirmDialog`, `FieldError`; `CategoriesApi`. The API has no "get one category" endpoint yet, so the details page finds the category in the list.
- **Field errors** are tied to their field (`aria-invalid`, `aria-describedby`) in every form of the app.

## Expenses

An expense belongs to one user and points to a category and, optionally, to an account and a card. This is the path of **adding an expense** (`POST /api/expenses`):

1. The session cookie identifies the user (every endpoint is protected by default).
2. `ExpensesController` reads the request and checks everything at once; every problem is reported under the name of its field. The rules are in `Core/Expenses` and have no database or clock of their own: `AmountRules`, `ExpenseDateRules`, `PaymentRules`, `ExpenseTextRules`.
3. The category, account and card must be the user's own. A record of another user and one that does not exist get the same 400, so the answer never tells that another user's record exists.
4. `PaymentRules` decides which combinations of payment method, account and card are allowed (a decision table, tested row by row as a unit test). A card without an account gives the expense the account of the card.
5. The expense is saved with its normalized search text; the database makes the version (`rowversion`) and the creation order (`Sequence`).

- **Money** is `decimal(18,2)`. The API receives a JSON number, the form sends the text and `AmountRules` reads it (decimal comma or point; never rounded; a third decimal is an error).
- **Time.** The user types a local time; `ExpenseDateRules` is the only place where it becomes a moment with an offset, in `Europe/Sarajevo` (a time that does not exist is rejected, a time that happens twice is the first one), and where "today" is decided (the local date, from the injected `TimeProvider`, never the UTC date). The date is stored as `datetimeoffset`, so the list sorts by the moment and filters by the local date (`CAST(Date AS date)`). Everything the system records itself (creation time, sessions) is UTC.
- **Changing** an expense (`PUT`) sends all fields and the version read with the expense. A missing version is 400, an old one is 409 ("changed in the meantime"); the checks of the values come first, so an invalid request with an old version is 400. An archived category, account or card that the expense already has may stay. **Deleting** does not check the version, and uses `ExecuteDelete`, so a change made in the meantime cannot turn the delete into an error. The expense of a paid planned item first returns that item to *planned*, in the same transaction.
- **Lock.** Adding, changing and deleting an expense, every write of the plan and the delete of a category, account or card take the same lock of the user's data (`LockUserDataAsync`), so a record cannot be deleted between the check that it exists and the save. The two reads of the plan (a month and one item) and the report take it too: they read several tables, and an expense, a card or a category that the first ones point to must not disappear in between.
- **The list** (`GET /api/expenses`) filters by local period, categories, payment methods, accounts (and "No account"), amount range and a search, and sorts by date or amount. Equal values are ordered by creation, in the direction of the sort, so paging never repeats or skips an expense. The answer carries the total count and **the totals per currency over all filtered expenses**, never one mixed total. A page after the last is empty, not an error.
- **Search.** The text of merchant, description and note is normalized once when the expense is saved (`SearchText`, binary collation, the same normalization as category and account names), and the search term the same way; `%`, `_`, `[` and `\` are escaped, so they are searched as text.
- **The list answers in three reads** (count, page, totals). For one user they cannot differ unless that user changes an expense between them.

### The expense pages

- **Pages and pieces:** `/expenses` (the list), `/expenses/new` and `/expenses/{id}` (the form, with delete); components `ExpenseForm` and the shared `ConfirmDialog` and `FieldError`; `ExpensesApi` talks to the API. Which payment method needs an account or a card is decided by the same Core rules as in the API (`PaymentRules`), so the form only offers what the API accepts: a card offers only the cards of the chosen account, and an archived account, card or category is offered only when the expense already has it.
- **The amount** is a text field. `AmountRules` reads it; the form blocks a third decimal while typing, and a pasted amount with a third decimal is rejected with a message (AC16 to AC18). The list filters read amounts with `ExpenseListRules`, which refuses `1,000` and `1 000` instead of guessing.
- **The list** keeps what was found while a new page loads (`aria-busy`, clicks on the paging buttons are ignored meanwhile), so focus is not lost. `ExpenseListState` remembers the filters, the order and the page while the user moves around the app, and goes back to the defaults whenever the signed-in state changes (sign-in or sign-out), so the next user never sees the filters of the previous one.
- **Details after a conflict:** "Reload" reads the expense again and builds a new form (`formKey`), so the changed values are shown.
- **Account number with expenses:** the account details carry `expenseCount`; the account form asks for a confirmation before a number that is used by expenses changes (US-ACC-04/AC4).

## Reports

`GET /api/reports?period=day|week|month&date=yyyy-MM-dd` answers with the spending of one period. The period is chosen by the client; the server never uses the clock for it.

1. `ReportRequestRules` (in `Core/Reports`) reads the two parameters: `period` is written in lower case only, `date` is strictly `yyyy-MM-dd`. Every problem is a 400 under the name of its field.
2. `ReportPeriod` makes the first and the last day: a day, a week from Monday to Sunday, or a calendar month. A week that would end after 9999-12-31 is "not valid", never an exception.
3. `ReportsController` takes the user's expenses whose **local date** is inside the period (the same rule as the list, so the report equals the list filtered by the same period) and makes three grouped queries: by currency, by currency and category, and by currency and account. Names, colors and the archived flag come from the user's current categories and accounts, so a renamed category shows its new name for an earlier period. All of it is read under the lock of the user's data, so an expense and its category or account cannot be deleted halfway.
4. `ReportOrder` sorts the lines: the larger amount first, equal amounts by name without diacritics, "Other" last in categories and "No account" (a line with `id` and `name` null) always last in accounts. `ShareRules` makes the share (one decimal, half up, `<0.1%` for a small positive share).

- **Money.** Totals are never mixed between currencies: the answer has one report per currency, ordered by code. Archived categories and accounts are counted and marked; a deleted one never has expenses.
- **The page** (`/reports`) opens with the current month; "today" is `ExpenseDateRules.Today` with the injected `TimeProvider`, so the browser clock decides (the UI tests set it with `Page.Clock`). The kind of period and the date are two fields; `Next` is off when the period contains today; a typed date after today shows an empty period.
- **Slow and old answers.** Previous and Next are ignored while a report loads (`aria-busy`), and an answer that belongs to an earlier choice is dropped (`latestRequest`), so the page never shows a period that does not match the choice.
- **Amounts** are written by `MoneyText` (thousands separator, two decimals, `KM 1,234.50`), shared with the expense list.
- **The chart** is a set of SVG bars (`CategoryChart`, `ChartBar`), scaled to the largest category of each currency (minimum 2%, `BarRules`). It is hidden from screen readers (`aria-hidden`); the table by category next to it says the same in words, and so does the table by account.

## Budget

`GET /api/budgets?month=yyyy-MM` compares one month with its budgets; `PUT /api/budgets` sets and `DELETE /api/budgets` removes a budget from a month on. No `categoryId` means the overall budget.

- **Changes, not months.** The database stores only changes: from this month on the budget is this amount, or none (a row without an amount). One row per user, category and month. `BudgetTimeline` (in `Core/Budgets`) finds the amount of any month, so a budget is not entered every month, and removing one does not bring an older amount back.
- **The comparison** counts KM expenses by their local date, the same rule as reports; other currencies are listed as not included. `BudgetRules` makes the remaining amount, the used part (cut to one decimal) and the state from the exact amounts. A category is listed when it has a budget or an expense in the month.
- **The question about past months is only on the page.** The answer of `GET` carries all changes of the user, and the page asks `BudgetTimeline` which months a change would reach. The API saves without a question.
- **Two saves at the same moment.** A unique index over user, category and month also covers the overall budget (the EF Core filter `IS NOT NULL` is removed). The request that loses the race saves again as a change, so the user sees no error.
- **Deleting a category** deletes its budgets in the same transaction, because SQL Server does not allow a second cascade path from the user. A save for a category takes the same lock as deleting and archiving (`CategoryLock`), so it cannot slip in between.
- **The page** (`/budget`) opens with the current month, or with the one in its address (`?month=2026-11`), and sets a budget from the month shown. Previous and Next are ignored while a month loads, the figures stay under their own month until the answer arrives, and they stop at January 2000 and December 2100. A budget that cannot be loaded is never shown as a month without a budget.

## Planned expenses

`/api/planned-expenses` holds the plan of a month. The page (`/planned`) shows it: the month is in the address (`?month=2027-01`), and the sums, the warnings and the order of the items come from the API. An item is added and changed on pages of their own (`/planned/new?month=…` and `/planned/{id}`), whose form takes its rules from `Core`; in a past month only the note is open. The list offers Skip, Undo skip, Delete and Delete all by the same rules as the API (`PlanOperationRules`), and reads the plan again after every action, also a refused one. An item is paid on `/planned/{id}/pay` with the expense form itself: the values of the item come in as an `ExpenseDraft`, not as an expense being changed, so an archived category, account or card is not offered and the field says why it is empty. The page of the expense names the item it paid, and its delete question says that the item will be planned again. Chosen items are copied to the next month from the same page (see Copying below). Keyboard and screen reader: when an action removes the button that was used, the page moves the focus to the item that stays or takes its place, or to the title. On a phone the tables of the plan show each row as a block, with the name of the column in front of each value; the table roles are written in the markup so that they survive the changed display. The answer of a month says whether that month and the next one are past, current or future, and `/api/planned-expenses/{id}` returns one item with the kind of its month. A planned item is not an expense: it counts in no report and no budget until it is paid.

- **Past, current, future.** The server decides by its own clock in `Europe/Sarajevo` (`MonthKinds`). `PlanOperationRules` (in `Core/Planned`) is the table of what each kind of month allows: a past month accepts no new item and only a change of the note; all items can be deleted only in a future month.
- **Paying** (`POST /{id}/pay`) sends a whole expense, checked by the same `ExpenseValidator` as `POST /api/expenses`, and saves it and the link in one transaction. The state is checked first, so an item is paid once. A unique index on the expense id and a check constraint (*paid* exactly when there is an expense) guard the link.
- **The month view** answers with the items, the sums per currency (`PlanSums`), the budget warnings and what is not compared (`PlanBudgetCheck`, with the budgets of `BudgetTimeline`).
- **Copying** (`POST /copy`) makes *planned* items in the next month, the date moved by `CopyDateRules`. A month that has a plan is refused unless `replace` deletes it first, in the same transaction. On the page (`PlanCopy`) nothing is chosen in advance. `nextMonthKind` of the plan decides whether Copy and Delete all and copy are offered; the number in the second question is read from the next month, because the refusal does not say it. After a copy the plan of that month opens.
- **Deleting a whole month** (Delete all, and `replace` of a copy) sends the ids of the items the question was about. When the month has any other item, nothing is deleted (409), so an item added in another tab is never lost. Without the ids only a month without items passes.
- **Versions.** A change sends the version of the item, as for expenses; deletes do not.
- **A card always has its account** on an item (a check constraint), so asking whether the plan uses an account also covers its cards. The constraint only asks for an account; that it is the card's own account comes from `ReferenceChecks` when an item is added or changed (a card gives its account, another account is refused), and a copy takes both from such an item. The test-only seeding endpoint does not check this, so a test must send a matching pair.

## Groups

`/api/groups` holds groups of expenses; the pages are `/groups`, `/groups/new`, `/groups/{id}`, `/groups/{id}/edit` and `/groups/{id}/add`.

- **A group holds no money.** Its totals are computed per currency from the very expenses the answer returns, so the list and the total cannot differ.
- **Membership** is a table of its own (`GroupExpenses`) with the expense as the key, so an expense is in at most one group, and adding it does not change the version of the expense. The database does not check that the expense is the user's: the API does (400 "Expense is not valid.").
- **Deleting** a group keeps its expenses (cascade from the group only). Deleting an expense first removes its membership, in the same transaction.
- **Choosing expenses** uses the expense list with `noGroup=true`. A refused add names the expenses that cannot be added (`rejectedExpenseIds`), so the page drops only those and keeps the rest chosen.
- **Two requests at once:** adding, removing and deleting take the lock of the user's data; two equal names are stopped by a unique index.

## Export

`GET /api/expenses/export` returns all expenses that match the filters, search and sorting of the list, without pages. The list and the export build their query in one place (`Filtered` and `Ordered` in `ExpensesController`), so they cannot differ.

- **The format** is in `Core/Export/ExpenseCsv`: columns, BOM, `;`, decimal comma, CRLF, quoting, and an apostrophe before a text that a spreadsheet would run as a formula. An account number is never read for it.
- **One query** reads the expenses together with the names of the category, account, card and group, so there is no limit on the number of expenses.
- **The file name** is given by the server (the user's local date) in `Content-Disposition`, which CORS exposes to the web app.
- **The page** downloads with `HttpClient` (session cookie) and saves through a small script (`wwwroot/js/download.js`), so an error is a message and not a page of JSON. Export is off while the list on the screen is not the one that was asked for, and a double click makes one file.

## Dashboard

The start page (`/`) puts one month together. It has no endpoint and no table of its own: the page reads the budget, the plan, the newest expenses and the categories from the endpoints that already exist.

- **The month is in the address** (`/?month=yyyy-MM`), so it survives a reload and Back. An address without a month, or with one that is not valid, opens the current month. Whether a month is past, current or future comes from `TimeProvider` and the time zone of the user, not of the device.
- **The daily figures** are in `Core/Dashboard`. `MonthProgress` counts today both as a day that has passed and as a day that is left. `DailyRules` rounds the average per day half up, but cuts what is left per day and never rounds it up, because it is a limit. What is planned in KM and not paid is taken off first.
- **The split of the spending** (`SpendingSplit`) shows the five largest categories and the rest together. The order and the shares come from the rules of the reports.
- **The figures of the budget** are the ones the Budget page shows, from the same answer. Expenses in other currencies are listed as not included.
- **All or nothing.** If one of the four answers fails, the page shows one error with "Try again" and no figures: without the plan, for example, it would look as if there were nothing to pay.
- **Changing the month.** The old figures stay under their own month until the new ones arrive, clicks in the meantime are ignored, and an answer for a month that was left is dropped. When Previous or Next becomes disabled, the focus goes to the other button.

## Colors

`wwwroot/css/theme.css` has the colors chosen for the app as CSS variables, and gives the same colors to Bootstrap (`--bs-…`). `app.css` and the components use the variables or the color classes of Bootstrap. Another theme needs another set of values, and a dark one also needs what the variables do not cover: the alerts, the text "Close to the limit" (`text-warning-emphasis`), disabled fields, and the arrows and the calendar icon in the fields. Bootstrap has dark values for most of these (`data-bs-theme="dark"`).

- **A color is chosen by its contrast** (WCAG 2.1 AA): 4.5:1 for text and 3:1 for the border of a field, on the page and on a card. The red and the gray of Bootstrap are under it on this page color, so they are darker here. The axe checks of the UI tests measure the text on the real pages.
- **The alerts** keep the colors of Bootstrap.
- **The colors of the categories are data** and not a part of the theme: `CategoryPalette` in `Core`.

## Phone screens

The app is made for the mobile viewport of the test plan (390×844) without a separate version of any page.

- **A table with many columns becomes a list** (`stacked-table` in `app.css`): under 576 px every row is a block, and every value has the name of its column in front (`data-label`). The tables of the expenses, the budget, the plan, the groups and the dashboard work this way. The ARIA roles are written in the markup, because a changed `display` can take them away from a screen reader. The tables of the reports have four short columns and stay tables.
- **A long name breaks** (`text-break`, and every `.alert`): a name may have no space in it, and one such name would make the whole page wider than the screen.
- **`ScreenWidth` in the UI tests** measures the page and every box of a table with the longest names and amounts the app accepts.

## Keyboard focus

A browser drops the focus when the element that has it goes away or becomes disabled, and the keyboard then starts again from the top of the page. So a page moves the focus itself when an action takes its place away. The rule (ET20):

1. The button that was used, when it is still there (a save or a sign-out that failed, "Try again" that failed again).
2. The button that replaced it (Archive and Restore, Reveal and Hide; Next and Previous on the last and first page).
3. The first field of a form that opened on the page; when the form closes, the button that opened it.
4. Otherwise the item that took the place, or the title.

- **`focusIfLost`** (`js/focus.js`, called through `FocusExtensions`) moves the focus only when it is lost, so a user who went to another field while the answer was on its way stays there. The script is loaded with the page, because a save that fails without a connection needs it too.
- **`BusyButton`** is a button that is disabled while its work runs and takes the focus back afterwards. The forms use it for Save. A page with several actions keeps a `focusAfter`, which is asked after the render, when the new place is on the page.
- **`LoadError`** is the message of data that could not be loaded, with "Try again", the same on every page and form. When it appears and the focus is lost, for example because the list went away with the button that was used, the focus goes to "Try again". When the data is loaded, it goes to the title. A page that chooses a place after an action does so only when its data was read again.
- **"Not found"** is the `h1` of its page and gets the focus, so a screen reader reads it.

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
- **Test-only endpoints** (`/api/test/*`) are mapped only in the Test environment and require a session. One of them makes a planned item in any month, which the public API refuses for a past month. In that environment the API does not start on a database without `E2E` in its name. The API and UI tests check once, before the first test, that the running API has these endpoints, so they never write into the database you use by hand.

## Where to test what

| Behavior | Level |
|---|---|
| Email, password and return-address rules; account number, bank catalog, names, card digits; category names, colors, default color and sort order; expense amount, date and daylight saving time, payment method × account × card, text lengths, list parameters, search pattern; report periods and their navigation, report parameters, shares, bar lengths, the order of report lines, the text of amounts; budget months, the timeline of changes, the question about past months, the used part and the thresholds; planned items, the operation table of a month, the moved date of a copy, plan sums and the comparison with the budget; group names and periods; the format of the exported file; the daily figures of the dashboard, the passed part of the month and the split of the spending | Unit |
| Web handling of API answers and failures | Unit (fake HTTP handler) |
| Lockout timing, session store, database constraints (unique indexes, foreign keys, cascade delete), cookie attributes; two requests at the same moment (same category name, last two active categories, two changes of one expense, two saves of one budget, two payments or two copies of a plan, a delete of what is being used, two adds to groups); the name of the exported file with a fake clock, an export of more than 2100 expenses; the operation and copy tables of the plan and the change of month at midnight with a fake clock; the date rules of an expense with a fake clock; how the database stores amounts, offsets and versions; migrations | Integration |
| Status codes, protection of every endpoint, access to another user's accounts, cards, categories and expenses; expense filters, search, sorting, paging and totals; what expenses mean for categories, accounts and cards; report periods and totals, the report against the expense list, other users' data, archived and renamed categories and accounts; budgets from a month on, the comparison with spending and its states, month and category validation; the whole planned expense API: paying, the link with the expense, sums and warnings, copying, past and future months; groups and their expenses; the content of the exported file, read with another CSV parser | API |
| User flows, redirects, messages, forms (country follows the IBAN, question about a card, restore of an archived category, payment method × account × card choices, pasted amounts, the list with filters, order and paging, two tabs changing one expense, the report page with a set browser clock and time zone, slow answers held back with `Page.RouteAsync`, the chart and its table, the budget page with its question, warnings and first and last month, choosing expenses for a group, the download of the export, the dashboard with its month in the address and the same figures as on the Budget page), accessibility (axe, including the dashboard and the expense, report, budget, plan and group pages) and the width of a phone | UI |
