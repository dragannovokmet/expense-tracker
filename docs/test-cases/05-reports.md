# Test Cases: Reports

**User stories:** `docs/user-stories/05-reports.md`
**Status:** Reviewed
**Related risks:** R1 (score 6), R2 (score 6), R3 (score 6), R7 (score 6), R13 (score 6), R6 (score 4), R8 (score 4), R12 (score 2)

All times below are local (`Europe/Sarajevo`) unless UTC is written. `BAM` is the code of KM in the API.

---

## US-REP-01: See what I spent in a day, a week or a month

| ID | Title | Covers | Type | Technique | Level | Test data | Expected result | Risk | Priority |
|---|---|---|---|---|---|---|---|---|---|
| TC-REP-001 | Reports open with the current month of the user's time zone | AC1, AC16 | + / − | BVA | UI | (a) Browser clock set to 18 Nov 2026 12:00. Expenses KM 10.00 on 1 Nov, KM 20.00 on 18 Nov, and (negative) KM 40.00 on 31 Oct. (b) Browser time zone UTC, clock 30 Nov 2026 23:30 UTC (1 Dec 00:30 local); an expense of KM 5.00 on 1 Dec 00:10 | (a) Period November 2026, total `KM 30.00`, 2 expenses. The October expense is not counted. (b) December 2026 with `KM 5.00`, not November | R3 | High |
| TC-REP-002 | A day runs from 00:00 to 23:59 | AC2 | + / − | BVA | API | KM 1.00 on 15 Nov 23:59, KM 2.00 on 16 Nov 00:00, KM 4.00 on 16 Nov 23:59, KM 8.00 on 17 Nov 00:00. Day, 16 Nov 2026 | From and to are 16 Nov. Total 6.00, 2 expenses | R3 | High |
| TC-REP-003 | First and last day of a period | AC2, AC3, AC4, AC5 | + / − | BVA, DT | Unit | The period table below | As in the table. The day before From and the day after To are outside the period | R3 | High |
| TC-REP-004 | A week is Monday to Sunday, also over a year change | AC3, AC5 | + / − | BVA | API | (a) KM 1.00 on Sun 15, 2.00 on Mon 16, 4.00 on Sun 22 at 23:59, 8.00 on Mon 23 Nov 2026 at 00:00; week of 16, 18 and 22 Nov. (b) KM 1.00 on Sun 28 Dec 2025, 2.00 on 31 Dec, 4.00 on 1 Jan 2026, 8.00 on Mon 5 Jan; week of 1 Jan 2026 | (a) 16–22 Nov, total 6.00 for all three dates. (b) 29 Dec 2025 – 4 Jan 2026, total 6.00 | R3 | High |
| TC-REP-005 | A month runs from the first to the last day | AC4 | + / − | BVA | API | KM 1.00 on 31 Jan 23:59, 2.00 on 1 Feb 00:00, 4.00 on 29 Feb 23:59, 8.00 on 1 Mar 00:00, all 2024. Month of 10 Feb 2024 | 1–29 Feb, total 6.00, 2 expenses | R3 | High |
| TC-REP-006 | An expense belongs to its local date, not the UTC date | AC9, AC18 | + / − | BVA, EG | API | (a) KM 5.00 on 1 Nov 2026 00:30 (31 Oct 23:30 UTC). (b) Expenses at 00:30 and 23:30 on 29 Mar 2026 (a day of 23 hours) and on 25 Oct 2026 (a day of 25 hours) | (a) Counted in November, not in October; in the week 26 Oct – 1 Nov; in the day 1 Nov, not 31 Oct. (b) Each day report counts both of its expenses | R3 | High |
| TC-REP-007 | Previous and Next move by one period | AC6 | + / − | BVA | Unit, UI | Unit: the navigation table below. UI: browser clock 31 Mar 2026; Month: Previous, then Next. Expenses KM 10.00 on 28 Feb and KM 20.00 on 31 Mar | Unit: as in the table. UI: February 2026 with `KM 10.00`, then March with `KM 20.00`. February is not skipped | R3 | High |
| TC-REP-008 | Next is disabled in the period that contains today | AC7 | + / − | BVA | UI | Browser clock Sun 22 Nov 2026 23:30. Day, Week, Month; then Previous in each | Next is disabled for the day 22 Nov, the week 16–22 Nov and November. After Previous it is enabled | R3 | High |
| TC-REP-009 | Every currency has its own total | AC8 | + / − | EP | API, UI | KM 200.00, KM 50.00, EUR 15.00, USD 20.00, CAD 10.00 in November | BAM 250.00, CAD 10.00, EUR 15.00, USD 20.00, in this order. No total of 295.00 anywhere | R13 | High |
| TC-REP-010 | The report equals the list filtered by the same period | AC8, AC12 | + | – | API | 45 expenses with mixed currencies, categories and dates in October and November 2026, some at 00:00 and 23:59 on the first and last days | For the day, week and month: totals per currency and the number of expenses are the same as in `GET /api/expenses` with the same from and to, and equal to the sums computed by the test from its own data | R1 | High |
| TC-REP-011 | A period without expenses | AC10 | + / − | EP | API, UI | One expense in November; report for October 2026, then November | October: API 200 with no currencies; page "No expenses in this period." and no chart. November: the expense is shown and the message is gone | R8 | Medium |
| TC-REP-012 | Only the user's own expenses are counted | AC11 | + / − | – | API | Users A (KM 10.00) and B (KM 99.00) on the same day, both in their Food category | A sees 10.00 and B 99.00; no category or account of the other user | R2 | High |
| TC-REP-013 | The report follows a changed or deleted expense | AC12 | + / − | ST | API | November has KM 10.00 (Food, `UC`) and KM 20.00 (Food, `UC`). Change 10.00 to 15.00; its category to Fuel and its account to `IN`; move it to October; delete the other one | 35.00; then Food 20.00, Fuel 15.00, `UC` 20.00, `IN` 15.00, total still 35.00; then November 20.00 and October 15.00; then November is empty | R1 | High |
| TC-REP-014 | A report that cannot be loaded | AC13 | + / − | EG | UI | The report request answers with an error (intercepted); then it works again | "Could not load the report. Try again." and a Try again button, not "No expenses in this period." After Try again, the report is shown and the message is gone | R8 | Medium |
| TC-REP-015 | Invalid report parameters are rejected | AC14 | + / − | EP | API | Period `year`, `Day`, `MONTH`, empty, missing; date missing; date `2026-02-30`, `abc`, `2026-11-16T10:00`. Control: `month` and `2026-11-16` | 400 with "Period must be day, week or month.", "Date is required." or "Date is not valid." Control: 200 | R6 | Medium |
| TC-REP-016 | Switching the kind of period | AC15 | + / − | DT | Unit, UI | Today is Wed 18 Nov 2026. November → Week; November → Day; October → Week; October → Day; week 26 Oct – 1 Nov → Month | 16–22 Nov; 18 Nov; 28 Sep – 4 Oct (contains 1 Oct); 1 Oct; October (contains 26 Oct) | R3 | High |
| TC-REP-017 | Dates at the limits of the calendar | AC14 | + / − | BVA | Unit, API | Week of `0001-01-01` (a Monday), month of `9999-12-31`, week of `9999-12-31` (a Friday) | The first two: 200 and an empty report. The last: 400 "Date is not valid." Never 500 | R3 | High |
| TC-REP-031 | An empty date field keeps the shown period | AC17 | + / − | EG | UI | Week of 18 Nov 2026 shown; clear the date field; then choose 25 Nov | After clearing: the week 16–22 Nov stays and no report request is sent (checked on the network). After 25 Nov: the week 23–29 Nov | R6 | Medium |
| TC-REP-032 | A slow answer never replaces the period shown | AC19 | + / − | EG | UI | Browser clock 18 Nov 2026. Month view. Expenses KM 10.00 in September, KM 20.00 in October, KM 40.00 in November 2026. (a) September shown; the answer to the next report request is held back with `Page.RouteAsync` (the handler keeps the request and continues it when the test says so, no fixed waiting); click Next twice; release the answer. (b) November shown; the answer for October is held back; choose a date in September (answered at once); then release the October answer. Control: Previous from November with no delay | (a) October with `KM 20.00`, not November (the second click was not a second move). (b) September 2026 with `KM 10.00`; the late answer for October does not change the header or the total. Control: October with `KM 20.00` | R8 | Medium |
| TC-REP-033 | A date after today shows an empty period and Next is disabled | AC20 | + / − | BVA | Unit, UI | Browser clock Wed 18 Nov 2026 12:00; KM 5.00 on 18 Nov. Day: type 17 Nov (control), 18 Nov (today), 19 Nov (tomorrow). Week: 19 Nov. Month: 1 Dec (first future month), then Previous. Unit: the same dates in the rule that decides whether Next is allowed | 17 Nov: Next enabled. 18 Nov: `KM 5.00`, Next disabled. 19 Nov: "No expenses in this period.", Next disabled, the date field keeps 19 Nov, Previous shows 18 Nov with `KM 5.00`. Week 16–22 Nov contains today: `KM 5.00`, Next disabled. 1 Dec: December 2026, empty, Next disabled; Previous shows November with `KM 5.00` | R3 | High |

