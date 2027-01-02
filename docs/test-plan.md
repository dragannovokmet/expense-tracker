# Test Plan: Expense Tracker, Phase 1 (Web + API MVP)

| | |
|---|---|
| **Document version** | 0.24 (draft) |
| **Author / QA owner** | Dragan Novokmet |
| **Status** | Draft, under review |
| **Last updated** | 2027-01-02 |

## 1. Purpose

This plan describes how Phase 1 of Expense Tracker will be tested: what is in scope, which risks drive the testing effort, which test levels and techniques are used, how test data and environments are handled, and when testing is considered complete.

The plan is a living document. It is updated when scope, risks or the approach change, and every change is recorded in the revision history.

## 2. Scope

### 2.1 In scope

**Phase 1a: core**

| Area | Features |
|---|---|
| Authentication | Registration, sign-in, sign-out, access to protected pages and endpoints |
| Accounts | Bank accounts: create, view, edit, archive, restore and delete; country selection; account number and IBAN validation; bank recognition for Bosnia and Herzegovina; user-defined banks; changing the account number with a confirmation. Online accounts (PayPal, AirCash, Revolut and similar) with a provider instead of an account number. Cards on bank and online accounts: name, last 4 digits, card type, virtual flag; edit, archive, restore and delete. One account number can be added once per currency |
| Categories | Predefined categories (a copy per user, sorted by name with Other last); create, rename, recolor (fixed palette), archive, restore and delete custom categories; names unique without case and diacritics; at least one active category |
| Expenses | Create, view, edit and delete expenses, including description, note and currency (KM, EUR, USD, CAD); payment method and the account and card it was paid from; amounts with a decimal comma or point; list with filters (including "No account"), search that ignores diacritics and treats special characters as text, sorting and paging; input validation; the date rule by local day, including daylight saving time changes; concurrent edits |

**Phase 1b: reports and budget**

| Area | Features |
|---|---|
| Reports | Daily, weekly (Monday to Sunday) and monthly totals, overall, per category and per account (expenses without an account in their own group), with a chart. Totals are calculated **per currency**; amounts in different currencies are never added together |
| Budget | Monthly budget in KM for a calendar month, overall and per category, valid from a month until the next change; budgets of past months can be entered and corrected after a question; budget vs actual (other currencies are listed as not included); warnings at 80% and 100% |
| Planned expenses | Planned items for the current and future months with an optional expected date and an amount in any currency; statuses planned → paid / skipped, and a skip can be undone; "Pay" creates a linked actual expense; plan vs actual per item and per month; the plan compared with the budget; copying selected items to the next month; delete and edit rules for future, current and past months; an unpaid item of a past month can still be paid or skipped |
| Expense groups | Groups such as "Basket" that collect real expenses, each keeping its own date and category; an expense is in at most one group; expenses are added on the page of the group; the group total is always calculated, per currency |
| Export | Export of the filtered expense list, from all its pages, to CSV (UTF-8 with BOM, `;`, decimal comma) |
| Dashboard | The start page for one month, in KM: budget, spent, remaining, daily average and the amount per day that is left after unpaid planned items; budgets of categories with their states; the spending split by category; what is still to pay; the latest expenses |

### 2.2 Out of scope for Phase 1

| Item | Reason |
|---|---|
| Smart categorization and AI features | Phase 2 |
| Android app | Phase 3 |
| Payment capture from notifications, statement import, reconciliation | Phase 4 |
| Booked amount in KM taken from the bank statement for card payments in a foreign currency | Phase 4, as part of reconciliation |
| Reminders for planned expenses | Phase 3, as Android notifications |
| Transfers between own accounts (cash withdrawal, credit card repayment, foreign currency to current account, top-up of an online account) | Phase 4. In Phase 1 they are not recorded; a transfer is never an expense |
| Income and the balance of online accounts | Phase 5 |
| Sub-accounts (one account with several currencies under one name) | Phase 5, together with account balances. In Phase 1 each currency is a separate account with its own name |
| Bank accounts in countries without IBAN (for example the United States and Canada) | Added as a feature when needed; there is no rule to validate their account numbers |
| Choosing a time zone per user | Later, with localization. In Phase 1 every user's time zone is `Europe/Sarajevo` |
| Localization (Serbian, Bosnian, Croatian), including number formats with a thousands separator | Phase 5 |
| Demo mode | Decided after Phase 1, together with the public demo |
| Load and performance testing | Single-user personal app at this stage; basic response times are watched in CI only |
| Penetration testing | Not planned. Authentication and authorization are tested functionally (see risk R2) |
| Branded browsers (Chrome, Edge) and real Safari | Chrome and Edge are covered through Chromium, which uses the same engine. Real Safari on macOS and iOS is not tested; WebKit in Playwright is the closest approximation (section 5.1) |

