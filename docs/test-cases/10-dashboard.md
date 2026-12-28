# Test Cases: Dashboard

**User stories:** `docs/user-stories/10-dashboard.md`
**Status:** Reviewed
**Related risks:** R1 (score 6), R2 (score 6), R3 (score 6), R7 (score 6), R13 (score 6), R14 (score 6), R15 (score 6), R8 (score 4), R10 (score 4), R11 (score 3), R12 (score 2)

Amounts are in KM unless another currency is written. "Budget" without a category means the overall budget. In the UI tests the browser clock is 17 December 2026, unless another date is written.

---

## US-DSH-01: See how the month is going

| ID | Title | Covers | Type | Technique | Level | Test data | Expected result | Risk | Priority |
|---|---|---|---|---|---|---|---|---|---|
| TC-DSH-001 | The dashboard is the start page | AC1, AC25 | + / − | EP | UI | Open `/`; then click the app name on the expense list, and on the dashboard of November 2026. Signed out: `/`; then the app name on the sign-in page opened at `/login`; then `/?month=2026-11`, and sign in | December 2026 each time. Signed out: the sign-in page both times, the second time with `/` as the return address; after signing in, the dashboard of November 2026 | R11 | Low |
| TC-DSH-002 | The daily amounts | AC3, AC4, AC5, AC6, AC7, AC8, AC9, AC22 | + / − | BVA, EP | Unit | The table of daily figures below | The columns "Daily average" and "A day left" | R1 | High |
| TC-DSH-027 | The days of a month | AC2, AC7, AC8, AC11 | + / − | BVA, EP | Unit | The table of daily figures below | The columns "Month passed" and "Days left" | R3 | High |
| TC-DSH-003 | The four cards of the current month | AC2, AC3, AC5 | + / − | – | UI | Budget 1700; expenses of 800.00 and 50.00 in December, 99.00 on 30 November | `KM 1,700.00`; `KM 850.00` with "50.0% of the budget used, 54.8% of the month passed"; `KM 850.00`; `KM 50.00`; "KM 56.66 a day left (15 days)", nothing about what is still to pay. The expense of November is not counted. Smoke test | R1 | High (Smoke) |
| TC-DSH-004 | Unpaid planned items lower the amount per day, not what remains | AC4, AC6, AC24 | + / − | EP | UI | Budget 1700, spent 850.00. Planned: 300.00 *planned*, 100.00 *paid* (one of the expenses), 70.00 *skipped*, EUR 40.00 *planned*. Then one more item of 600.00 is added | Remaining `KM 850.00`, "KM 36.66 a day left (15 days)", "After KM 300.00 still to pay": the *paid*, the *skipped* and the EUR item are not in it. Then remaining is the same, "KM 0.00 a day left (15 days)" and "After KM 900.00 still to pay" | R15 | High |
| TC-DSH-005 | A past and a future month | AC7, AC8 | + / − | EP | UI | Budget 1700 since November 2026; 900.00 spent in November; an unpaid planned item of 300.00 in November and in January. Open November, then January 2027 | November: spent `KM 900.00`, "52.9% of the budget used", remaining `KM 800.00`, daily average `KM 30.00`. January: budget and remaining `KM 1,700.00`, spent `KM 0.00`, "0.0% of the budget used", and "This month has not started yet." In both: no amount per day left, no "still to pay" on the card and nothing about the month that has passed | R3 | High |
| TC-DSH-006 | A month without an overall budget | AC9 | + / − | EP | UI | No overall budget, Food has a budget of 600, spent 850.00, an unpaid planned item of 300.00. Another user: a budget of 1700 only since January 2027 and an expense of 5.00 in December. The first user clicks "Set budget", sets 1700 and opens the dashboard again (control) | "No budget" on both cards, `KM 850.00`, `KM 50.00`, no percentage, no amount per day and no "still to pay" on the card; 600.00 is not shown as the budget of the month. Another user: "No budget" in December, `KM 1,700.00` in January. The link opens Budget of December 2026. Control: `KM 1,700.00`, remaining `KM 850.00`, "KM 36.66 a day left (15 days)", "After KM 300.00 still to pay" | R1 | High |
| TC-DSH-007 | Other currencies are not added | AC10 | + / − | EP | UI | Budget 1700; spent 850.00, EUR 15.00 and USD 7.00. Control: without the last two | The same amounts as in the control, and "Not included: EUR 15.00, USD 7.00". Control: no such line | R13 | High |
| TC-DSH-008 | Today is decided in Europe/Sarajevo, not in the zone of the device | AC11, AC12 | + / − | BVA | UI | Budget 1700 since November 2026, no expenses in December, KM 1.00 on 1 November. Browser clock 30 Nov 2026 22:59 UTC, then 23:30 UTC (1 December 00:30 in Sarajevo); the browser runs in the zone `America/New_York`, where both are 30 November | November 2026, "100.0% of the month passed", "(1 day)"; then December 2026, "3.2% of the month passed", "(31 days)" | R3 | High |
| TC-DSH-009 | The month in the address | AC13 | + / − | EP, BVA | UI | Next, reload, Back. Addresses `/?month=2026-13`, `abc`, `1999-12`, `2101-01`; `2000-01` and `2100-12` | The month stays after a reload, and Back returns to December. The four wrong values open December 2026 without an error; the last two open their month. In `2000-01` Previous is disabled, in `2100-12` Next | R3 | High |
| TC-DSH-010 | A slow month never mixes figures | AC14 | + / − | EG | UI | Budget 1700 since December and 2000 since January; the answers for January are held back (intercepted). A double click on Next, then release. Second run: Next, Back while January is still held back, then release | While waiting: December with its figures, marked busy. Then January 2027 with 2000.00, not February. Second run: December with 1700.00, also after the late answer | R8 | Medium |
| TC-DSH-011 | A dashboard that cannot be loaded | AC15 | + / − | EG | UI | Four runs: the request of the budget, the plan, the expenses or the categories answers with an error (intercepted); then it works again. Fifth run: December is shown and Next fails | "Could not load the dashboard. Try again.", no card and no section. After Try again: the dashboard, without the message. Fifth run: the message under "January 2027", and no figure of December | R8 | Medium |
| TC-DSH-012 | The same figures as on the Budget page | AC16, US-DSH-02/AC15 | + / − | – | UI | Budget 1700, Food 600; 480.00 in Food and 370.00 in Fuel (no budget). Then through the API: 480.00 becomes 580.00, 370.00 is deleted, the budget becomes 1800. Each time read both pages | Budget, spent, remaining and used are equal on both pages and equal to the written values: 1700.00, 850.00, 850.00, 50.0%; then 1800.00, 580.00, 1220.00, 32.2%. Food: 600.00, 480.00, 120.00, 80.0%, "Close to the limit: 80% or more is used."; then 600.00, 580.00, 20.00, 96.6% and the same warning | R1 | High |
| TC-DSH-013 | Only the user's own data | AC17 | + / − | – | UI | Users A and B, each with a budget, a planned item and expenses in December | A sees only A's amounts and names | R2 | High |
| TC-DSH-014 | Links to a new expense and to the budget | AC18 | + / − | – | UI | Dashboard of November 2026: "Add expense"; back; "Edit budget". Then a user without data: "Set budget" of the empty November | The empty form of a new expense; the Budget page of November 2026, not of December, both times | R14 | High |
| TC-DSH-015 | The warning of the month | AC6, AC19, AC23 | + / − | BVA | UI | Budget 1000.00; spent 799.99, 800.00, 1000.00, 1000.01. Then budget 1700 and spent 1850.00 | No warning; "Close to the limit: 80% or more is used."; "The budget is used up."; "Over the budget." with "Over by KM 0.01", "100.0% of the budget used" and "KM 0.00 a day left (15 days)". Then "Over by KM 150.00" and "108.8% of the budget used" | R10 | Medium |
| TC-DSH-016 | An empty month | AC20, AC22 | + / − | EP | UI | A new user. Controls, each for a new user: only an overall budget of 1700; only a budget of a category; only an expense of EUR 5.00; only a planned item; only a *skipped* item | "Nothing here yet for December 2026." with "Set budget" and "Add expense", no cards. Controls: the cards are shown and the message is not. With the budget of 1700: spent `KM 0.00`, "0.0% of the budget used, 54.8% of the month passed", daily average `KM 0.00`, remaining `KM 1,700.00` | R8 | Medium |

