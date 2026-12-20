# Reports

**Phase:** 1b
**Status:** Implemented
**Related risks:** R1 (money), R2 (data of another user), R3 (periods and dates), R6 (report parameters), R7 (archived categories and accounts), R8 (incomplete results), R12 (accessibility), R13 (currencies)

---

### US-REP-01: See what I spent in a day, a week or a month

**As a** user
**I want** to see the total of my expenses in a period
**so that** I know how much I spend

**Acceptance criteria**

| ID | Given | When | Then |
|---|---|---|---|
| AC1 | I am signed in | I open Reports | I see the report for the current month in my time zone: the period, the total per currency and the number of expenses |
| AC2 | I have expenses on 15, 16 and 17 November | I choose Day and 16 November | Only expenses of 16 November are counted, from 00:00 to 23:59 |
| AC3 | I have expenses on Sunday 15, Monday 16, Sunday 22 and Monday 23 November 2026 | I choose Week and any day from 16 to 22 November | The week is 16–22 November, Monday to Sunday. Only the expenses of the 16th and the 22nd are counted |
| AC4 | I have expenses on 31 January, 1 February, 29 February and 1 March 2024 | I choose Month and any day of February 2024 | The month is 1–29 February. Only the expenses of the 1st and the 29th are counted |
| AC5 | I have expenses on 31 December 2025 and 1 January 2026 | I choose Week and 1 January 2026 | The week is 29 December 2025 – 4 January 2026 and both expenses are counted. A week is never cut at the end of a month or a year |
| AC6 | I look at a period | I click Previous or Next | The report moves by exactly one day, week or month. From March, Previous shows February |
| AC7 | I look at the period that contains today | I look at Next | It is disabled: there are no expenses in the future |
| AC8 | I have expenses in KM and EUR in the period | I open the report | Each currency has its own total (`KM 250.00`, `EUR 15.00`). There is never one mixed total |
| AC9 | I have an expense at 00:30 on 1 November in my time zone (still 31 October in UTC) | I open the reports for October and November | It is counted in November only |
| AC10 | I have no expenses in the period | I open the report | I see "No expenses in this period." and no chart |
| AC11 | User B has expenses in the same period | I (user A) open the report | Only my own expenses are counted |
| AC12 | I change the amount, date, category or account of an expense, or delete it | I open the report again | The report shows the new state |
| AC13 | The server cannot return the report (an error or no connection) | I open Reports | I see "Could not load the report. Try again." and a Try again button, not "No expenses in this period." After Try again, the report is shown |
| AC14 | – | An API request asks for a period other than day, week or month, sends no date, or sends a value that is not a date | It is rejected with status 400 and "Period must be day, week or month.", "Date is required." or "Date is not valid." |
| AC15 | I look at a period | I switch to another kind of period | If the shown period contains today, I get the day, week or month of today; otherwise, the one that contains the first day of the shown period |
| AC16 | My device is set to another time zone (UTC), and it is 00:30 on 1 December in my time zone (still 30 November in UTC) | I open Reports | I see December: "today" is decided in my time zone, not in the time zone of the device |
| AC17 | I look at a period | I clear the date field | The report keeps showing that period, and nothing is requested without a date |
| AC18 | I have expenses at 00:30 and 23:30 on 25 October 2026 (a day of 25 hours) and on 29 March 2026 (a day of 23 hours) | I open the report of each of these days | Both expenses of that day are in it |
| AC19 | A report is slow to load | I click Next twice before the first answer arrives, or I choose another date while the report is loading | Next moves one period only. The report on the screen always belongs to the period in the header, never to an earlier one, whatever the order of the answers |
| AC20 | I look at a report | I type a date after today | I see the period that contains that date, with "No expenses in this period." Next is disabled and Previous moves back by one period |
| AC21 | An amount in the report is 1000 or more | I open the report | It is written as in the expense list, with a comma as the thousands separator: `KM 1,234.50`. An amount below 1000 has no separator: `KM 999.99` |