## 3. References

- User stories with acceptance criteria: `docs/user-stories/` (the status of each file is in its `README.md`)
- Test cases and traceability matrix: `docs/test-cases/` (written per feature area, before it is implemented)
- Project and test rules: `CLAUDE.md`

## 4. Risk analysis

Testing effort is driven by risk. Each risk is rated for likelihood (L) and impact (I) from 1 (low) to 3 (high). The risk score is L × I and sets the test priority.

- **Product risks** are risks that the app itself fails or behaves incorrectly. Testing reduces them.
- **Project risks** are risks to the work of building and testing the app. Decisions and process changes reduce them, not tests.
- **Impact** is the consequence for the user:
  - 3: wrong money, lost data or another user's data
  - 2: a feature is wrong but the user notices it and can work around it
  - 1: a minor inconvenience
- **Likelihood** is an estimate, not a measurement. It is based on:
  - the complexity of the logic and the number of conditions
  - new code versus a mature library
  - measures that already prevent the defect, such as `decimal` for money
  - defects found so far

  Ratings are reviewed as testing finds defects.
- **Risk IDs are permanent.** Tests, the traceability matrix and bug reports refer to them, so the table stays in ID order and IDs are never renumbered. The score, not the position in the table, sets the priority.

### 4.1 Product risks