**The daily figures of TC-DSH-002 and TC-DSH-027** ("–" = the figure is not shown):

| # | Month | Today | Budget | Spent | Still to pay | Month passed | Daily average | Days left | A day left |
|---|---|---|---|---|---|---|---|---|---|
| 1 | Dec 2026 | 17 Dec 2026 | 1700 | 850.00 | 300.00 | 54.8% | 50.00 | 15 | 36.66 |
| 2 | Dec 2026 | 17 Dec 2026 | 1700 | 850.00 | 0 | 54.8% | 50.00 | 15 | 56.66 |
| 3 | Dec 2026 | 1 Dec 2026 | 1700 | 100.00 | 0 | 3.2% | 100.00 | 31 | 51.61 |
| 4 | Dec 2026 | 31 Dec 2026 | 1700 | 1600.00 | 0 | 100.0% | 51.61 | 1 | 100.00 |
| 5 | Dec 2026 | 17 Dec 2026 | 1700 | 1700.00 | 0 | 54.8% | 100.00 | 15 | 0.00 |
| 6 | Dec 2026 | 17 Dec 2026 | 1700 | 1850.00 | 0 | 54.8% | 108.82 | 15 | 0.00 |
| 7 | Dec 2026 | 17 Dec 2026 | 1700 | 1500.00 | 300.00 | 54.8% | 88.24 | 15 | 0.00 |
| 8 | Dec 2026 | 17 Dec 2026 | 1700 | 1400.00 | 300.00 | 54.8% | 82.35 | 15 | 0.00 |
| 9 | Dec 2026 | 17 Dec 2026 | 1700 | 0 | 0 | 54.8% | 0.00 | 15 | 113.33 |
| 10 | Dec 2026 | 17 Dec 2026 | 0.10 | 0 | 0 | 54.8% | 0.00 | 15 | 0.00 |
| 11 | Feb 2028 (leap year) | 28 Feb 2028 | 1000 | 280.00 | 0 | 96.5% | 10.00 | 2 | 360.00 |
| 12 | Feb 2027 | 28 Feb 2027 | 1000 | 280.00 | 0 | 100.0% | 10.00 | 1 | 720.00 |
| 13 | Nov 2026 | 1 Dec 2026 | 1700 | 900.00 | 300.00 | – | 30.00 | – | – |
| 14 | Jan 2027 | 31 Dec 2026 | 1700 | 0 | 300.00 | – | – | – | – |
| 15 | Dec 2026 | 17 Dec 2026 | none | 850.00 | 300.00 | 54.8% | 50.00 | 15 | – |
| 16 | Nov 2026 | 17 Dec 2026 | 1700 | 0.15 | 0 | – | 0.01 | – | – |
| 17 | Feb 2028 (leap year) | 1 Mar 2028 | 1000 | 290.00 | 0 | – | 10.00 | – | – |
| 18 | Dec 2025 | 17 Dec 2026 | 1700 | 310.00 | 0 | – | 10.00 | – | – |

