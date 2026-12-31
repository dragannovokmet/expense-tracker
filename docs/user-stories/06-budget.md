# Budget

**Phase:** 1b
**Status:** Tested
**Related risks:** R1 (money), R2 (data of another user), R3 (month boundaries), R6 (validation gaps), R7 (archiving and deleting a category), R8 (incomplete results), R10 (warnings), R12 (accessibility), R13 (currencies), R14 (earlier months), R17 (double submit), R19 (amount input)

---

### US-BUD-01: Set a monthly budget

**As a** user
**I want** to set how much I may spend in a month, in total and per category
**so that** I have a limit to compare my spending with

**Acceptance criteria**

| ID | Given | When | Then |
|---|---|---|---|
| AC1 | I have no budget | I set the overall budget for December 2026 to `1700` | The budget of December and of every later month is KM 1,700.00. Earlier months still have no budget |
| AC2 | The overall budget is 1700 since October | I set it to `1850` in December | October and November keep 1700; December and later months have 1850 |
| AC3 | I have a category | I set a budget for that category | It follows the same rules as the overall budget and does not change the overall budget or other categories |
| AC4 | The budget is 1700 since October and 2000 since January | I set it to `1850` in December | December has 1850; January and later keep 2000 |
| AC5 | The current month is December, and my only budget starts in December | I set the budget of September to `1500` | I am asked first: "This changes past months: September 2026 to November 2026. Save it?" After I confirm, September to November have 1500 and December keeps its budget |
| AC6 | The budget is 1700 since October | I remove it in December | December and later months have no budget; October and November keep 1700 |
| AC7 | I am setting a budget | I enter an amount | The amount follows the rules of an expense amount (US-EXP-01/AC4 to AC8, AC15 to AC18, AC21): `0.01` to `999999.99`, at most 2 decimals, decimal comma or point, the same messages |
| AC8 | The overall budget is 1700 | I set category budgets that add up to more than 1700 | It is accepted: the overall and the category budgets are independent limits |
| AC9 | A category is archived | I try to set a budget for it | It is not offered. An API request is rejected with status 400 and "This category is archived." A budget it already has stays and can be removed |
| AC10 | A category that can be deleted has a budget | I delete the category | The category and its budgets are deleted |
| AC11 | User B has budgets | I (user A) open my budget, or send an API request with a category of user B | I see only my own budgets. The request is rejected with status 400 and "Category is not valid.", the same as for a category that does not exist |
| AC12 | I am setting a budget | I click Save twice quickly, or the same request arrives twice at the same moment | There is one budget for that month, and no server error |
| AC13 | – | An API request sends no month, or a value that is not a month (`2026-13`, `abc`) | It is rejected with status 400 and "Month is required." or "Month is not valid." |
| AC14 | The current month is December, and the budget is 1700 since September | I remove the budget of October | I am asked first: "This changes past months: October 2026 and all later months. Save it?" After I confirm, September keeps 1700 and October and later have no budget |
| AC15 | A month has no budget | I remove its budget | Nothing is stored or changed, and there is no error. An API request answers 204 |
| AC16 | The current month is December | I set or remove the budget of December or of a later month | It is saved without a question |
| AC17 | The question of AC5 or AC14 is shown | I cancel it | Nothing is saved: every month keeps the budget it had |
| AC18 | The budget is 1700 since October and the current month is December | I set the budget of November to `1700` | It is saved as a change from November, without a question, because no month changes its amount |
| AC19 | The budget is 1700 since September and 2000 since December | I remove the budget of October | October and November have no budget; September keeps 1700, December and later months keep 2000 |
| AC20 | – | An API request reads, sets or removes a budget of a month before `2000-01` or after `2100-12` | It is rejected with status 400 and "Month is not valid." `2000-01` and `2100-12` are accepted |
| AC21 | I look at a month that is not the current one | I set a budget | It is set from the month shown, not from the current month, and the page stays on that month |
| AC22 | The question of AC5 or AC14 is shown | I go to another month, for example with Back | The question closes and nothing is saved |
| AC23 | I set or remove the budget of January 2027 | I go to December while it is being saved, and then it fails | The message names the month and what failed: "The budget of January 2027 was not saved. Something went wrong. Try again." ("was not removed" for a removal). After a failed save the amount field is empty |
| AC24 | Saving or removing the budget of January failed, and its message is shown | I go to another month | The message is not shown there |