| ID | Risk | L | I | Score | How testing addresses it |
|---|---|---|---|---|---|
| R1 | Money is calculated, rounded or written incorrectly (totals, budget percentages, remaining amount, the thousands separator in amounts on the page) | 2 | 3 | **6** | Unit tests with boundary values and decimal edge cases; API and SQL checks that stored amounts match what was entered |
| R2 | A user can see or change another user's data (accounts, expenses, categories, banks): through a missing authorization check, or by getting into another user's account (weak sign-in protection, duplicate accounts, an exposed password, a redirect to a fake site) | 2 | 3 | **6** | Dedicated API tests for every endpoint with two users; unauthenticated requests rejected (401); foreign resources not found (404); tests for wrong credentials, lockout, duplicate emails, password storage and return addresses |
| R3 | Report periods, the daily figures of the dashboard or date rules are wrong at boundaries (week start, month end, leap year, year change, time of day, daylight saving time, a local time that does not exist or happens twice) | 3 | 2 | **6** | Controlled clock (`TimeProvider`); boundary value tests on period start and end; decision table for period × date; days when daylight saving time starts and ends; just after local midnight, when the local and the UTC date differ |
| R4 | Invalid account numbers are accepted or valid ones rejected (check digits, length, country format) | 2 | 2 | 4 | Data-driven tests with valid and invalid IBANs and BBANs; equivalence partitions per country; mod 97 boundary cases |
| R5 | Bank is recognized incorrectly from the account number | 2 | 2 | 4 | Data-driven tests over the bank code catalog; unknown codes fall back to manual entry |
| R6 | Validation gaps let invalid data into the database (registration: email and password rules; accounts and cards: names, duplicate names, last 4 digits, a full card number, provider, account type; categories: names, duplicate names, colors, the last active category; expenses: zero or negative amounts, future dates, too-long text, missing required fields; budgets and reports: amounts, months, periods and dates; planned expenses, groups and the export: required fields, names, months, dates and filters) | 2 | 2 | 4 | Boundary values and equivalence partitions at API and UI level; database checks |
| R7 | Deleting, archiving or renaming a category, account or card corrupts or hides related expenses, budgets, planned expenses or report totals, or deleting a group deletes its expenses | 2 | 3 | **6** | State transition tests for categories and accounts; checks that history and reports stay correct; a category, account or card used by a planned expense cannot be deleted; deleting a group keeps its expenses |
| R8 | Filters, search, sorting or paging return wrong or incomplete results, or a report, budget, plan, group, dashboard or exported file is incomplete or looks empty when it could not be loaded | 2 | 2 | 4 | Combination tests with pairwise selection; boundaries of page size and last page; search with and without diacritics, in different letter case and with special characters; return to page 1 after a filter change |
| R9 | CSV export is wrong or unsafe (decimal separator, encoding of local characters such as č, ć, š, đ, ž; formula injection through text fields) | 2 | 2 | 4 | Content checks of the exported file; values starting with `=`, `+`, `-`, `@` are neutralized |
| R10 | Budget warnings appear at the wrong moment or not at all | 2 | 2 | 4 | Boundary values around 80% and 100% (just below, exactly at, just above) |
| R11 | Sign-in and session problems: sign-in does not behave as described, the user stays signed in after sign-out, or protected pages are reachable without signing in | 1 | 3 | 3 | UI and API tests for sign-out and for direct navigation to protected URLs |
| R12 | Accessibility barriers prevent keyboard or screen reader use | 2 | 1 | 2 | Automated axe checks on main pages; automated checks that an action does not lose the keyboard focus; manual keyboard-only pass during exploratory sessions |
| R13 | Amounts in different currencies are added together as if they were one currency (10 EUR + 10 KM shown as 20), or are shown in the wrong currency (the currency of an account with expenses is changed) | 2 | 3 | **6** | Reports, budget and group totals tested with mixed currencies; each currency has its own total; equivalence partitions per currency |
| R14 | Copying a plan to the next month produces wrong dates or duplicates, a change of a plan or a budget silently changes other months, or a closed month can be changed | 2 | 3 | **6** | Boundary values on day 28–31, leap year and December → January; copying into a month that already has a plan changes nothing; decision table for month type × operation × paid or unpaid item; timeline tests of which budget is valid in which month |
| R15 | A group total differs from the sum of its expenses, planned amounts are counted as spent, or a planned item and the expense that paid it do not match | 2 | 3 | **6** | Invariant checks after adding, editing and deleting expenses in a group; reports checked with planned and paid items in the same month; state transition tests of a planned item and its expense |
| R16 | A database migration loses or corrupts existing data | 1 | 3 | 3 | Migrations applied to a database that already contains data; row counts and key values checked before and after |
| R17 | A double click or double submit creates the same expense or another record (an account, a card, a category, a budget, a planned item, a group) twice, or pays a planned item twice | 2 | 2 | 4 | UI test with a double click on save; API test with the same request sent twice; integration test with two requests at the same moment |
| R18 | Two edits of the same expense or planned item overwrite each other (lost update), or a record added, changed or deleted in another tab is not handled | 1 | 3 | 3 | Edit the same expense in two browser contexts; the second save is rejected (409) and the first change is kept; repeated delete of the same expense; the same for planned items; delete in one tab, change in another; add an item in one tab while the other asks about deleting the whole plan |
| R19 | An amount is read differently from what the user meant (decimal comma or point, thousands separator, pasted value, third decimal) | 2 | 3 | **6** | Equivalence partitions of input formats; boundary values on the number of decimals; UI tests for typing and pasting; API tests that reject three decimals; database check of the stored amount |
| R20 | An expense or a planned item is linked to the wrong account or card (a card of another account, an account guessed by the app, an archived account cleared on edit or when a planned item is paid) | 2 | 2 | 4 | Decision table payment method × account type × card; API test with a card that does not belong to the account; edit of an expense, and payment of a planned item, with an archived account |

### 4.2 Project risks

| ID | Risk | Mitigation |
|---|---|---|
| P1 | Flaky UI tests reduce trust in the suite | No fixed waits; auto-waiting assertions; independent tests with unique data; stability gate of 10 consecutive green runs before Phase 1 exit |
| P2 | AI-generated code or tests contain mistakes that look correct | Every change is reviewed by the QA owner, with a separate Claude chat session as a second reviewer; expected values in tests come from the requirements, not from the code; for important rules, a deliberate mistake is put into the code to check that the tests fail |
| P3 | Real personal or banking data ends up in the public repository | Synthetic data only (see section 7); review before every push |
| P4 | Single person in the QA role; no independent tester | Exploratory sessions with written charters; a separate Claude chat session as a second pair of eyes |
| P5 | Scope creep: new ideas keep entering Phase 1, so the phase never ends | Each new idea first goes into the project plan with a target phase. It enters Phase 1 only by a conscious decision, together with an update of this test plan. |
| P6 | Limited time: the project is built alongside a full-time job | Small steps; each feature is finished to its Definition of Done before the next one starts |
| P7 | Local and CI environments differ (Windows and LocalDB versus Linux and a SQL Server container, time zones) | The same tests run in both environments; time comes from `TimeProvider`; the CI runner is pinned to `ubuntu-24.04` |