**Period table (TC-REP-003):**

| Kind | Date | From | To | Why |
|---|---|---|---|---|
| Day | 16 Nov 2026 | 16 Nov 2026 | 16 Nov 2026 | – |
| Week | Mon 16 Nov 2026 | 16 Nov 2026 | 22 Nov 2026 | First day |
| Week | Sun 22 Nov 2026 | 16 Nov 2026 | 22 Nov 2026 | Last day; Sunday is not the first day of the week |
| Week | Mon 23 Nov 2026 | 23 Nov 2026 | 29 Nov 2026 | First day of the next week |
| Week | Thu 1 Jan 2026 | 29 Dec 2025 | 4 Jan 2026 | Year change |
| Week | Thu 29 Feb 2024 | 26 Feb 2024 | 3 Mar 2024 | Leap day |
| Month | 10 Feb 2024 | 1 Feb 2024 | 29 Feb 2024 | Leap year |
| Month | 10 Feb 2026 | 1 Feb 2026 | 28 Feb 2026 | Not a leap year |
| Month | 1 Dec 2026 | 1 Dec 2026 | 31 Dec 2026 | First day, 31 days |
| Month | 30 Nov 2026 | 1 Nov 2026 | 30 Nov 2026 | Last day, 30 days |

**Navigation table (TC-REP-007):**

