# Test Cases: Budget

**User stories:** `docs/user-stories/06-budget.md`
**Status:** Reviewed
**Related risks:** R1 (score 6), R2 (score 6), R3 (score 6), R7 (score 6), R13 (score 6), R14 (score 6), R19 (score 6), R6 (score 4), R8 (score 4), R10 (score 4), R17 (score 4), R12 (score 2)

"Budget" without a category means the overall budget. Amounts are in KM unless another currency is written.

---

## US-BUD-01: Set a monthly budget

| ID | Title | Covers | Type | Technique | Level | Test data | Expected result | Risk | Priority |
|---|---|---|---|---|---|---|---|---|---|
| TC-BUD-001 | A budget is valid from its month on, not before | AC1 | + / − | BVA | Integration, API, UI, DB | No budget. API: set October 2026 to 1700; read September, October, November 2026 and October 2027. UI: browser clock in October 2026; set 1700 in the form; then Previous | 200. September has no budget; the other three have 1700.00. The database has one row, with exactly 1700.00. UI: October shows `KM 1,700.00`, September "No budget for this month." | R14 | High |
| TC-BUD-002 | Which amount is valid in a month | AC1, AC2, AC3, AC4, AC6, AC19 | + / − | ST, BVA | Unit | The timeline table below, once for the overall budget and once for a category | As in the table | R14 | High |
| TC-BUD-003 | A changed budget does not change earlier months | AC2 | + / − | BVA | API | 1700 since September 2026; set November to 1850. Then set November again to 1900 | September and October 1700.00, November and December 1850.00. Then November 1900.00, October still 1700.00 | R14 | High |
| TC-BUD-004 | A later change stays | AC4 | + / − | BVA | Unit, API, UI | 1700 since August and 2000 since November 2026; set October to 1850 | September 1700.00, October 1850.00, November 2000.00. Browser clock 17 Dec 2026; the forms are only opened, nothing is saved, so no question is asked. The form for October says "Valid until October 2026"; the form for November does not say until when | R14 | High |
| TC-BUD-005 | A change or removal in past months asks first | AC5, AC14, AC15, AC16, AC17, AC18 | + / − | DT | Unit, UI | The question table below. UI: browser clock 17 Dec 2026, budget 1850 since December; set January 2027 to 1900; set September to 1500: Cancel, then again and confirm. Then remove October and confirm | Unit: as in the table. UI: January is saved without a question. "This changes past months: September 2026 to November 2026. Save it?" After Cancel, September has no budget. After confirming: September to November 1500.00, December 1850.00, August none. Removing October: "This changes past months: October 2026 to November 2026. Save it?" (December has its own budget); then September 1500.00, October and November none, December 1850.00 | R14 | High |
| TC-BUD-006 | Removing a budget ends it from that month on | AC6, AC15 | + / − | ST, BVA | Unit, API, UI | API: 1700 since September 2026; remove it in November; then remove it again; then set December to 1800. Then remove August (before the first budget) and set July to 1500. UI: browser clock in November 2026; 1700 since September; remove it | 204. September and October 1700.00; November and December none. The second removal is 204 and changes nothing. Then November none, December 1800.00. Removing August: 204 and nothing is stored, so August is 1500.00 after July is set. UI: October keeps `KM 1,700.00`, November shows "No budget for this month." | R14 | High |
| TC-BUD-007 | The amount of a budget follows the rules of an expense amount | AC7 | + / − | BVA, EP | API, UI | API: `0`, `0.01`, `999999.99`, `1000000.00`, `10.555`, no amount. Form: `1700,50`, `1700.50`, `0`, `1,000`, `abc`, empty | `0.01`, `999999.99` and both 1700.50 are saved exactly. `0`: "Amount must be greater than 0." `1000000.00`: "Amount can be at most 999,999.99." `10.555` and `1,000`: "Amount can have at most 2 decimals." `abc`: "Amount is not a valid number." Nothing: "Amount is required." API 400. The old budget stays after a rejection | R19 | High |
| TC-BUD-008 | Overall and category budgets are independent | AC3, AC8 | + / − | EP | API | Overall 1700; Food 1000; Fuel 900; then Food changed to 1100 and removed | All are accepted, although 1900 is more than 1700. The overall budget and Fuel never change | R6 | Medium |
| TC-BUD-009 | No new budget for an archived category | AC9 | + / − | DT | API, UI | Travel with a budget of 300 since October, then archived. Set November to 400; remove the budget. Control: the same for an active category | Setting: 400 "This category is archived." and not offered on the page; 300.00 stays, marked as archived. Removing: 204. Control: accepted | R7 | High |
| TC-BUD-010 | Deleting a category deletes its budgets | AC10 | + / − | ST | Integration, API, DB | `Hobby` without expenses, with a budget in October and another in November; Food with a budget; an overall budget. Delete `Hobby`. Control: a category with an expense and a budget | 204. No rows of `Hobby` in the database; the Food and overall budgets stay. Control: 409 "This category has expenses. Archive it instead." and its budget stays | R7 | High |
| TC-BUD-011 | Budgets of another user | AC11 | + / − | – | API, DB | A has 1700 and B has 900 for October. A sets a budget with B's category, and with an ID that does not exist. Control: A's own category | A reads 1700.00 and B 900.00. Both requests: 400 "Category is not valid.", with equal answers; nothing is saved. Control: 200 | R2 | High |
| TC-BUD-012 | A double save makes one budget | AC12 | + / − | EG | UI, Integration, DB | UI: a double click on Save. Integration: two requests for the same month at the same moment, for overall and for a category, with 1700 and 1800 | UI: one request, one budget. Integration: both answers are 200; one row with 1700.00 or 1800.00. Never 500 | R17 | Medium |
| TC-BUD-013 | Month that is missing or not valid | AC13 | + / − | EP, BVA | Unit, API | Read, set and remove with: no month, `2026-00`, `2026-13`, `2026-1`, `2026-10-05`, `abc`. Control: `2026-01`, `2026-12`. The limits of the range are in TC-BUD-031 | 400 with "Month is required." or "Month is not valid." Control: success | R6 | Medium |
| TC-BUD-029 | The amount that is already valid can be set again | AC18 | + / − | DT, ST | Unit, API, UI | 1700 since October 2026. UI: browser clock 17 Dec 2026; set November to 1700; then set October to 1800 and confirm. Control: set September to 1700 | Unit: no question for November; September and October ask. API: 200; November 1700.00. UI: November is saved without a question. For October: "This changes past months: October 2026. Save it?"; then October 1800.00 and November still 1700.00. Control: September is asked about, because it had no budget | R14 | High |
| TC-BUD-030 | Removing a budget keeps a later change | AC19 | + / − | ST, BVA | API, UI | 1700 since September 2026 and 2000 since December 2026; remove October. UI: browser clock 17 Dec 2026 | 204. September 1700.00; October and November none; December 2026 and January 2027 2000.00. UI: "This changes past months: October 2026 to November 2026. Save it?"; after confirming, the same amounts | R14 | High |
| TC-BUD-031 | The first and the last month | AC20 | + / − | BVA | Unit, API | Read, set and remove with `0001-01`, `1999-12`, `2101-01`, `9999-12`. Control: `2000-01`, `2100-12` | 400 "Month is not valid.", never 500. Control: success | R6 | Medium |
| TC-BUD-037 | A budget is set from the month shown | AC21 | + / − | ST | UI | Browser clock 17 Dec 2026; no budgets. Next; set the overall budget to 1900 and Food to 300; then Previous | The page stays on January 2027 after saving, without a question, with `KM 1,900.00` and Food `KM 300.00`. December 2026 shows "No budget for this month." and no Food budget | R14 | High |
| TC-BUD-039 | Another month closes the question about past months | AC22 | + / − | EG | UI | Browser clock 17 Dec 2026; 1000 since October 2026. Previous; set November to 500; Back while the question is open | The question is shown; after Back it is gone, December 2026 is shown, and November still has 1000.00 | R14 | High |
| TC-BUD-040 | A save that fails after I left its month | AC23 | + / − | EG, EP | UI | Browser clock 17 Dec 2026; 1700 since December. Next; set January to 1900, the answer is held back; Back; the answer is an error: (a) 500, (b) 400 "This category is archived." (c) The same with Remove and 500, with 250 typed in the amount field | Under December 2026, with `KM 1,700.00`: (a) "The budget of January 2027 was not saved. Something went wrong. Try again." (b) "The budget of January 2027 was not saved. This category is archived.", and no message at a field. In both, the amount field had 1900 and is now empty. (c) "The budget of January 2027 was not removed. Something went wrong. Try again."; 250 stays | R14 | High |
| TC-BUD-041 | The message of a failed save stays with its month | AC24 | + / − | ST | UI | Browser clock 17 Dec 2026. Next; set January to 1900, the answer is (a) 500, (b) 400 "This category is archived."; then Back | January: (a) "Something went wrong. Try again." above the form, (b) "This category is archived." at the field. December: no message | R14 | High |