## 5. Test approach

### 5.1 Test levels

| Level | Tool | Focus | Runs |
|---|---|---|---|
| Unit | xUnit v3 | Domain rules in `Core`: money, periods, budget, validation, account number checks | Every push |
| Integration | xUnit v3 + `WebApplicationFactory` | API with a real database, in-process: persistence, migrations, error handling | Every push |
| API (black-box) | Playwright `APIRequestContext` + NUnit | The running API over HTTP: status codes, validation messages, response shape, authorization | Every push |
| Database checks | SQL (Dapper) inside API and integration tests | Data is stored exactly as the API reports | With API and integration tests |
| UI end-to-end | Playwright + NUnit | Key user flows in a real browser | Every push (Chromium). Firefox and WebKit: one full run before the stability gate of Phase 1, started by hand in CI with a choice of browser; a nightly run may come after Phase 1 |
| Accessibility | axe-core for Playwright | WCAG 2.1 AA rules on main pages | Every push, as part of the UI tests |
| Manual check | Microsoft Excel | The exported CSV file opens correctly with a double click; not possible in CI | Before Phase 1 exit and after a change of the format |
| Exploratory | Manual, session-based | Areas where scripted tests are weak: usability, unexpected input, combinations | Six sessions, each feature area in one of them, in parallel with other work; not a condition for Phase 1 exit (section 5.4) |

**Smoke tests.** A small set of existing API and UI tests is marked with `[Category("Smoke")]`. On the API they check the health endpoint, sign-in and adding an expense that is then in the database. In the UI they check that the web app loads and reaches the API (the sign-in page), registration, sign-in, adding an expense that then appears in the list, and the dashboard with the figures of the month. No separate smoke tests are written. The smoke set runs:
- first in CI, after the unit tests. If it fails, the integration tests and the full API and UI suites are not started (fail fast). After it, the integration and API tests and five parts of the UI suite run at the same time, each part with its own database.
- locally before an exploratory session.
- after a deployment, once a public demo exists.

The health check alone is not a smoke test. It only shows that the API is running and can reach the database.

**Automation principle.** A check is automated at the lowest level that can catch the defect. Business rules are covered by unit tests; the API layer checks contracts and authorization; UI tests cover the flows a user really goes through, not every rule again. UI tests prepare their data through the API and only verify the behavior under test.

### 5.2 Test design techniques

| Technique | Where it is used |
|---|---|
| Equivalence partitioning | Amounts and amount input formats (decimal comma, decimal point, thousands separator), text lengths, account number formats per country, account types (bank, online), card types, filter values |
| Boundary value analysis | Amount limits, date limits, page sizes, budget thresholds (80%, 100%), report period start and end; day 28–31 when copying a plan; month change at 23:59 and 00:00 in the user's time zone; days when daylight saving time starts and ends; 2 and 3 decimals in an amount |
| Decision tables | Report period × date; budget state (no budget, under, warning, over); category state × action; payment method × account type × card; month type (future, current, past) × operation × paid or unpaid planned item |
| State transition testing | Category lifecycle (active, archived, deleted only without expenses); account lifecycle, for bank and online accounts; card lifecycle (active, archived, deleted only without expenses); sign-in session; planned item (planned → paid or skipped; no return from paid while linked to an expense) |
| Pairwise testing | Combinations of list filters and sorting |
| Error guessing and checklists | Empty input, whitespace only, local characters, very long input, double submit, browser back button, pasted values, the same record open in two tabs |
| Exploratory testing | Charters per feature area, time-boxed to 60–90 minutes, notes kept in `docs/exploratory/` (section 5.4) |

### 5.3 Test types