| Shown period | Previous | Next |
|---|---|---|
| Day 1 Mar 2024 | 29 Feb 2024 | 2 Mar 2024 |
| Day 31 Dec 2025 | 30 Dec 2025 | 1 Jan 2026 |
| Week 29 Dec 2025 – 4 Jan 2026 | 22–28 Dec 2025 | 5–11 Jan 2026 |
| Month March 2026, opened on the 31st | February 2026 | April 2026 |
| Month January 2026 | December 2025 | February 2026 |

## US-REP-02: See where the money went

| ID | Title | Covers | Type | Technique | Level | Test data | Expected result | Risk | Priority |
|---|---|---|---|---|---|---|---|---|---|
| TC-REP-018 | Categories with amount, number and share, per currency | AC1, AC2, AC4 | + / − | – | API, UI | KM: Food 100.00 and 50.00, Fuel 150.00, Health 100.00, Bills 25.00 and 75.00 (total 500.00). EUR: Travel 30.00, Food 10.00 (total 40.00) | KM: Food 150.00 (2, 30.0%), Fuel 150.00 (1, 30.0%), Bills 100.00 (2, 20.0%), Health 100.00 (1, 20.0%). EUR: Travel 30.00 (1, 75.0%), Food 10.00 (1, 25.0%). The EUR amounts do not change the KM shares | R13 | High |
| TC-REP-019 | Categories and accounts both add up to the total | AC3 | + | – | API | The data of TC-REP-010, with two accounts, cards, and expenses without an account | For each currency: sum of categories = sum of accounts = total. The same for the numbers of expenses | R1 | High |
| TC-REP-020 | Equal amounts follow the order of the category list | AC4 | + / − | EP | Unit, API | KM 10.00 each in Other, Travel, Bills and `Čišćenje`; then KM 10.01 in Other | Bills, Čišćenje, Travel, Other. With 10.01 more, Other is first: the amount comes before the name | – | Medium |
| TC-REP-021 | Categories and accounts without expenses are not listed | AC5 | + / − | EP | API | Accounts `UC` and `IN`, 9 predefined categories. One expense in Food from `UC` in November, one in Fuel from `IN` in October. Month November | Only Food and only `UC`. October: only Fuel and only `IN` | R8 | Medium |
| TC-REP-022 | An archived category and account are counted and marked | AC6, US-CAT-03/AC3, US-ACC-04/AC8 | + / − | ST | API, UI | Travel with KM 20.00 from `IN`, Food with KM 10.00 from `UC`; then Travel and `IN` archived | The total stays 30.00, Travel and `IN` still 20.00. Travel and `IN` are marked as archived; Food and `UC` are not | R7 | High |
| TC-REP-023 | Expenses without an account are in their own group | AC7 | + / − | EP | API, UI | KM 10.00 from `UC`, KM 50.00 in cash, KM 20.00 by card without an account. Control: a day with only the `UC` expense | `UC` 10.00, then "No account" 70.00 (2 expenses), last although it is the largest. Control: no "No account" group | R8 | Medium |
| TC-REP-024 | Shares are rounded to one decimal, a small share is never 0.0%, and thousands have a separator | AC8, AC9, US-REP-01/AC21 | + / − | BVA | Unit, UI | Amount of total: 100 of 300; 200 of 300; 12.25 of 100; 12.24 of 100; 5.00 of 10000; 4.99 of 10000; 0.01 of 10000; 10 of 10. UI: 0.01 and 9999.99 of 10000; other periods with one expense of 999.99 (control), 1000.00 and 1234.50 | `33.3%`, `66.7%`, `12.3%`, `12.2%`, `0.1%`, `<0.1%`, `<0.1%`, `100.0%`. UI: `<0.1%` and `100.0%`, `KM 10,000.00` and `KM 9,999.99`; `KM 999.99` (no separator), `KM 1,000.00` and `KM 1,234.50`, never `KM 1000.00` | R1 | High |
| TC-REP-025 | A renamed category or account shows its new name | AC10, US-CAT-03/AC1 | + / − | ST | API, UI | October has KM 20.00 in Food from `UC`. Rename Food to `Groceries` with another color, and `UC` to `UniCredit` | The October report shows Groceries in the new color and UniCredit, with 20.00. `Food` and `UC` are not shown | R7 | High |
| TC-REP-030 | Accounts with amount, number and share, largest first | AC11 | + / − | EP | API, UI | KM: `UC` 50.00 and 10.00, `IN` 60.00, `Wallet` 30.00 (an online account), one cash expense 20.00 | `IN` 60.00 (1, 35.3%), `UC` 60.00 (2, 35.3%), `Wallet` 30.00 (1, 17.6%), "No account" 20.00 (1, 11.8%). `IN` before `UC` because of the name; "No account" last | R8 | Medium |