**Timeline table (TC-BUD-002):** what was entered, and the amount valid in each month of 2026/2027.

| Entered | Sep | Oct | Nov | Dec | Jan 2027 |
|---|---|---|---|---|---|
| Nothing | – | – | – | – | – |
| Oct 1700 | – | 1700 | 1700 | 1700 | 1700 |
| Oct 1700, Dec 1850 | – | 1700 | 1700 | 1850 | 1850 |
| Oct 1700, Jan 2000, then Dec 1850 | – | 1700 | 1700 | 1850 | 2000 |
| Oct 1700, Dec removed | – | 1700 | 1700 | – | – |
| Oct 1700, Nov removed, Jan 1800 | – | 1700 | – | – | 1800 |
| Oct 1700, Oct removed | – | – | – | – | – |
| Sep 1700, Dec 2000, then Oct removed | 1700 | – | – | 2000 | 2000 |
| Dec 1850, then Sep 1500 | 1500 | 1500 | 1500 | 1850 | 1850 |

**Question table (TC-BUD-005):** the current month is December 2026.

| Changed month | Next change entered later | Question |
|---|---|---|
| December 2026 | – | None |
| January 2027 | – | None |
| November 2026, same amount as the valid one | – | None |
| A past month without a budget, removed | – | None |
| November 2026 | December 2026 | "This changes past months: November 2026. Save it?" |
| September 2026 | December 2026 | "This changes past months: September 2026 to November 2026. Save it?" |
| September 2026 | November 2026 | "This changes past months: September 2026 to October 2026. Save it?" |
| September 2026 | January 2027 | "This changes past months: September 2026 to December 2026. Save it?" |
| September 2026 | – | "This changes past months: September 2026 and all later months. Save it?" |
| October 2026, removed | December 2026 | "This changes past months: October 2026 to November 2026. Save it?" |
| October 2026, removed | – (1700 since September) | "This changes past months: October 2026 and all later months. Save it?" |