**Risks:** R2, R6, R7, R14, R17, R19
**Notes:**
- **A budget covers a calendar month**, from the 1st to the last day, and does not depend on the day the salary arrives (decided 2026-12-17). Spending starts from zero every month; what is left is not carried over. Income is Phase 5.
- **A budget is valid from a month until the next change** (decided 2026-12-17), so it does not have to be entered every month.
- AC15 and AC18: removing from a month that has no budget stores nothing, so it cannot cut off an amount entered later for an earlier month. Setting the amount that is already valid does store a change: from then on a change of an earlier month ends there.
- AC22 to AC24 were added on 2026-12-28 (ET19): since the month is in the address (US-BUD-02/AC21), Back can change it while a question is open or a save is running. The amount of AC23 goes, because another Save would set it for the month that is now on the screen. An amount that was typed and not saved stays when I go to another month, so it can be typed first.
- Keyboard and screen reader (ET20): Save keeps the focus. After Remove it goes to the name of the row, or to the title when the row is gone with its budget (see "Keyboard focus" in `docs/architecture.md`).
- AC21: the form has no month field. To set the budget of another month I first go to it with Previous or Next (decided 2026-12-21).
- A budget is removed from its line on the page, so the budget of an archived category can be removed although the form does not offer it (AC9).
- AC20: the months are limited to `2000-01` to `2100-12` (decided 2026-12-21).
- AC4: a change already entered for a later month stays. The form says until when the amount is valid ("Valid until December 2026").
- AC5: a budget of a past month can be entered and corrected (decided 2026-12-17), for example when earlier months were kept in Excel. The question names every past month that changes, because one change can reach several months. The months are written in one of three forms: one month (`November 2026`), when the next change starts in the month after it; a range (`September 2026 to November 2026`), when a later change ends it; or `September 2026 and all later months`, when no later change ends it. A range names every month that changes, so it can include the current month and future ones (`October 2026 to February 2027`, when today is in December 2026 and the next change is in March). Removing a budget in a past month asks the same way (AC14). The question is in the form only; the API has no such check.
- **The budget is in KM only** for now (decided 2026-12-17). There is no currency field. With localization (Phase 5) the default currency will depend on the region and can be changed.
- AC9: an archived category can still have expenses in the month, so its budget keeps its meaning.
- Two tabs: the last saved amount wins. A budget is one number, so nothing else can be lost.
- API: `GET /api/budgets?month=2026-12`; `PUT /api/budgets` with `month`, `categoryId` (empty for overall) and `amount`, answers 200; `DELETE /api/budgets?month=2026-12&categoryId=…` answers 204, also when there was no budget (AC15).
- The question of AC5 and AC14 is shown in a dialog titled "Change past months?" with the buttons "Save" and "Cancel", also for a removal, because the question ends with "Save it?" (decided 2026-12-21).
- Under the form the page says from which month the amount applies ("The amount applies from December 2026 on."), followed by "Valid until …" when a later change ends the current budget (AC4, decided 2026-12-21).

---

### US-BUD-02: Compare spending with the budget

**As a** user
**I want** to see how much of the budget I have used
**so that** I know how much I can still spend

**Acceptance criteria**

| ID | Given | When | Then |
|---|---|---|---|
| AC1 | The overall budget is 1700 and I spent KM 425.00 this month | I open Budget | I see the current month with budget `KM 1,700.00`, spent `KM 425.00`, remaining `KM 1,275.00` and used `25.0%` |
| AC2 | The budget is 1700 and I spent KM 1,850.00 | I open Budget | Instead of a remaining amount I see "Over by KM 150.00", and used is `108.8%` |
| AC3 | Food has a budget | I open Budget | Only expenses in Food count towards it |
| AC4 | Some categories have no budget | I open Budget | Their KM expenses count towards the overall budget. A category with spending and no budget is listed with its amount and "No budget" |
| AC5 | I also spent EUR 15.00 this month | I open Budget | The EUR expense does not change spent, remaining or used. I see "Not included: EUR 15.00" |
| AC6 | I have no overall budget for the month | I open Budget | I see "No budget for this month." and what I spent, without a percentage. Category budgets of the month are still compared |
| AC7 | I add an expense, delete it, or change its amount, category, currency or month | I open Budget again | Spent, remaining and used follow the change |
| AC8 | I look at a month | I click Previous or Next | I see the budget that is valid in that month and the spending of that month. Future months can be opened too |
| AC9 | The budget is 1000.00 and I spent 799.99 | I open Budget | Used is `79.9%`: the percentage is cut to one decimal, not rounded up |
| AC10 | The server cannot return the budget | I open Budget | I see "Could not load the budget. Try again." and a Try again button, not "No budget for this month." |
| AC11 | User B has expenses in the same month and categories | I (user A) open Budget | Only my expenses count in spent, remaining and used |
| AC12 | A category has a budget and no expenses in the month | I open Budget | It is listed with spent `KM 0.00`, the whole budget remaining and used `0.0%` |
| AC13 | Food has its own budget | I open Budget | My KM expenses in Food count towards the Food budget and also towards the overall budget |
| AC14 | The overall budget is 1700 and I have no KM expenses in the month | I open Budget | Spent is `KM 0.00`, remaining `KM 1,700.00` and used `0.0%` |
| AC15 | The overall budget is 1700 and I spent KM 1234.50 this month | I open Budget | I see budget `KM 1,700.00`, spent `KM 1,234.50`, remaining `KM 465.50` and used `72.6%`. Amounts are written as in the expense list: a comma between thousands, no separator below 1000 |
| AC16 | I look at the first month (January 2000) or the last one (December 2100) | I look at Previous and Next | Previous is disabled in January 2000 and Next in December 2100 |
| AC17 | A category with a budget is archived | I open Budget | It is listed in its place in the category order, marked "Archived", and compared and warned like any other |
| AC18 | The budget is 0.01 and I spent KM 999,999.99 | I open Budget | Used is `9,999,999,900.0%`: the whole number, with a comma between thousands, without an upper limit |
| AC19 | A month is slow to load | I click Next twice before the first answer arrives | Next moves one month only, and the figures on the screen always belong to the month in the header |
| AC20 | A category has no budget and no KM or other expenses in the month | I open Budget | It is not listed. It is still offered in the form, if it is active |
| AC21 | The address of the Budget page names a month (`/budget?month=2026-11`) | I open the address, reload the page, go to another month and press Back | The budget of the month in the address is shown, and Previous and Next change the address. An address without a month, with a value that is not a month (`2026-13`, `abc`) or with a month outside `2000-01` to `2100-12` opens the current month, without an error |