Row 11 checks that a percentage is cut (28 / 29 is 96.55%), and row 16 that an average is rounded half up (0.15 / 30 is 0.005; rounding to the even digit would give 0.00). Rows 7 and 8 are the two sides of "more to pay than what remains" and "exactly as much". In row 15 the page shows neither the share of the month nor the days (AC9); the rule still knows them. Row 17 checks that a past month is divided by its own number of days (29, not 28, 30 or 31), and row 18 that the same month of another year is past, not current.

---

## US-DSH-02: See where the money goes

| ID | Title | Covers | Type | Technique | Level | Test data | Expected result | Risk | Priority |
|---|---|---|---|---|---|---|---|---|---|
| TC-DSH-017 | Budgets of categories with their bars and states | AC1, AC2, AC3 | + / − | BVA | UI | Budgets: Food 600 (480.00 spent), Fuel 100 (79.99), Bills 100 (100.00), Entertainment 200 (245.00), Travel 100 (nothing) | Food "KM 480.00 of KM 600.00", "80.0% used", "KM 120.00 left" and the warning for 80%. Fuel "79.9% used", no warning. Bills "The budget is used up." Entertainment "122.5% used", "Over by KM 45.00", "Over the budget." Travel "0.0% used". The bars are filled to 80, 79.9, 100, 100 and 0 percent | R10 | Medium |
| TC-DSH-018 | Which categories are in the list of budgets, and what an archived one shows | AC4, AC5, AC13, US-DSH-03/AC6 | + / − | EP | UI | Budgets for Travel (archived) and Food, KM 20.00 spent in each; KM 50.00 in Fuel without a budget, then Fuel archived too. Another user: only an overall budget | Food, then Travel marked "Archived"; no Fuel. The split has all three, Fuel and Travel marked "Archived". The latest expenses name all three categories. Another user: "No category budgets for this month." | R7 | High |
| TC-DSH-019 | How the spending is split | AC6, AC7, AC8, AC9, AC10 | + / − | BVA, EP | Unit | The table of the split below | As in the table | R1 | High |
| TC-DSH-020 | The split on the page | AC6, AC7, AC9, AC11 | + / − | BVA | UI | Row 3 of the table below, two categories in the same color. Then a user with row 5. Then users with only one expense: KM 0.01, 0.50, 0.99 | The bar has six parts in the order of the text under it, with a gap between them, and the texts of the table. Row 5: the part of `<0.1%` is visible. One expense: `100.0%`, and its part fills the whole bar | R1 | High |
| TC-DSH-026 | The split and the bars are in KM only | AC12, AC14, AC16 | + / − | EP | UI | KM 10.00 in Food and EUR 1000.00 in Travel, which has a budget of 100. Then a user with only EUR 15.00. Then a user with a budget and no expenses | The split: only Food, `KM 10.00` and `100.0%`; Travel is not in it. The bar of Travel is empty, "KM 0.00 of KM 100.00", "0.0% used". The other two: "No spending in KM this month." and no split | R13 | High |
| TC-DSH-028 | The bars and the split count only their month | AC17 | + / − | BVA | UI | Food and Fuel have a budget of 100 since November 2026. KM 20.00 in Fuel on 30 Nov 2026 23:59, KM 10.00 in Food on 1 Dec 2026 00:00 (local time). Open December, then November | December: the split is Food `KM 10.00`, `100.0%`; the bar of Food has KM 10.00 and the one of Fuel KM 0.00. November: the split is Fuel `KM 20.00`, `100.0%`; Fuel has KM 20.00 and Food KM 0.00 | R3 | High |

