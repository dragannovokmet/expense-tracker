# User Stories

User stories describe what the app must do from the user's point of view. Each story has acceptance criteria (ACs) that define when the story is done. The ACs are the basis for the test cases and the traceability matrix (`docs/test-cases/`).

## Files

One file per feature area:

| File | Area | Phase | Status |
|---|---|---|---|
| [01-authentication.md](01-authentication.md) | Registration, sign-in, sign-out, access control | 1a | Implemented |
| [02-accounts.md](02-accounts.md) | Bank and online accounts, IBAN validation, bank recognition, cards | 1a | Tested |
| [03-categories.md](03-categories.md) | Predefined and custom categories | 1a | Tested |
| [04-expenses.md](04-expenses.md) | Expenses, payment method, list, filters, validation | 1a | Implemented |
| [05-reports.md](05-reports.md) | Daily, weekly and monthly reports, split by category and account, chart | 1b | Tested |
| [06-budget.md](06-budget.md) | Monthly budget, comparison with spending, warnings | 1b | Implemented |
| [07-planned-expenses.md](07-planned-expenses.md) | Planned expenses: pay, skip, compare, copy a month, change and delete | 1b | Implemented |
| [08-groups.md](08-groups.md) | Groups of expenses and their totals | 1b | Tested |
| [09-export.md](09-export.md) | Export of expenses to CSV | 1b | Tested |
| [10-dashboard.md](10-dashboard.md) | The start page: budget, spending, what is left, what is to pay, latest expenses | 1b | Implemented |

## Story format

```
### US-AREA-NN: Short title

**As a** <type of user>
**I want** <goal>
**so that** <reason>

**Acceptance criteria**

| ID | Given | When | Then |
|---|---|---|---|
| AC1 | ... | ... | ... |

**Risks:** R2, R11 (from docs/test-plan.md, section 4)
**Notes:** decisions, open questions, what is out of scope
```

## Rules

- **IDs are permanent.** A story is `US-<AREA>-<NN>` (for example `US-AUTH-01`), and an acceptance criterion is referenced as `US-AUTH-01/AC3`. Tests, test cases and bug reports refer to these IDs, so they are never renumbered. A removed AC is marked as removed instead of deleted.
- **One behavior per AC.** Each AC can be checked with a clear pass or fail result.
- **Concrete values.** ACs use real examples ("7 characters", "5 failed attempts"), not vague words ("short", "several").
- **Behavior, not implementation.** ACs describe what the user or an API client observes, not how the code works. Technical decisions go into Notes.
- **Every AC has at least one positive and one negative test** (test plan, section 5.3).
- **Status** of a file: Draft → Reviewed → Implemented → Tested. It is written in the table above and at the top of the file, and both are changed together.
  - **Draft:** written, waiting for review.
  - **Reviewed:** approved, so test cases and code can be based on it.
  - **Implemented:** the feature works in the app, but at least one AC still waits for a test or for a later feature.
  - **Tested:** every AC of the file is *Passing in CI* in the traceability matrix.