**Risks:** R1, R2, R3, R7, R8, R10, R13
**Notes:**
- AC5: there is no conversion in Phase 1. A foreign payment enters the budget in Phase 4, when the bank statement gives its amount in KM. Until then, a user who knows the amount the bank took can record the expense in KM.
- AC7 and AC8: an expense belongs to a month by its local date, the same rule as in reports (US-REP-01/AC9).
- AC9: with rounding, 799.99 of 1000.00 would show `80.0%` without the 80% warning, which looks like a defect. This differs on purpose from shares in reports (US-REP-02/AC8), where no threshold depends on the number.
- Amounts are shown as in the expense list and in reports: two decimals and a comma between thousands (`KM 1,700.00`), until localization (Phase 5). Corrected on 2026-12-18; the first version of this note said "without a thousands separator", which did not match the expense list. The input field does not accept the separator (US-EXP-01/AC18).
- The page lists the overall budget first, then the categories in the order of the category list (by name, "Other" last).
- AC11 and AC12 of US-BUD-02 and AC14 of US-BUD-01 were added after the review of the stories (2026-12-18); AC15 to AC17 of US-BUD-01 and AC13, AC14 of US-BUD-02 after the second review; AC15 of US-BUD-02 on 2026-12-18, with the amount format (US-REP-01/AC21). AC17 took the cancel step out of AC5 and AC14, so each AC has one behavior. AC18 to AC21 of US-BUD-01 and AC16 to AC20 of US-BUD-02 were added at the start of the implementation (ET14, 2026-12-21).
- AC21 (decided 2026-12-27): the same rule as for the plan (US-PLN-03/AC18). The dashboard needs it to open the budget of the month it shows (US-DSH-01/AC18).
- AC20: the list has only the categories that have a budget or expenses in the month (decided 2026-12-21), so it stays short.
- AC17: restoring an archived category changes nothing in its budgets; only the mark disappears.
- AC19: until the answer arrives, further clicks on Previous and Next are ignored, as in the expense list (US-EXP-04/AC25) and in reports (US-REP-01/AC19).
- Comparing planned expenses with the budget is in US-PLN-03.
- The overall budget is shown as a table with one line, laid out like the category budgets (decided 2026-12-21).
- AC10: when the list of categories for the form cannot be loaded, the page shows the same message and Try again as for the budget (decided 2026-12-21).

---

### US-BUD-03: Warn me before I overspend

**As a** user
**I want** a warning when I come close to a budget or go over it
**so that** I can slow down in time

**Acceptance criteria**

| ID | Given | When | Then |
|---|---|---|---|
| AC1 | The budget is 1000.00 | I spent 799.99 | There is no warning |
| AC2 | The budget is 1000.00 | I spent 800.00 | I see "Close to the limit: 80% or more is used." |
| AC3 | The budget is 1000.00 | I spent 999.99 | I still see the warning of AC2 |
| AC4 | The budget is 1000.00 | I spent exactly 1000.00 | I see "The budget is used up." |
| AC5 | The budget is 1000.00 | I spent 1000.01 | I see "Over the budget." |
| AC6 | The budget is 999999.99 | I spent 799999.99 (just under 80%), then 800000.00 (just over) | No warning, then the warning of AC2. Thresholds are compared with exact amounts, never with the displayed percentage |
| AC7 | Food is over its budget and the overall budget is at 50% | I open Budget | Only Food has a warning. Each budget has its own state |
| AC8 | A budget has a warning | I delete or reduce an expense, or raise the budget, so that less than 80% is used | The warning is gone |
| AC9 | A budget has a warning | I look at it without seeing colors, or use a screen reader | The state is written as text, not shown only by color |

**Risks:** R1, R10, R12
**Notes:**
- AC6: 80% of 999999.99 is 799999.992, an amount with three decimals. Rounding the threshold to two decimals would move the warning.
- Warnings are shown on the Budget page. Notifications come with the Android app (Phase 3).
- "Exactly 100%" is its own state: nothing is overspent yet, but nothing is left either.