**The split of TC-DSH-019:**

| # | Spent by category | Result |
|---|---|---|
| 1 | Food 10.00, Bills 10.00, Fuel 10.00 | Bills 33.3%, Food 33.3%, Fuel 33.3% (same amounts: by name) |
| 2 | Food 400.00, Housing 300.00, Bills 150.00, Fuel 100.00, Health 50.00 | The five, 40.0%, 30.0%, 15.0%, 10.0%, 5.0%; no "All others" |
| 3 | Food 400.00, Housing 300.00, Bills 150.00, Fuel 100.00, Other 30.00, Health 15.00, Travel 5.00 | Food 40.0%, Housing 30.0%, Bills 15.0%, Fuel 10.0%, Other 3.0%, "All others (2)" 20.00 and 2.0% |
| 4 | As row 2, and Travel 50.00 | Six categories: Food, Housing, Bills, Fuel, Health, "All others (1)" 50.00. Health is before Travel by name; shares 38.1%, 28.6%, 14.3%, 9.5%, 4.8%, 4.8% |
| 5 | Food 1000.00, Fuel 0.01 | Food 100.0%, Fuel `<0.1%` |
| 6 | Other 10.00, Travel 10.00 | Travel 50.0%, Other 50.0% (same amounts: "Other" last) |
| 7 | Nothing | An empty split |
| 8 | Food 599.20, Housing, Bills, Fuel and Health 100.00 each, Clothing 0.40, Travel 0.40 | "All others (2)" 0.80 and 0.1%: the share comes from the sum, although each of the two alone is `<0.1%` |
| 9 | Five categories of 1.00 and one with a budget but without spending | The five, 20.0% each; no "All others" |
| 10 | Food and Bills have a budget but no spending | An empty split |

---

## US-DSH-03: See what is still to pay and the latest expenses