## US-BUD-02: Compare spending with the budget

| ID | Title | Covers | Type | Technique | Level | Test data | Expected result | Risk | Priority |
|---|---|---|---|---|---|---|---|---|---|
| TC-BUD-014 | Remaining amount and percentage | AC1, AC2, AC14, AC15 | + / − | BVA | Unit, API, UI | Budget 1700.00. Spent 0, 425.00, 1699.99, 1700.00, 1700.01, 1850.00. UI: no expenses, then 425.00, then 1234.50, then 1850.00; browser clock in October 2026, expenses in October | Remaining 1700.00 (0.0%), 1275.00 (25.0%), 0.01 (99.9%), 0.00 (100.0%); over by 0.01 (100.0%), over by 150.00 (108.8%). UI: `KM 0.00`, `KM 1,700.00` and `0.0%`; then the texts of AC1 (`KM 1,700.00`, `KM 1,275.00`); then `KM 1,234.50`, `KM 465.50` and `72.6%` (never `KM 1234.50`); then "Over by KM 150.00" and `108.8%` | R1 | High |
| TC-BUD-015 | A category budget counts only its category; the overall budget counts all | AC3, AC4, AC12, AC13 | + / − | EP | API, UI | October: overall 1000, Food 300, Health 200. Food 100.00, Fuel 50.00, an archived category 25.00; nothing in Health | Food: spent 100.00, remaining 200.00. Health: spent 0.00, remaining 200.00, 0.0%. Overall: spent 175.00, including the 100.00 of Food. Fuel and the archived category: their amounts with "No budget" | R1 | High |
| TC-BUD-016 | Other currencies are not included and are listed | AC5 | + / − | EP | API, UI | Budget 1000 for October; KM 100.00, EUR 15.00, EUR 5.00, USD 20.00. Control: a month with KM only | Spent 100.00, 10.0%. "Not included: EUR 20.00, USD 20.00". Control: no such text | R13 | High |
| TC-BUD-017 | A month without a budget | AC6 | + / − | EP | API, UI | Overall budget since October, Food 50 since September; September with KM 40.00 in Food. Then October | September: "No budget for this month.", spent `KM 40.00` without a percentage; Food 40.00 of 50.00, 80.0% and its warning. October: the overall budget is shown | R8 | Medium |
| TC-BUD-018 | The comparison follows every change of an expense | AC7 | + / − | ST | API | October: overall 1000, Food 300, Food expense 100.00. Change the amount to 150.00; the category to Fuel; the currency to EUR; back to KM and Food; the date to September; back to October; delete it | Overall spent: 100, 150, 150, 0, 150, 0, 150, 0. Food spent: 100, 150, 0, 0, 150, 0, 150, 0 | R1 | High |
| TC-BUD-019 | Months are compared by local date, with the budget valid in them | AC8 | + / − | BVA | API, UI | 1000 since September, 2000 since November 2026. Expenses KM 1.00 on 30 Sep 23:59, 2.00 on 1 Oct 00:00, 4.00 on 31 Oct 23:59, 8.00 on 1 Nov 00:30 (31 Oct in UTC). UI: browser clock in October 2026; Previous, then Next three times | September 1.00 of 1000.00, October 6.00 of 1000.00, November 8.00 of 2000.00. UI: September, October, November, then December 2026 (a future month for the browser) with 0.00 spent of 2000.00 | R3 | High |
| TC-BUD-020 | The percentage is cut, not rounded up | AC9 | + / − | BVA | Unit, UI | Budget 1000.00; spent 799.99, 800.00, 999.99, 0.99 | `79.9%`, `80.0%`, `99.9%`, `0.0%`. UI: 799.99 shows `79.9%` and no warning | R10 | Medium |
| TC-BUD-021 | A budget that cannot be loaded | AC10 | + / − | EG | Unit, UI | The budget request answers with an error (intercepted); then it works again. Then the same for the next month only: browser clock 17 Dec 2026, 1700 since December, 1900 since January 2027, Next | "Could not load the budget. Try again." and a Try again button, not "No budget for this month." After Try again, the budget is shown. Next: the message under January 2027 and no figures of December; after Try again `KM 1,900.00` | R8 | Medium |
| TC-BUD-028 | Spending of another user is not counted | AC11 | + / − | – | API | A and B have the overall budget 1000 and Food 300 for October; A spends 100.00 and B 250.00 in Food | A: spent 100.00 overall and in Food; B: 250.00 | R2 | High |
| TC-BUD-032 | Previous and Next stop at the first and the last month | US-BUD-02/AC16 | + / − | BVA | Unit, UI | Browser clock 15 Jan 2000, then 15 Dec 2100. Control: 15 Dec 2026 | January 2000: Previous is disabled, Next is enabled. December 2100: Next is disabled, Previous is enabled. Control: both enabled | R3 | High |
| TC-BUD-033 | An archived category with a budget is shown and marked | US-BUD-02/AC17 | + / − | ST | API, UI | October: overall 1000; Travel 100 with KM 150.00 spent; Food 300 with KM 50.00. Archive Travel; later restore it | Travel is listed after Food, marked "Archived", spent 150.00, "Over the budget."; the overall spent is 200.00. Food is not marked. After restoring: the same amounts, no mark | R7 | High |
| TC-BUD-034 | Large percentages are written in full | US-BUD-02/AC18 | + / − | BVA | Unit, UI | (budget, spent): (1.00, 9.99), (1.00, 10.00), (999999.99, 999999.99), (0.01, 999999.99). UI: the last two, as the overall budget of two months | `999.0%`, `1,000.0%`, `100.0%`, `9,999,999,900.0%`; never `1000.0%`. UI: "The budget is used up.", then "Over by KM 999,999.98" | R1 | High |
| TC-BUD-035 | A slow month answer moves one month only | US-BUD-02/AC19 | + / − | EG | UI | Browser clock in October 2026; 1000 since October, 2000 since November, 3000 since December. The answer for November is held back with `Page.RouteAsync`; click Next twice; release it. Control: Next with no delay. Then, with the clock in December 2026, 1700 since December and 1900 since January: Next, Back while January is held back, release it | While held: the figures of October are not shown under another month. After release: November 2026 with `KM 2,000.00`, not December, and one request was sent. Control: December with `KM 3,000.00`. After Back: December 2026 with `KM 1,700.00` stays | R8 | Medium |
| TC-BUD-036 | Only categories with a budget or expenses are listed | US-BUD-02/AC20 | + / − | EP | API, UI | October: Food with a budget of 300 and no expenses; Fuel without a budget, KM 50.00; Bills with EUR 5.00 only and no budget; Health with nothing | Food, Fuel and Bills are listed; Health is not. UI: the form still offers Health | R8 | Medium |
| TC-BUD-038 | The month in the address of the Budget page | US-BUD-02/AC21 | + / − | EP, BVA | UI | Browser clock 17 Dec 2026; 1700 since November 2026, 1900 since January 2027. Open `/budget?month=2026-11`; reload; Next twice; Back. Addresses with `2026-13`, `abc`, `1999-12`, `2101-01`, and without a month. Control: `2000-01`, `2100-12` | November with 1700 before and after the reload; January 2027 with 1900; Back shows December. The other addresses open December 2026 without an error. Control: January 2000 and December 2100 | R3 | High |