## US-REP-03: See the categories in a chart

| ID | Title | Covers | Type | Technique | Level | Test data | Expected result | Risk | Priority |
|---|---|---|---|---|---|---|---|---|---|
| TC-REP-026 | Bars have the right length, color and order | AC1, AC2, AC5 | + / − | – | Unit, UI | KM: Food 200.00, Fuel 100.00, Bills 0.01. EUR: Travel 5.00 | Two charts. KM: Food 100% of the full length in `#2E7D32`, Fuel 50% in `#E65100`, Bills 2% of the full length (its real share would be 0.005%). EUR: Travel 100% in `#00796B`, not scaled to the KM amounts | R1 | High |
| TC-REP-027 | Categories of the same color can be told apart | AC3 | + / − | EG | UI | Food and a new category `Snacks`, both `#2E7D32`, with KM 30.00 and KM 20.00. Control: the page in forced colors mode (no category colors) | Two bars, with "Food" and `KM 30.00`, "Snacks" and `KM 20.00` next to them as visible text. In forced colors mode both names and amounts are still shown | R12 | Low |
| TC-REP-028 | The data of the chart is available as a table | AC4 | + / − | – | UI | The data of TC-REP-026 | A table per currency, found by its role and name, with the same names and amounts as the chart. The chart is not in the accessibility tree | R12 | Low |

