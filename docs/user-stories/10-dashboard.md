# Dashboard

**Phase:** 1b
**Status:** Implemented
**Related risks:** R1 (money), R2 (data of another user), R3 (month boundaries), R7 (archived categories), R8 (incomplete results), R10 (budget warnings), R11 (access without signing in), R12 (accessibility), R13 (currencies), R14 (budget of another month), R15 (planned counted as spent)

The start page of the app. It answers two questions: how much can I still spend this month, and where does the money go?

In the examples today is 17 December 2026, unless another date is written: 17 days of the month have passed (today included) and 15 are left (today included).

---

### US-DSH-01: See how the month is going

**As a** user
**I want** to see my budget, my spending and what is left as soon as I open the app
**so that** I know how much I can still spend

**Acceptance criteria**

| ID | Given | When | Then |
|---|---|---|---|
| AC1 | I am signed in | I open the app at `/`, or click "Expense Tracker" in the header of any page | The dashboard of the current month opens |
| AC2 | The overall budget is 1700 and I spent KM 850.00 this month | I open the dashboard | I see the budget `KM 1,700.00`, spent `KM 850.00` with "50.0% of the budget used, 54.8% of the month passed", and remaining `KM 850.00` |
| AC3 | I spent KM 850.00 in the 17 days of this month | I open the dashboard | The daily average is `KM 50.00`: what I spent, divided by the days that have passed, today included |
| AC4 | KM 850.00 remains of the budget, and planned items of KM 300.00 are not paid yet | I open the dashboard | I see "KM 36.66 a day left (15 days)" and "After KM 300.00 still to pay". The amount is (850 − 300) / 15, cut to two decimals and never rounded up |
| AC5 | KM 850.00 remains and nothing planned is waiting to be paid | I open the dashboard | I see "KM 56.66 a day left (15 days)" and no line about what is still to pay |
| AC6 | The budget is used up or exceeded, or what is still to pay is more than what remains | I open the dashboard | I see "KM 0.00 a day left (15 days)", never a negative amount |
| AC7 | I spent KM 900.00 in November 2026, a past month | I open the dashboard of November | With a budget of 1700 I see spent `KM 900.00` with "52.9% of the budget used", and remaining `KM 800.00`. The daily average is `KM 30.00` (all 30 days). There is no amount per day left, no line about what is still to pay, and no share of the month that has passed |
| AC8 | January 2027 is a future month | I open its dashboard | I see its budget, spent `KM 0.00` with "0.0% of the budget used", the whole budget remaining, and "This month has not started yet." instead of the daily average. There is no amount per day left, no line about what is still to pay, and no share of the month that has passed |
| AC9 | The month has no overall budget, and I spent KM 850.00 | I open the dashboard | Both the budget and the remaining card say "No budget"; the budget card has a link "Set budget". Spent and the daily average are shown, without a percentage, without an amount per day left and without a line about what is still to pay, also when a planned item is not paid yet. Budgets of categories are not added up to replace it |
| AC10 | I also spent EUR 15.00 this month | I open the dashboard | The EUR expense changes none of the amounts, and I see "Not included: EUR 15.00". With more currencies there is one sum for each, separated by a comma, in the order of their codes: "Not included: EUR 15.00, USD 7.00" |
| AC11 | It is the first day of December, then the last one | I open the dashboard | First day: 3.2% of the month passed and 31 days are left. Last day: 100.0% passed and "(1 day)" is left |
| AC12 | It is 00:30 on 1 December 2026 in `Europe/Sarajevo`, the time zone of every user in Phase 1 (still 30 November in UTC, and on a device set to another zone) | I open the dashboard | December is the current month, and one day has passed |
| AC13 | I look at the dashboard | I click Previous or Next, reload the page, or go back | The month is in the address (`/?month=2027-01`) and stays. An address without a month, or with one that is not valid (`2026-13`, `abc`, before `2000-01`, after `2100-12`), opens the current month without an error. Previous is disabled in January 2000 and Next in December 2100 |
| AC14 | A month is slow to load | I click Next twice before the first answer arrives | Next moves one month only. Until the answer arrives, the old month stays on the screen, dimmed and marked as busy, under its own name; all figures always belong to the month in the header |
| AC15 | The server cannot return a part of the data (the budget, the plan, the expenses or the categories) | I open the dashboard | I see "Could not load the dashboard. Try again." and a Try again button, and no figures at all. After Try again, the dashboard is shown |
| AC16 | I add, change or delete an expense, or change the budget | I open the dashboard again | Its figures follow the change, and budget, spent, remaining and used are the same as on the Budget page of that month |
| AC17 | User B has a budget, planned items and expenses in the same month | I (user A) open the dashboard | I see only my own data |
| AC18 | I look at the dashboard of November 2026 | I click "Add expense", or "Edit budget" ("Set budget" without a budget) | The form of a new expense opens, or the Budget page of November 2026 |
| AC19 | The budget is 1000.00 and I spent 799.99, 800.00, 1000.00 or 1000.01 | I open the dashboard | The remaining card has no warning, "Close to the limit: 80% or more is used.", "The budget is used up." or "Over the budget.", the same as on the Budget page (US-BUD-03) |
| AC20 | The month has no budget (overall or of a category), no expenses and no planned items in any state (*planned*, *paid* or *skipped*) | I open the dashboard | I see "Nothing here yet for December 2026." with the links "Set budget" and "Add expense", instead of empty cards |
| AC21 | I use the keyboard | I press Enter on Previous or Next, and the month loads | The focus stays on that button. When the button is now disabled (AC13), the focus moves to the other one, so it is never lost |
| AC22 | The budget is 1700 and I have no expenses this month | I open the dashboard | Spent is `KM 0.00` with "0.0% of the budget used, 54.8% of the month passed", the daily average is `KM 0.00` and the whole budget remains |
| AC23 | The budget is 1700 and I spent KM 1,850.00 | I open the dashboard | I see "108.8% of the budget used", and the remaining card says "Over by KM 150.00" instead of an amount |
| AC24 | A planned item of EUR 40.00 is not paid yet | I open the dashboard | It does not change the amount per day, and it is not in "still to pay" on the card |
| AC25 | I am not signed in | I open `/` or `/?month=2026-11`, or click "Expense Tracker" on the sign-in page | I see the sign-in page. After I sign in, the dashboard opens, for November 2026 when the address named it (US-AUTH-02/AC9) |