- **Functional:** each acceptance criterion has at least one positive and one negative test.
- **Data integrity:** what is shown in the UI, returned by the API and stored in the database must match.
- **Authorization:** each endpoint is tested with no user, with the owner and with a different user.
- **Cross-browser and responsive:** Chromium on every push, Firefox and WebKit once before Phase 1 exit (section 5.1); desktop (1280×720) and mobile (390×844) viewports for main flows.
  WebKit counts only on Linux (CI): the Playwright WebKit for Windows has no date fields, so tests that enter a date fail there.
- **Accessibility:** automated axe checks, automated checks of the keyboard focus after an action, and a manual keyboard-only pass.
- **Regression:** the full automated suite runs on every push; every fixed defect gets a regression test.

### 5.4 Exploratory sessions

| Session | Areas | Main risks | Time box |
|---|---|---|---|
| 1 | Authentication and categories | R2, R7, R11, R12 | 60 min |
| 2 | Accounts and cards | R4, R5, R7, R12, R20 | 60 min |
| 3 | Expenses and export, with the manual check in Excel (TC-CSV-016) | R8, R9, R11, R12, R18, R19, R20 | 90 min |
| 4 | Reports and dashboard | R1, R3, R8, R12, R13 | 75 min |
| 5 | Budget | R1, R10, R12, R14 | 60 min |
| 6 | Planned expenses and groups | R12, R14, R15, R18, R20 | 90 min |

The charters, the preparation and the rules for findings are in `docs/exploratory/`. Every session ends with a keyboard-only pass. Each finding is a bug (GitHub Issue), a question (decision by the QA owner) or an idea (project plan).

**Schedule** (decided 2026-12-31): the sessions are done one by one, next to the other work, and may continue during Phase 2. The same goes for the check with a screen reader (Narrator) and on a real phone. They are agreed work, but not a condition for Phase 1 exit:
- The test summary report of Phase 1 lists which of them are done and which are open, so the remaining risk is visible.
- A Critical or High defect found later is fixed before work on new features continues. Every other finding gets a decision, as in section 9.

## 6. Test environments

| Environment | Database | Purpose |
|---|---|---|
| Local, manual use | LocalDB `ExpenseTracker` | Development, debugging, exploratory testing. Automated tests never write to this database. |
| Local, integration tests | LocalDB `ExpenseTracker_IntegrationTests` | Integration tests. The database is dropped and migrated again at the **start** of each run, so every run begins clean; data is kept after the run for debugging. |
| Local, API and UI tests | LocalDB `ExpenseTracker_E2E` | API and UI tests against the running app, started with the `e2e` launch profile (Test environment, test-only seeding endpoint enabled). Before the first test, both suites check that the running API has this profile, and stop if it does not. Set up together with the first feature that writes data (registration). |
| CI (GitHub Actions, `ubuntu-24.04`) | SQL Server container | All automated tests on every push and pull request, in Chromium; in Firefox or WebKit when started by hand. The container is new for every job. |

- **Time control:** the app reads the current time from an injected `TimeProvider`. In tests the clock is fixed, so period boundaries can be tested for any date.
- **Time zones:** the server and CI run in UTC. In Phase 1 every user's time zone is `Europe/Sarajevo` (UTC+1, UTC+2 in summer), and "today" is calculated in that zone.
- **Test-only endpoints** (for example data seeding) exist only in the Test environment and are checked to be unavailable elsewhere.

## 7. Test data

- **Synthetic data only.** No real names, account numbers, bank statements or notifications are committed. This applies to the code, the tests and the documentation.
- **Valid test account numbers** are generated with correct check digits, using real bank codes from the public catalog but invented account numbers.
- **Three kinds of test data:**

| Kind | How it is created | Example |
|---|---|---|
| Reference data | Seeded by migrations, or part of the code; read-only for tests | Predefined categories (code, copied to each user at registration; a migration copied them once for existing users), BiH bank catalog (code) |
| Per-test data | Created by each test through builders, the API or the seeding endpoint, with unique values | A unique user per test class with its own accounts and expenses |
| Synthetic bulk data | Generated with Bogus by `tools/ExpenseTracker.SampleData` for exploratory sessions, through the public API and for a new user each time; automated tests do not use it | Three months of invented expenses |

- **Each test creates the data it needs** and does not rely on data left by other tests. Shared, unexplained data ("mystery guest") is avoided, because a test should show everything it depends on.
- **Test data builders** keep test setup short and readable.

## 8. Entry, exit and suspension criteria

### 8.1 Entry criteria (per feature)