## Accessibility

| ID | Title | Covers | Type | Technique | Level | Test data | Expected result | Risk | Priority |
|---|---|---|---|---|---|---|---|---|---|
| TC-REP-029 | The report page passes the automatic accessibility check | – (test plan, R12) | + | – | UI | A report with two currencies and an archived category, an empty period, the "Could not load the report" message | No axe violations of the WCAG 2.1 AA rules. Every form field has a label | R12 | Low |

**Notes:**
- **Lowest level first.** The period and navigation tables, the switch of the kind of period, shares and bar lengths are unit tests. The API and the page check a few values to prove that the rules are wired in.
- **Amounts 1, 2, 4, 8** are used in the boundary tests on purpose: every sum shows exactly which expenses were counted (6 = 2 + 4).
- **Clock.** The API takes the date from the request, so its tests use fixed dates in the past and need no controlled clock. "Today" matters only on the page, so the UI tests set the clock of the browser (Playwright `Page.Clock`). The set date must not be later than the real date, because the server refuses expenses in its future. To be proved in the first UI test: Blazor WebAssembly reads the time from the browser.
- **No seeding endpoint is needed:** the API accepts expenses with old dates.
- **Independent oracle.** TC-REP-010 compares the report with the list and with sums made by the test itself, so the same defect in the report and the list would still be found. The days of the week in the tables were checked outside the app.
- **Type `+` only:** TC-REP-010 and 019 check rules that have no rejected case. Their negative counterparts are TC-REP-009, 013 and 021.
- **Numbering:** TC-REP-030 and 031 were added after the review (2026-12-18) and stay in the section of their story. TC-REP-032 and 033 were added at the start of ET13 (2026-12-18) for US-REP-01/AC19 and AC20. AC21 (amount format) is checked in TC-REP-024.
- **Holding back an answer (TC-REP-032):** the test intercepts the report request with `Page.RouteAsync` and answers it only when the test says so (no fixed waiting). Amounts 10, 20 and 40 differ by month, so the total shows which period the report belongs to. IDs are permanent, so they are not in ascending order in the file.
- **Shares in TC-REP-030:** 60 of 170 is 35.29% and 20 of 170 is 11.76%; the four shares add up to 100.0%.
- **TC-REP-018** has categories of equal amount, so it also checks AC4 (Food before Fuel, Bills before Health).
- **Cases of other areas completed with this feature:** TC-ACC-060 (archived account in the totals per account), the report part of US-CAT-03/AC1 (TC-REP-025) and AC3 (TC-REP-022). TC-AUTH-027 (the `/reports` page) and TC-AUTH-028 (the new endpoint) grow automatically.
- **Planned expenses and groups** are checked against reports with their own stories (US-PLN-03/AC5, US-GRP-02/AC7).