| ID | Title | Covers | Type | Technique | Level | Test data | Expected result | Risk | Priority |
|---|---|---|---|---|---|---|---|---|---|
| TC-DSH-021 | What is still to pay | AC1, AC2, AC4 | + / − | BVA, EP | UI | A plan of six items to pay, one *paid* and one *skipped*. Of the six, the second is "Insurance", 20 December, EUR 40.00, and "Haircut", KM 25.00, has no date. Then the first is skipped; then the others too | Six: the first five in the order of the plan and "Showing 5 of 6"; not "Haircut" (items without a date are last), and neither the *paid* nor the *skipped* one. The second row is "Insurance", `2026-12-20`, `EUR 40.00`, with Pay. Five: all, without that line, the last one "Haircut", `KM 25.00`, without a date. None: "Nothing left to pay." The link opens the plan of the month | R15 | High |
| TC-DSH-022 | Paying from the dashboard | AC3, AC5, AC9 | + / − | ST | UI | KM 850.00 spent in December. Unpaid items: 300.00 in November 2026, 50.00 in December, 122.54 in January 2027. Control first: Pay, then Cancel. Then pay each from the dashboard of its month, without changing the form (17 December), and open the three dashboards again | Control: the plan of the month of the item; the item is still listed on the dashboard and spent is `KM 850.00`. Each payment: the form has the values of the item, and after saving the plan of the month of the item opens. Then no item is listed in any of the three months; spent in December is `KM 1,322.54`, in November and January `KM 0.00` | R15 | High |
| TC-DSH-023 | The latest expenses of the month | AC6, AC7, AC8 | + / − | BVA | UI | Seven expenses in December, two of them with the same date. The newest is of 16 December 14:05, merchant "Bingo", description "Weekly", Food, EUR 15.00. One more on 30 November 23:59 and one on 1 December 00:00 (one of the seven). Then one of the six is deleted. Then the dashboard of October, which has only a budget; there are expenses on 30 September 23:59 and 1 November 00:00 | The six newest, newest first, of the same date the later added one above; not the one of 1 December 00:00 and not the one of November. The first row is `2026-12-16 14:05`, "Bingo", "Weekly", Food, `EUR 15.00`. The date opens that expense; "All expenses" opens the list. After the deletion all six that are left are shown, also the one of 1 December 00:00. October: "No expenses in October 2026." | R8 | Medium |

---

## Accessibility and small screens

| ID | Title | Covers | Type | Technique | Level | Test data | Expected result | Risk | Priority |
|---|---|---|---|---|---|---|---|---|---|
| TC-DSH-024 | The dashboard passes the automatic accessibility check | – (test plan, R12) | + | – | UI | The full dashboard with every state of a budget, an empty month, a month without a budget, the message that it could not be loaded | No axe violations of the WCAG 2.1 AA rules | R12 | Low |
| TC-DSH-025 | The dashboard on a phone and with the keyboard | US-DSH-01/AC21 | + / − | EG | UI | The full dashboard at 390×844, amounts of 999,999.99 and a category name of 30 characters, the longest one, and an expense with a merchant of 44 characters and a long description. Then, on a wide screen, only the keyboard: Next, then Pay. Then `/?month=2000-02` and Previous, and `/?month=2100-11` and Next | Nothing is wider than the screen, the names of the columns ("Merchant") are not broken, and every card, link and button can be reached. The focus stays on Next after the month has loaded, and Pay opens the form. In January 2000 the focus is on Next, in December 2100 on Previous | R12 | Low |

**Notes:**
- **Lowest level first.** The daily amounts (TC-DSH-002), the days of a month (TC-DSH-027) and the split (TC-DSH-019) are rules of `Core` and are tested there with many values. The UI tests check a few of them, to prove that the page uses the rules with the right data.
- **Independent oracle.** All expected amounts, shares and texts are calculated by hand from the ACs and written in the tests as literals. TC-DSH-012 compares two pages, but also with written values, so the same mistake on both pages is found.
- **For implementation:** the clock of the browser decides which month is current on the dashboard; the API has its own, real clock, for which December 2026 becomes a past month. So the page must not take "past" or "current" from the answer of the plan, and the tests must not change or add an item of December 2026 through the API, which refuses it for a past month. Planned items are put in with the seeding endpoint (as in `07-planned-expenses.md`), and more to pay means one more item, not a changed one (TC-DSH-004). Paying and skipping are allowed in every month.
- **Smoke:** TC-DSH-003 is in the smoke set (test plan, section 5.1). The dashboard is the first page after sign-in, and it needs the budget, the plan, the categories and the expenses to work together.
- **Numbering:** TC-DSH-026 to TC-DSH-028 were added in the reviews (2026-12-27) and stay in the section of their story. TC-DSH-025 covers US-DSH-01/AC21, but it is in the section for accessibility, because it also checks the screen of a phone.
- **Existing test cases that change:** TC-AUTH-001 and TC-AUTH-014 now end on the dashboard. TC-AUTH-023 keeps its rule, but the start page is `/`. TC-AUTH-027 (`/` no longer leads to `/expenses`) covers the new page automatically.
- **No API test cases:** the dashboard adds no endpoint. The budget, the plan and the expense list have their own, including two users (TC-AUTH-030).