- User story with acceptance criteria is written and reviewed.
- Test cases are designed and linked in the traceability matrix.
- The feature builds and the existing suite is green.

### 8.2 Exit criteria (Phase 1)

- All Phase 1 user stories are implemented and every acceptance criterion is covered by at least one test (traceability matrix complete).
- All automated tests pass in CI.
- The UI suite has run once in Firefox and WebKit, before the 10 runs, and its findings are handled. ✅ 2026-12-30: 526 of 526 in both ([Firefox](https://github.com/dragannovokmet/expense-tracker/actions/runs/52721442366), [WebKit](https://github.com/dragannovokmet/expense-tracker/actions/runs/52721446767)), no defect in the app. Run again on 2027-01-01, after the changes of the keyboard focus and of deleting a whole plan: 611 of 611 in both ([Firefox](https://github.com/dragannovokmet/expense-tracker/actions/runs/53187780407), [WebKit](https://github.com/dragannovokmet/expense-tracker/actions/runs/53187784248)). One WebKit job was started again, because the download of system packages took longer than its time limit.
- The suite has passed **10 consecutive runs** without a flaky failure. The runs are full CI runs in Chromium, counted like this:
  - A job that stops before its tests start (for example, a slow download on the GitHub machine) does not break the series. Only that job is run again, on the same commit, and the reason is written down.
  - Every failed test sets the count back to zero, also when the GitHub machine is suspected. Otherwise a flaky test could be excused by the machine. A job that stops while its tests are running counts as a failed test.
  - A change of the app, the tests or the CI also sets the count back to zero. A change of documents does not.
  - A run longer than 10 minutes does not break the series, but it is written down. If it repeats, the UI part `planned-layout` is split.
- No open defects of severity Critical or High. Medium and Low defects are either fixed or documented with a decision.
- The exploratory sessions are prepared: charters, sample data and the bug report template (section 5.4). ✅ 2026-12-30
- The README lets someone set up and run the project on a clean machine. ✅ 2027-01-02: every step was followed in a new Windows Sandbox (4 GB of memory) and no command had to be changed. The full UI suite was run only in the first pass, in another Sandbox: 608 of 611; the other 3 ran out of time and then passed three times in a row. In the new Sandbox, the first run of the API and UI smoke tests failed (414 of 532 and 2 of 5), while SQL Server waited for memory. The same tests then passed without a change (API 532 of 532 three times, UI smoke 5 of 5 twice). The cause of the first failure is not proven; the README has a note about it.
- A test summary report for Phase 1 is written. It names the manual checks that are still open.

**Not exit criteria:** completing the exploratory sessions, the screen reader check and the check on a real phone (section 5.4).

### 8.3 Suspension and resumption

Testing of a feature is suspended when the build or the deployment of the app is broken, or when a blocking defect prevents meaningful testing. It resumes when the cause is fixed and the smoke set (section 5.1) passes.

## 9. Defect management

- Defects are reported as **GitHub Issues** using the bug report template (`.github/ISSUE_TEMPLATE/bug_report.yml`): summary, steps to reproduce, expected result, actual result, environment, severity, how it was found, evidence (screenshot, Playwright trace, logs).
- **Severity** describes the impact on the product:

| Severity | Meaning | Example |
|---|---|---|
| Critical | Data loss, wrong money calculations, or one user can access another user's data | Budget total ignores some expenses |
| High | A main feature does not work and there is no workaround | Expense cannot be saved |
| Medium | A feature works partly or a workaround exists | Filter by category ignores archived categories |
| Low | Cosmetic issue or minor inconvenience | Misaligned label |

- **Priority** (P1–P3) is set separately and decides the order of fixing.
- **Lifecycle:** New → Confirmed → In progress → Fixed → Verified → Closed (or Rejected / Won't fix with a reason). A defect is closed only after it is verified and a regression test exists.

## 10. Deliverables

| Deliverable | Location |
|---|---|
| Test plan (this document) | `docs/test-plan.md` |
| User stories with acceptance criteria | `docs/user-stories/` |
| Test cases and traceability matrix | `docs/test-cases/` |
| Exploratory charters and session notes | `docs/exploratory/` |
| Bug reports | GitHub Issues |
| Automated test suites | `tests/` |
| CI test results | GitHub Actions runs |
| Test summary report for Phase 1 | `docs/reports/` |

## 11. Roles and responsibilities

| Role | Responsibility |
|---|---|
| QA owner (Dragan Novokmet) | Test planning, risk analysis, test design, exploratory testing, review and approval of all code and tests, defect triage, release decision |
| AI assistant (Claude Code) | Drafting implementation, tests and documents under the rules in `CLAUDE.md`; nothing is merged or published without the QA owner's approval |
| Review session (a separate Claude chat session, not part of the repository) | Second review of changes, including new tests: weak assertions, missed cases, claims in the documents that are not true. The QA owner decides what is changed |

## 12. Metrics

| Metric | Target at Phase 1 exit |
|---|---|
| Acceptance criteria covered by tests | 100% |
| Automated test pass rate in CI | 100% |
| Consecutive green runs without flaky failures | 10 |
| Open Critical / High defects | 0 |
| CI duration for a push | Under 10 minutes |

Defects found are also tracked by severity and by the level where they were found (unit, API, UI, exploratory), to see which test levels are most effective.

## 13. Milestones

1. ✅ Project skeleton, health check and CI
2. ✅ Test plan and Phase 1a user stories reviewed
3. ✅ Phase 1a: authentication → accounts → categories → expenses, each with its tests
4. ✅ Phase 1b user stories, then Phase 1b: reports → budget → budget vs actual → planned expenses and copying a month → expense groups → CSV export → dashboard, each with its tests
5. One UI run in Firefox and WebKit, exploratory sessions prepared, defect fixing, stability gate (10 green runs)
6. Test summary report and Phase 1 exit

In parallel, also after Phase 1 exit: the exploratory sessions, the screen reader check and the check on a real phone.

## 14. Revision history

| Version | Date | Change |
|---|---|---|
| 0.1 | 2026-11-09 | First draft |
| 0.2 | 2026-11-22 | After the first review:<br>- added planned expenses, expense groups, description, note and per-currency totals to the scope<br>- clarified browser coverage<br>- explained how likelihood and impact are rated<br>- added risks R13–R17 and P5–P7<br>- added the smoke set<br>- added test databases per environment and the three kinds of test data |
| 0.3 | 2026-11-23 | After the Phase 1a user stories:<br>- added online accounts, card types, virtual cards, payment methods, CAD and the "No account" filter to the scope<br>- moved transfers, income, online account balance and the time zone choice out of scope<br>- extended R3 (daylight saving time) and R8 (diacritics)<br>- added risks R18–R20<br>- added the time zone rule to the test environments<br>- extended the test design techniques |
| 0.4 | 2026-11-25 | Risk descriptions aligned with the authentication test cases:<br>- R2 also covers getting into another user's account (sign-in protection, duplicate accounts, password storage)<br>- R6 covers all input validation, including registration, not only expenses<br>- R11 also covers sign-in behavior<br>Scores are unchanged |
| 0.5 | 2026-12-08 | Aligned with the accounts and cards test cases:<br>- R6 also covers account and card input<br>- R7 also covers cards<br>- R13 also covers a currency change of an account with expenses<br>- R17 covers any record created twice (accounts and cards), not only expenses<br>- added card lifecycle and "one number per currency" to the accounts scope, and the card lifecycle to state transition testing<br>- moved sub-accounts (Phase 5) and bank accounts in countries without IBAN out of scope<br>Scores are unchanged |
| 0.6 | 2026-12-09 | Reference data can also be part of the code: the BiH bank catalog is not a database table, so there is one copy of it |
| 0.7 | 2026-12-14 | Aligned with the categories and expenses test cases:<br>- categories scope: sort order, fixed color palette, names unique without diacritics<br>- expenses scope: special characters in search, the date rule by local day<br>- R3 also covers expense date rules and local times that do not exist or happen twice<br>- R6 also covers category input, the last active category and missing required fields<br>- R8 also covers special characters in search<br>- R17 also covers categories<br>- predefined categories are part of the code and copied at registration, not seeded by migrations<br>Scores are unchanged |
| 0.8 | 2026-12-17 | After the Phase 1b user stories and the test cases for reports and budget:<br>- scope: budget validity and past months, paying items of past months, one group per expense, CSV format<br>- R6 also covers budget and report input<br>- R7 also covers renaming, budgets and report totals<br>- R8 also covers reports and budgets that are incomplete or cannot be loaded<br>- R14 also covers budget changes that reach other months<br>- R17 also covers budgets<br>Scores are unchanged |
| 0.9 | 2026-12-18 | Reports and budget write amounts as the expense list does:<br>- R1 also covers how an amount is written (thousands separator)<br>Scores are unchanged |
| 0.10 | 2026-12-21 | Aligned with the test cases for planned expenses, groups and export:<br>- R6 also covers the input of planned expenses, groups and the export<br>- R7 also covers planned expenses and deleting a group<br>- R8 also covers plans, groups and exported files<br>- R14 also covers changes of a closed month<br>- R15 also covers the link between a planned item and its expense<br>- R17 also covers planned items and groups, and paying twice<br>- R18 also covers planned items and records deleted in another tab<br>- R20 also covers planned items<br>- scope: comparing the plan with the budget, undoing a skip, how expenses are added to a group<br>- added the manual check of the exported file in Excel to the test levels<br>Scores are unchanged |
| 0.11 | 2026-12-22 | Aligned with the test cases added before the planned expenses page:<br>- R18 also covers a record changed in another tab<br>Scores are unchanged |
| 0.12 | 2026-12-27 | The dashboard enters Phase 1b (decided 2026-12-27):<br>- added the dashboard to the scope and the milestones<br>- R3 also covers the daily figures of the dashboard<br>- R8 also covers a dashboard that is incomplete or cannot be loaded<br>- the smoke set names registration, which was already in it, and gets the dashboard<br>Scores are unchanged |
| 0.13 | 2026-12-27 | The smoke set runs first in CI:<br>- the full API suite is also not started when the smoke set fails<br>- sign-in and adding an expense through the API are in the smoke set<br>Scores are unchanged |
| 0.14 | 2026-12-29 | Corrected after a check against the code and CI:<br>- there is no nightly run: the UI tests run once in Firefox and WebKit before the stability gate (new exit criterion), and a nightly run may come after Phase 1<br>- the accessibility checks run on every push<br>- database checks are in the API and integration tests, not in the UI tests<br>- Phase 1b is marked as done in the milestones<br>Scores are unchanged |
| 0.15 | 2026-12-29 | The CI run is split into jobs to get under 10 minutes:<br>- the integration tests now also wait for the smoke set<br>- the UI suite runs in four parts at the same time<br>Scores are unchanged |
| 0.16 | 2026-12-30 | The UI tests ran in Firefox and WebKit:<br>- a run in CI can be started by hand with a choice of browser<br>- the exit criterion is met, with the result written next to it<br>- WebKit is checked on Linux, because its Windows build has no date fields<br>Scores are unchanged |
| 0.17 | 2026-12-30 | Preparation of the exploratory sessions:<br>- the six sessions, with risks and time boxes (section 5.4)<br>- the bulk data comes from a tool and is used only in exploratory sessions, not in automated tests<br>- the bug report template also asks how the defect was found<br>Scores are unchanged |
| 0.18 | 2026-12-31 | The exploratory sessions, the screen reader check and the check on a real phone are no longer a condition for Phase 1 exit:<br>- one person does them next to a full-time job (P6), so they continue in parallel with other work<br>- the exit criterion is now that the sessions are prepared<br>- the summary report names what is still open<br>- a Critical or High defect found later is fixed before new features<br>Scores are unchanged |
| 0.19 | 2026-12-31 | Automated checks of the keyboard focus after an action are named next to the axe checks (R12, section 5.3). Scores are unchanged |
| 0.20 | 2027-01-01 | R18 also covers an item that is added in another tab while the whole plan of a month is being deleted. Scores are unchanged |
| 0.21 | 2027-01-01 | The result of the second run in Firefox and WebKit is written next to its exit criterion. Scores are unchanged |
| 0.22 | 2027-01-01 | The UI suite runs in five parts in CI instead of four, to stay under 10 minutes. Scores are unchanged |
| 0.23 | 2027-01-02 | The API and UI tests check once, before the first test, that the running API was started with the `e2e` profile, so they cannot write into the database used by hand. Scores are unchanged |
| 0.24 | 2027-01-02 | Rules for counting the 10 consecutive runs. The exit criterion about the README is met. The second review is described as it is done: in a separate Claude chat session, not by an agent in the repository. The review checklist is removed, because there is none. Scores are unchanged |