## US-BUD-03: Warn me before I overspend

| ID | Title | Covers | Type | Technique | Level | Test data | Expected result | Risk | Priority |
|---|---|---|---|---|---|---|---|---|---|
| TC-BUD-022 | Warning thresholds | AC1, AC2, AC3, AC4, AC5 | + / − | BVA | Unit, API | Budget 1000.00; spent 0, 799.99, 800.00, 999.99, 1000.00, 1000.01 | None, none, close to the limit, close to the limit, used up, over | R10 | Medium |
| TC-BUD-023 | Thresholds use exact amounts | AC6 | + / − | BVA, EG | Unit | Budget 999999.99: spent 799999.99, 800000.00. Budget 0.03: spent 0.02, 0.03. Budget 0.01: spent 0.01, 0.02 | None, close to the limit. None, used up. Used up, over | R10 | Medium |
| TC-BUD-024 | Each state has its text on the page | AC1, AC2, AC4, AC5, AC9 | + / − | EP | UI | Budget 1000.00 for October; spent 799.99, 800.00, 1000.00, 1000.01 | No warning; "Close to the limit: 80% or more is used."; "The budget is used up."; "Over the budget." The text is in the accessibility tree | R10 | Medium |
| TC-BUD-025 | Every budget has its own warning | AC7 | + / − | DT | API, UI | (a) Overall 1000, Food 100, Food spent 150.00. (b) Overall 100, Food 1000, Food spent 150.00 | (a) Only Food is over. (b) Only the overall budget is over | R10 | Medium |
| TC-BUD-026 | A warning disappears when its reason is gone | AC8 | + / − | ST | API | Budget 1000, expenses 700.00 and 100.00 (80%). Delete the 100.00; add it again and raise the budget to 1001 | Close to the limit; none; close to the limit; none (79.9%) | R10 | Medium |