**Risks:** R1, R2, R3, R8, R10, R11, R12, R13, R14, R15
**Notes:**
- The dashboard needs no new API and no new table. It reads the budget, the plan, the categories and the newest expenses of the month from the endpoints that already exist; only the daily figures and the split of the spending are new rules, in `Core`.
- AC1: signing in and registering lead to the dashboard (US-AUTH-01/AC1, US-AUTH-02/AC1). A page that was asked for before signing in still comes first (US-AUTH-02/AC9).
- AC2: both percentages are cut to one decimal, not rounded up, the same as the used part of a budget (US-BUD-02/AC9).
- AC3: the average is an ordinary amount, so it is rounded to two decimals, half up. AC4 is a limit, so it is cut: 15 × 36.67 would be more than there is.
- AC4 (decided 2026-12-27): what is planned and not paid is taken off first. Otherwise a rent that is not paid yet would look like money to spend. The remaining card stays budget − spent, the same as on the Budget page. AC24: items in other currencies cannot be taken off an amount in KM; they are listed in their own currency (US-DSH-03/AC1).
- AC7 and AC8: the amount per day makes sense only for the current month. Past, current and future are decided by the same "today" as in AC12.
- AC15: one message for the whole page (decided 2026-12-27), as on the plan. A part without its data could be read as "nothing to pay".
- AC18: after saving the expense the expense list opens, as before. The month of the Budget page is in its address (US-BUD-02/AC21).
- AC20: a month with only expenses in another currency, only a budget of a category or only a planned item, also a *skipped* one, is not empty.
- AC7 and AC8: unpaid items of a past or a future month are still listed below, with Pay (US-DSH-03/AC5, AC9).
- AC10: written as on the Budget page (US-BUD-02/AC5).
- AC21 (decided 2026-12-27): a browser takes the focus away from a button that becomes disabled, and the keyboard would start again from the top of the page.
- AC21 to AC25 were added in the review of the story (2026-12-27).

---

### US-DSH-02: See where the money goes

**As a** user
**I want** to see my spending by category
**so that** I notice early which category takes too much

**Acceptance criteria**

