# Test Cases

Test cases turn the acceptance criteria from `docs/user-stories/` into concrete checks: which data is used, at which test level, and what result is expected. The traceability matrix (`traceability.md`) links every acceptance criterion to its test cases, the automated tests and the product risks.

## Files

| File | Area | Phase | Status |
|---|---|---|---|
| [01-authentication.md](01-authentication.md) | Registration, sign-in, sign-out, access control | 1a | Reviewed |
| [02-accounts.md](02-accounts.md) | Bank and online accounts, account number validation, bank recognition, cards | 1a | Reviewed |
| [03-categories.md](03-categories.md) | Predefined and custom categories, colors, archive and delete rules | 1a | Reviewed |
| [04-expenses.md](04-expenses.md) | Expenses, amounts and dates, payment method, edit and delete, list with filters, search, sorting and paging | 1a | Reviewed |
| [05-reports.md](05-reports.md) | Daily, weekly and monthly reports, split by category and account, chart | 1b | Reviewed |
| [06-budget.md](06-budget.md) | Monthly budget, comparison with spending, warnings | 1b | Reviewed |
| [07-planned-expenses.md](07-planned-expenses.md) | Planned expenses: pay, skip, compare with the budget, copy a month, change and delete | 1b | Reviewed |
| [08-groups.md](08-groups.md) | Groups of expenses and their totals | 1b | Reviewed |
| [09-export.md](09-export.md) | Export of expenses to CSV | 1b | Reviewed |
| [10-dashboard.md](10-dashboard.md) | The start page: daily figures, budgets of categories, split of the spending, what is to pay, latest expenses | 1b | Reviewed |
| [traceability.md](traceability.md) | Acceptance criterion → test cases → automated tests → risks | 1a, 1b | Reviewed |

## Test case format

Each story has one table:

| Column | Meaning |
|---|---|
| **ID** | `TC-<AREA>-NNN`, for example `TC-AUTH-005`. Permanent, never renumbered |
| **Title** | What is checked, as a short behavior |
| **Covers** | The acceptance criteria it checks (`AC4`, or `AC5, AC6`). An AC of another story has its story in front, each one separately: `AC2, US-ACC-01/AC8, US-ACC-01/AC9`. A test case that checks a rule of the test plan instead of an AC says so: `– (test plan, R12)` |
| **Type** | `+` positive (valid input, expected success), `−` negative (invalid input, expected rejection), or `+ / −` when one test case checks both, often with a positive control step |
| **Technique** | ISTQB technique used to choose the data: EP (equivalence partitioning), BVA (boundary value analysis), DT (decision table), ST (state transition), EG (error guessing), EP (pairwise) for combinations chosen with pairwise testing, or – for a plain functional check |
| **Level** | Unit, Integration, API, UI, plus DB when the database is checked directly; Manual when a person does it. This is the planned level; the matrix can list extra tests at other levels |
| **Test data** | The concrete values. Several rows of data mean a data-driven test |
| **Expected result** | What must happen, including the message and the status code |
| **Risk** | The product risk this test case reduces (test plan, section 4.1), or – if none |
| **Priority** | High, Medium or Low, set from the risk (see below) |

Preconditions and steps come from the Given and When of the acceptance criterion and are not repeated. Detailed steps are written only for manual tests.

## Rules

- **Lowest level that can catch the defect** (test plan, section 5.1). Rules such as the password policy are tested with many values as unit tests. The API and UI tests then check one or two values to prove that the rule is wired in.
- **Every acceptance criterion has at least one positive and one negative test** (test plan, section 5.3). When an AC describes only a rejection (for example a password of 7 characters), its positive counterpart is the test of the neighboring AC (8 characters). The traceability matrix shows these pairs.
- **A positive control is on the same level as the negative test it controls** (UI with UI, API with API). Where possible it is a step inside the same test case. See the traceability matrix for the full explanation.
- **Priority comes from the product risk of the test case** (the Risk column), not from the AC. One AC can have test cases of different weight: returning to the requested page after sign-in is a convenience (R11), while blocking a return address to another site protects the account (R2).
  - High: risk score 6
  - Medium: risk score 4
  - Low: risk score 3 or lower
  - **Smoke tests are always High**, whatever their risk, because every other test depends on them. They are marked `High (Smoke)`.
  - **A test case without a risk from the table is Medium.**
- **Priority is never changed by hand.** If a test case seems more or less important than its priority, the risk rating in the test plan is reviewed instead.
- **The risk description must cover the test case.** When test cases for an area are written, each risk is checked against the description in the test plan. If it does not cover the test case:
  - **Same kind of harm and the same likelihood and impact:** the description of the existing risk is extended. Example: R6 was extended from expenses to registration, because invalid registration data is the same kind of defect with the same score.
  - **A different harm, or a different likelihood or impact:** a new risk is added with the next ID. Example: R19 (an amount read wrongly) has a higher impact than general validation, so it could not become part of R6.

  The question that decides is: *would the score change?* Extending a description must never hide a risk that deserves a higher priority. Risk IDs are never changed. Every change raises the test plan version, gets a row in its revision history, and is committed separately from the test cases.
- **Test data is synthetic.** Emails use the reserved domain `example.com` (or a subdomain of it), and other sites use the reserved top-level domain `.example` (for example `evil.example`). These names can never belong to a real person or company. Automated tests make every email unique (for example `ana+<guid>@example.com`), so tests can run in parallel. The tables show the readable form.
- **Decision tables** (technique DT) that do not fit into the test case row are written below the tables of the file, so the expected result of every combination can be reviewed (for example the payment method table in `04-expenses.md`). A small table, such as own versus another user's record × each operation, stays in the test case.
- **Status** of a test case (in the traceability matrix): Planned → Automated → Passing in CI. A test case that is automated only in part, because a later feature is missing, is marked Partial. A test case that stays manual is marked Manual.