**Risks:** R1, R2, R3, R6, R8, R13
**Notes:**
- A report counts the expenses by their **local date** (`Europe/Sarajevo`), the same rule as the period filter of the expense list (US-EXP-04/AC5). So the total of a report always equals the total of the list filtered by the same period.
- Amounts are never converted to another currency in Phase 1. Currencies come in the order of the expense list (by ISO code: BAM, CAD, EUR, USD).
- AC7: the rule is on the page only. An API request for a future period is not an error: the answer is an empty report.
- AC7 and AC20: Next is disabled in the period that contains today and in every later period. The page does not move a typed future date back to today: the user sees what they asked for, an empty period, and the date field keeps their value.
- AC21 (decided 2026-12-18): reports show amounts in the same format as the expense list (two decimals, a comma between thousands, a point before the decimals, in every language until localization in Phase 5). Budget amounts follow the same rule (US-BUD-02, notes). This display is not accepted as input: the amount field rejects `1,234` (US-EXP-01/AC18), so an amount copied from a report must be typed without the separator.
- AC19: the second click on Next works as in the expense list (US-EXP-04/AC25): it moves one period only. An answer for a period that is no longer shown is thrown away. Without this rule, a slow answer for an earlier period could replace the report of the period in the header, and the user would read the totals of another month.
- The client always sends the date; the API never fills in "today". API: `GET /api/reports?period=day|week|month&date=2026-11-16`. The answer has the first and the last day of the period, so the week and month rule is in one place (`Core`).
- AC14: the period is written in lower case only (`day`, `week`, `month`), like `sort` and `direction` of the expense list; `Day` or `MONTH` is "Period must be day, week or month."
- AC14: a week that would end after the last date the calendar supports (`9999-12-31`) is "Date is not valid.", never a server error.
- AC16: in Phase 1 every user's time zone is `Europe/Sarajevo` (US-EXP-01, notes).
- AC1: the page always opens with the current month. It does not remember the last chosen period.
- Planned expenses are never counted as spent (US-PLN-03/AC5).

---

### US-REP-02: See where the money went

**As a** user
**I want** the total split by category and by account
**so that** I see what I spend most on and from which account

**Acceptance criteria**

| ID | Given | When | Then |
|---|---|---|---|
| AC1 | I have expenses in several categories in the period | I open the report | Every category with expenses is listed with its amount, number of expenses and share of the total, largest amount first |
| AC2 | I have expenses in KM and EUR | I open the report | Each currency has its own list. A share is a share of the total in that currency |
| AC3 | I have expenses | I open the report | In each currency, the sum over categories and the sum over accounts both equal the total |
| AC4 | Two categories have the same amount | I open the report | They are in the order of the category list: by name, "Other" last |
| AC5 | A category or an account has no expenses in the period | I open the report | It is not listed |
| AC6 | I have expenses in an archived category or from an archived account | I open the report | They are counted, and the category or account is marked as archived |
| AC7 | Some expenses have no account | I open the report | They are listed as "No account", always last in the list of accounts |
| AC8 | The total is KM 300.00 and a category has KM 100.00 | I open the report | Its share is `33.3%`: one decimal, half rounded up |
| AC9 | The total is KM 10,000.00 and a category has KM 0.01 | I open the report | Its share is `<0.1%`, never `0.0%` |
| AC10 | I rename or recolor a category, or rename an account | I open the report for an earlier period | The new name and color are shown; the amounts are the same |
| AC11 | I have expenses from several accounts | I open the report | Every account with expenses is listed with its amount, number of expenses and share of the total, largest amount first; accounts with the same amount by name |

**Risks:** R1, R7, R8, R13
**Notes:**
- AC3: the rule is about amounts. Rounded shares may add up to 99.9% or 100.1%; they are not adjusted, because an adjusted share would be wrong.
- AC6: this is the report part of US-CAT-03/AC3 and US-ACC-04/AC8. AC10 is the report part of US-CAT-03/AC1.
- AC7: announced in US-EXP-04/AC15.
- AC9: `<0.1%` is shown for every share that would round to `0.0%` (below 0.05%).
- Reports are per account, not per bank (US-ACC-04/AC11).
- AC11 was added after the review of the stories (2026-12-18), together with US-REP-01/AC16 and AC17. US-REP-01/AC18 and US-REP-03/AC5 were added after the second review (2026-12-18). US-REP-01/AC19, AC20 and AC21 were added at the start of the implementation (ET13, 2026-12-18), when two page states that no AC described were found: slow answers arriving in another order, a typed future date, and the format of amounts above 999.99 (AC21).

---

### US-REP-03: See the categories in a chart

**As a** user
**I want** a chart of my spending by category
**so that** I see the proportions at a glance

**Acceptance criteria**

| ID | Given | When | Then |
|---|---|---|---|
| AC1 | I have expenses in the period | I open the report | Each currency has a bar chart with one bar per category, in the color of the category and in the order of the list |
| AC2 | Food has KM 200.00 and Fuel KM 100.00 | I look at the chart | The bar of Fuel is half as long as the bar of Food. The largest bar has the full length |
| AC3 | Two categories have the same color | I look at the chart | I can tell them apart: each bar has the name and the amount next to it |
| AC4 | I use a screen reader | I open the report | The same names and amounts are available as a table; the bars themselves are not read |
| AC5 | Food has KM 200.00 and Bills KM 0.01 | I look at the chart | The bar of Bills is still visible: at least 2% of the full length, and never longer than the bar of a larger amount |

**Risks:** R1, R12, R13
**Notes:**
- The chart is a simple SVG made by the app, without a chart library (decided 2026-12-17): it has few elements, is easy to test and adds no dependency.
- A chart over time (spending per day of a month) is not part of Phase 1.