| ID | Given | When | Then |
|---|---|---|---|
| AC1 | Food has a budget of 600 and I spent KM 480.00 in it | I open the dashboard | Food is listed with a bar filled to 80%, "KM 480.00 of KM 600.00", "80.0% used" and "KM 120.00 left" |
| AC2 | Entertainment has a budget of 200 and I spent KM 245.00 in it | I open the dashboard | The bar is full and never longer than its frame, and I see "122.5% used" and "Over by KM 45.00" |
| AC3 | Categories have used 79.99%, 80%, 100% and more than 100% of their budgets | I look at them without seeing colors, or use a screen reader | Each state is written with the words of US-BUD-03; below 80% there is no warning |
| AC4 | Some categories have a budget, one of them is archived, and one has expenses but no budget | I open the dashboard | The categories with a budget are listed in the order of the Budget page, the archived one marked "Archived". The one without a budget is not in this list; its spending is in the split (AC6) |
| AC5 | No category has a budget in the month | I open the dashboard | I see "No category budgets for this month." |
| AC6 | I spent KM in three categories | I open the dashboard | I see one bar split into three parts, the largest first, and under it the name, the amount and the share of each category |
| AC7 | I spent KM in exactly five categories, then in a sixth and a seventh | I open the dashboard | Five categories are shown one by one. With more, the five largest are shown one by one and the rest together, with their number, sum and share: "All others (1)" with six categories, "All others (2)" with seven |
| AC8 | Two categories have the same amount | I open the dashboard | They are in the order of reports (US-REP-02/AC4): by name, "Other" last |
| AC9 | A category has less than 0.05% of the spending | I open the dashboard | Its share is `<0.1%`, as in reports (US-REP-02/AC9), and its part of the bar can still be seen |
| AC10 | The category "Other" is among the five largest and there are more than five | I open the dashboard | "Other" and "All others" are two different lines |
| AC11 | Two categories have the same color | I open the dashboard | Their parts of the bar are separated by a gap, and the names are in the text under it |
| AC12 | I have no KM expenses in the month | I open the dashboard | Instead of the split I see "No spending in KM this month." |
| AC13 | An archived category has KM expenses in the month | I open the dashboard | It is counted in the split and marked "Archived" |
| AC14 | I spent KM 10.00 in Food and EUR 1000.00 in Travel | I open the dashboard | The split has only Food, with KM 10.00 and `100.0%` |
| AC15 | Categories have budgets and expenses in the month | I open the dashboard and the Budget page of that month | Budget, spent, remaining, used and the warning of each category are the same on both |
| AC16 | Travel has a budget of 100, and I spent only EUR 1000.00 in it | I open the dashboard | Travel is listed with "KM 0.00 of KM 100.00" and an empty bar |
| AC17 | I have expenses on 30 November at 23:59 and on 1 December at 00:00 | I open the dashboard of December, then of November | Each expense counts in the bars and in the split of its own month, by local date |

**Risks:** R1, R3, R7, R10, R12, R13
**Notes:**
- The split is one bar and not a pie chart (decided 2026-12-27): it is easier to read and fits a phone.
- AC14: the split shows KM only, like the budget. Other currencies are in "Not included" (US-DSH-01/AC10); reports show every currency (US-REP-01).
- AC7: the share of "All others" is calculated from its sum, not by adding rounded shares. The shares are not adjusted to add up to 100.0%, as in reports.
- AC10: a user can also name a category "All others"; the number in brackets is then the only difference, and that is accepted.
- AC17: the same rule as on the Budget page (US-BUD-02/AC8) and in reports.
- AC13 to AC17 were added in the review of the story (2026-12-27).
- AC9: a part has a minimum width, so the bar shows the order and the approximate size; the exact numbers are in the text.

---

### US-DSH-03: See what is still to pay and the latest expenses

**As a** user
**I want** to see what I still have to pay and what I entered last
**so that** I do not forget a bill and notice a mistake quickly

**Acceptance criteria**

| ID | Given | When | Then |
|---|---|---|---|
| AC1 | The month has planned items that are *planned*, *paid* and *skipped* | I open the dashboard | Only the *planned* ones are listed, each with its description, expected date as on the plan (`2026-12-20`; nothing when it has none), amount in its own currency and a Pay link, in the order of the plan (US-PLN-03/AC16) |
| AC2 | The month has five items to pay, then six | I open the dashboard | Five: all are listed. Six: the first five are listed, with "Showing 5 of 6". The link "All planned expenses" opens the plan of that month |
| AC3 | An item is listed | I click Pay | The pay form of that item opens (US-PLN-02/AC1). After saving or Cancel the plan of the month of the item opens (US-PLN-02/AC22) |
| AC4 | The month has no items to pay | I open the dashboard | I see "Nothing left to pay." |
| AC5 | An item of a past month was not paid | I open the dashboard of that month | It is listed with Pay, because it can still be paid. The expense gets today's date, so it counts in the spending of this month, not of the month of the item (US-PLN-02/AC8) |
| AC6 | I have seven expenses in the month and some in other months | I open the dashboard | I see the six newest expenses of that month, with date (`2026-12-16 14:05`, as in the expense list), merchant, description, category and amount in its own currency. The date opens the expense |
| AC7 | – | I click "All expenses" | The expense list opens |
| AC8 | The month has no expenses, but it has a budget | I open the dashboard | I see "No expenses in December 2026." |
| AC9 | An item of January 2027, a future month, is not paid yet | I open the dashboard of January and pay it today | It is listed with Pay. The expense gets today's date, so it counts in the spending of this month; January stays without spending (US-PLN-02/AC9) |

**Risks:** R3, R7, R8, R13, R15
**Notes:**
- AC3 (decided 2026-12-27): the way back after paying stays the one of the plan, so there is one rule for paying.
- AC1: an item whose expected date has passed is not marked as late: many bills have a period and not a day (Phase 1 decision for planned expenses).
- AC6: with six expenses or fewer, all are shown. The order is the one of the expense list (US-EXP-04/AC11): of two expenses with the same date, the one added later is above.
- AC5 and AC9: the date can be changed in the pay form; the expense then counts in the month of that date.
- AC9 was added in the review of the story (2026-12-27).
- AC7: the list opens as I left it, with its filters (US-EXP-04/AC28 says how many are active).
