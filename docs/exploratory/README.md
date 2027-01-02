# Exploratory Testing

Exploratory sessions look for what the automated tests cannot see: confusing screens, unusual combinations and input nobody thought of. The rules that have a test case are not repeated here.

Each session has a **charter** (what to explore and why), a **time box** of 60 to 90 minutes, and **notes** in the same file.

## Sessions

| Session | Areas | Main risks | Status |
|---|---|---|---|
| [01](01-auth-categories.md) | Authentication and categories | R2, R7, R11, R12 | Planned |
| [02](02-accounts.md) | Accounts and cards | R4, R5, R7, R12, R20 | Planned |
| [03](03-expenses-export.md) | Expenses and export | R8, R9, R11, R12, R18, R19, R20 | Planned |
| [04](04-reports-dashboard.md) | Reports and dashboard | R1, R3, R8, R12, R13 | Planned |
| [05](05-budget.md) | Budget | R1, R10, R12, R14 | Planned |
| [06](06-planned-groups.md) | Planned expenses and groups | R12, R14, R15, R18, R20 | Planned |

Status: Planned → Done. A session is done when every finding has a decision.

The sessions are done one by one, next to the other work, and are not a condition for Phase 1 exit (test plan, section 5.4).

## Before a session

1. Run the smoke tests (test plan, section 5.1). They need the app with the `e2e` profile. Stop it after them.

   ```powershell
   powershell -ExecutionPolicy Bypass -File scripts/start-app.ps1 -ApiProfile e2e
   dotnet test --project tests/ExpenseTracker.ApiTests --filter "TestCategory=Smoke"
   dotnet test --project tests/ExpenseTracker.UiTests --filter "TestCategory=Smoke"
   powershell -ExecutionPolicy Bypass -File scripts/stop-app.ps1
   ```

2. Start the app with your own database: `powershell -ExecutionPolicy Bypass -File scripts/start-app.ps1 -Open`.

3. Create a user with data and sign in with the email and password it prints:

   ```bash
   dotnet run --project tools/ExpenseTracker.SampleData          # add "-- 7" for other data
   ```

4. Write the date, commit, browser and window size into the notes, and start the clock.

### The sample user

Three months of invented expenses: the current month up to today and the two before it.

| Data | What it is good for |
|---|---|
| About 145 to 235 expenses, depending on the day of the month and the seed | Paging with every page size, search, filters |
| KM, EUR, USD and CAD | Totals per currency, "Not included" in the budget |
| 3 bank accounts (two in KM, one in EUR), AirCash, 3 cards; an account `=A1` with the card `+Visa` | Account and card choices |
| An archived account (with its card) and an archived category, both with expenses | History, filters, editing old expenses |
| Expenses at 23:59 and 00:00 between the last two months | Month boundary |
| Amounts 0.01 and 1,234.50; text with `%`, `_`, quotes, HTML, an emoji, 100 and 1000 characters | Lists, search, layout, export |
| Budgets: in the month before this one, one over, one used up exactly, one close to the limit | Budget states and warnings |
| A plan with a paid, a skipped and two open items, and one item next month | Paying, copying a month |
| The texts of TC-CSV-003, 005, 006 and 007 and every payment method, on the 16th of last month | The manual check of the export in Excel (TC-CSV-016) |
| A group with expenses in two currencies, and a group `-x` | Group totals, export |

The tool also prints the total of every month. It adds up what it sent and does not read it from the app, so it is an independent check for Reports.

## During a session

- Follow the charter, but leave it when something looks odd. Write down why.
- Write short notes as you go: what was tried, what happened, what is unclear.
- Spend the last 10 minutes on the keyboard: do the main task of the area without a mouse. Is the focus always visible, and does it stay in a sensible place after each action?
- Do not stop to analyse a bug for long. Note the steps, take a screenshot and go on.

## After a session

Number every finding (`S1-01`, `S1-02`) and give it a type and a decision:

| Type | Meaning | What happens |
|---|---|---|
| Bug | It breaks an acceptance criterion, or clearly fails the user | GitHub Issue with the bug report template; the link goes into the notes |
| Question | The stories do not say what should happen | Decision by the QA owner; the story is changed if needed |
| Idea | An improvement | Goes into the project plan with a phase, not into Phase 1 by default |

A fixed bug gets an automated regression test (test plan, section 5.3).
