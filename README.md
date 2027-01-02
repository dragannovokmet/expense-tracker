# Expense Tracker

[![CI](https://github.com/dragannovokmet/expense-tracker/actions/workflows/ci.yml/badge.svg)](https://github.com/dragannovokmet/expense-tracker/actions/workflows/ci.yml)

A personal expense tracking app, built as a **QA portfolio project**. The focus is on how the product is tested: test strategy, test design, manual test artefacts and automation at every level.

> 🚧 Work in progress. Features are being added phase by phase.

<p>
  <img src="docs/images/dashboard.png" alt="Dashboard on a wide screen: budget, spent, remaining and daily average of the month, budgets of the categories, spending by category, what is still to pay and the latest expenses" width="70%">
  <img src="docs/images/dashboard-phone.png" alt="The same dashboard on a phone: the four figures are two by two, the rest is one under another" width="24%">
</p>

## What works today

**Dashboard** (phase 1b): the start page. How much of the budget of the month is spent and how much of the month has passed, what is left for a day after the planned expenses that are not paid yet, the budgets of the categories, the split of the spending, what is still to pay and the latest expenses.

**Authentication** (phase 1a): registration, sign-in, sign-out, lockout after 5 failed attempts, server-side sessions in an `HttpOnly` cookie, and pages and API endpoints that are protected by default.

**Accounts and cards** (phase 1a): bank accounts (IBAN checks for about 80 countries, bank recognition for Bosnia and Herzegovina) and online accounts (PayPal, AirCash...), cards with their last 4 digits, archive and delete rules.

**Categories** (phase 1a): 9 predefined categories per user, own categories with a fixed color palette, names unique without case and diacritics, archive, restore and delete, and at least one category always stays active.

**Expenses** (phase 1a): add, change, delete and list expenses in the web app and through the API, with amounts that are never rounded, local-time dates with daylight saving rules, payment method × account × card rules, filters, diacritic-insensitive search, sorting, paging, totals per currency and protection against lost updates. The list keeps its filters while you move between pages, and the number of an account with expenses is changed only after a question.

**Reports** (phase 1b): spending per day, week or month with Previous and Next, a total per currency (never mixed), the split by category and by account (archived and "No account" included), shares with one decimal, and a bar chart with a table that says the same in words. "Today" is decided in the time zone of the user, and the UI tests set the browser clock to test it.

**Budget** (phase 1b): a monthly budget, overall and per category, valid from its month until the next change, with a question before past months change. The page shows spent, remaining and the used part (cut, never rounded up), lists other currencies as not included, and warns in words at 80%, at 100% and over the budget.

**Planned expenses** (phase 1b): plan an expense for a month, pay it (which makes a linked expense) or skip it, compare planned, paid and still to pay with the budget, copy chosen items to the next month, with rules for past, current and future months.

**Groups** (phase 1b): collect expenses that belong together, such as a trip, and see their total per currency. An expense is in at most one group; adding it changes no report, budget or the expense itself. Expenses are chosen across pages and searches.

**Export** (phase 1b): the expense list, as filtered and sorted, as a CSV file that Excel opens with a double click (UTF-8 with BOM, `;`, decimal comma). Account numbers are never in it, and a text that looks like a formula is written so that it does not run.

## QA documentation

| Document | Content |
|---|---|
| [Test plan](docs/test-plan.md) | Scope, risks, test levels and environments |
| [User stories](docs/user-stories/) | Requirements with acceptance criteria |
| [Test cases](docs/test-cases/) | Test design: data, technique, level, expected result |
| [Traceability matrix](docs/test-cases/traceability.md) | Acceptance criterion → test cases → automated tests |
| [Exploratory testing](docs/exploratory/) | Charters and notes of the manual sessions |
| [Architecture](docs/architecture.md) | Layers, the path of a sign-in and an add-account request, and the rules behind accounts, categories, expenses, reports, budgets, planned expenses, groups, the export and the dashboard; colors and phone screens |

## Tech stack

- **App:** .NET 10, ASP.NET Core Web API, Blazor WebAssembly, EF Core, SQL Server
- **Tests:** xUnit v3, NUnit, Playwright for .NET (API and UI)
- **CI:** GitHub Actions with a SQL Server container

## Test levels

| Level | Tooling | What it covers |
|---|---|---|
| Unit | xUnit v3 | Domain logic |
| Integration | xUnit v3 + `WebApplicationFactory` | API with a real database, in-process |
| API (black-box) | Playwright `APIRequestContext` + NUnit | The running API over HTTP |
| UI end-to-end | Playwright + NUnit | User flows in a real browser |

## How AI is used

This project is built with an AI assistant, Claude Code. It drafts user stories, test cases, code, automated tests and documents, runs the tests and looks for the cause when one fails. It works under written rules in [CLAUDE.md](CLAUDE.md): for example, expected values in tests come from the requirements and never from the code, every test creates its own data, and real bank statements and personal data never enter the repository. I decide what is built and how it is tested, and I review and approve every change. Nothing is pushed or published without my confirmation.

## Running locally

These steps are for Windows, because LocalDB exists only there. Install first:

| What | Note |
|---|---|
| [Git](https://git-scm.com/downloads/win) | |
| [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) | 10.0.403 or a newer 10.0 version |
| [Visual C++ Redistributable (x64)](https://aka.ms/vc14/vc_redist.x64.exe) | LocalDB needs it. Without it the LocalDB installer can stop with "Service 'SQL Server VSS Writer' failed to start" (error 1603) |
| [SQL Server LocalDB](https://learn.microsoft.com/sql/database-engine/configure-windows/sql-server-express-localdb) | Take **2022**: in the SQL Server 2022 Express installer choose to download the media, then LocalDB. 2019 works too; 2025, which the page offers first, is not checked. `sqllocaldb versions` shows what is installed |

Then open a new terminal, so that it finds the new programs, and get the code:

```bash
git clone https://github.com/dragannovokmet/expense-tracker.git
cd expense-tracker
```

Windows does not run PowerShell scripts by default. That is why the commands below that run a script have `-ExecutionPolicy Bypass`: it allows only that one script and changes no setting.

### 1. Unit and integration tests (nothing to start)

```bash
dotnet build
dotnet test --project tests/ExpenseTracker.UnitTests
dotnet test --project tests/ExpenseTracker.IntegrationTests   # uses LocalDB ExpenseTracker_IntegrationTests
```

### 2. Use the app by hand

One command starts the API and the web app in the background (builds first, waits until both answer) and another stops exactly those two:

```powershell
powershell -ExecutionPolicy Bypass -File scripts/start-app.ps1 -Open    # -Open opens http://localhost:5190; -NoBuild skips the build
powershell -ExecutionPolicy Bypass -File scripts/stop-app.ps1
```

It uses your own database `ExpenseTracker` (the `http` profile). Or start them yourself, in two terminals:

```bash
dotnet run --project src/ExpenseTracker.Api --launch-profile http   # http://localhost:5180, database ExpenseTracker
dotnet run --project src/ExpenseTracker.Web --launch-profile http   # http://localhost:5190
```

To try the app with data in it, start it and create a user with three months of invented expenses. The tool prints the email and the password:

```bash
dotnet run --project tools/ExpenseTracker.SampleData
```

### 3. API and UI tests (the app must be running, in this order)

**Stop the app from step 2 first** (`stop-app.ps1`, or Ctrl+C in its two terminals). It uses the same port, so the API below could not start. The tests check this once at the beginning: when the API was not started with the `e2e` profile, they all fail at once with a message that says so, and nothing is written into your own database.

These tests run against a **running** app with its own database, `ExpenseTracker_E2E` (created on the first start). The API has to be started with the **`e2e` profile**, not `http`: the `http` profile uses your own `ExpenseTracker` database and does not have the test-only endpoints.

```bash
# Terminal 1: API in the Test environment, http://localhost:5180
dotnet run --project src/ExpenseTracker.Api --launch-profile e2e

# Terminal 2 (UI tests only): web app, http://localhost:5190
dotnet run --project src/ExpenseTracker.Web --launch-profile http

# Terminal 3: install the Playwright browser once (after a build), then run the tests
powershell -ExecutionPolicy Bypass -File tests/ExpenseTracker.UiTests/bin/Debug/net10.0/playwright.ps1 install chromium
dotnet test --project tests/ExpenseTracker.ApiTests    # needs only the API
dotnet test --project tests/ExpenseTracker.UiTests     # needs the API and the web app
```

| Tests | Need running | Database |
|---|---|---|
| Unit | nothing | none |
| Integration | nothing (the API runs in the test process) | `ExpenseTracker_IntegrationTests` |
| API | API with `--launch-profile e2e` | `ExpenseTracker_E2E` |
| UI | API with `--launch-profile e2e` and the web app | `ExpenseTracker_E2E` |

The UI tests run in Chromium. For Firefox, install it (`playwright.ps1 install firefox`) and set the environment variable `BROWSER` to `firefox`. WebKit needs Linux, because the Playwright WebKit for Windows has no date fields and tests that enter a date fail there:

- **On your own Linux machine:** install it with `playwright.ps1 install --with-deps webkit` and set `BROWSER` to `webkit`. LocalDB exists only on Windows, so run SQL Server in a container and set the connection strings, as CI does (`.github/workflows/ci.yml` and `.github/actions/`).
- **In CI:** start the workflow by hand and choose `webkit`. This needs write access to the repository; without it, use a fork.

The UI tests start several browsers at the same time, so on a slow computer the first few can run out of time. Run such a test again by its name: `--filter "Name=<test name>"`.

On a computer with little memory (seen once, with 4 GB) the API tests can also run out of time or get error 500 while SQL Server waits for memory. Close other programs, run `dotnet build-server shutdown` to stop what the build left running, and run the tests again.

Other addresses can be set with the `API_BASE_URL` and `WEB_BASE_URL` environment variables. CI does the same steps, see `.github/workflows/ci.yml`.

## Author

Dragan Novokmet, QA Engineer · [LinkedIn](https://www.linkedin.com/in/dragan-novokmet)