## Accessibility

| ID | Title | Covers | Type | Technique | Level | Test data | Expected result | Risk | Priority |
|---|---|---|---|---|---|---|---|---|---|
| TC-BUD-027 | The budget page passes the automatic accessibility check | – (test plan, R12) | + | – | UI | Budgets in all four states, "Not included", an archived category, a month without a budget, the form with a validation message, the question about past months, the "Could not load the budget" message | No axe violations of the WCAG 2.1 AA rules. Every form field has a label | R12 | Low |

**Notes:**
- **Lowest level first.** The timeline, the question about past months, the percentage and the thresholds are rules in `Core` with many values as unit tests. The API and the page check a few values.
- **Fixed months.** Budgets of past months can be set through the API, so API tests use fixed months of 2026 and need no controlled clock or seeding endpoint. The current month matters only on the page; UI tests set the clock of the browser, as in `05-reports.md`.
- **The question about past months is only on the page** (TC-BUD-005). The API saves at once, so a direct request is not asked anything; TC-BUD-001 and 003 show that.
- **Removing** is stored as a change without an amount, not as a deleted row: otherwise the earlier amount would become valid again (timeline table, rows with "removed").
- **For implementation (TC-BUD-012):** one row per user, category and month needs a unique index that also covers the overall budget, where the category is null. EF Core adds a filter `IS NOT NULL` to such an index by default, which would allow two overall budgets; the filter must be removed. The request that loses the race saves again as a change, so the user never sees an error.
- **For implementation (TC-BUD-010):** SQL Server may refuse a second cascade path from the user to the budget (directly and through the category). Budgets are then deleted in the same transaction as the category.
- **Numbering:** TC-BUD-028 was added after the review (2026-12-18) and stays in the US-BUD-02 section. TC-BUD-029 to 037 were added at the start of ET14 (2026-12-21) for US-BUD-01/AC18 to AC21 and US-BUD-02/AC16 to AC20, TC-BUD-038 before the dashboard (ET19, 2026-12-27) for US-BUD-02/AC21, and TC-BUD-039 to 041 with it (2026-12-28) for US-BUD-01/AC22 to AC24.
- **Another month on the page:** where a UI test sets or removes the budget of a month that is not shown, it first goes to it with Previous or Next (US-BUD-01/AC21).
- **First and last month (TC-BUD-032):** only the clock of the browser is moved; no expense is created, so the server date does not matter.
- **TC-BUD-026:** 800.00 of 1001.00 is 79.92%, so it is just under the limit.
- **Cases of other areas:** TC-AUTH-027 (the `/budget` page) and TC-AUTH-028 (the new endpoints) grow automatically.
- **Planned expenses against the budget** are in US-PLN-03 and get their test cases with that story.
