# Test Cases: Planned Expenses

**User stories:** `docs/user-stories/07-planned-expenses.md`
**Status:** Reviewed
**Related risks:** R1 (score 6), R2 (score 6), R3 (score 6), R7 (score 6), R13 (score 6), R14 (score 6), R15 (score 6), R19 (score 6), R6 (score 4), R8 (score 4), R10 (score 4), R17 (score 4), R20 (score 4), R18 (score 3), R12 (score 2)

**Months used below.** The server decides whether a month is future, current or past, by its own clock. The clock of the browser does not change that.

| Name | Month | Why |
|---|---|---|
| **Future** | December 2090 and January 2091, or the month that is written | Always in the future for the server |
| **Current** | The month of today in `Europe/Sarajevo` | The API and UI tests use the real clock |
| **Past** | November 2025 | Always in the past. Its items are made with the seeding endpoint, because the API does not add items to a past month |
| **Fixed clock** | The dates that are written | Integration tests with `FakeTimeProvider` |

**"Kasko"** is the item "Kasko insurance", KM 122.54, category Bills. Amounts are in KM unless another currency is written. Accounts and cards are the ones from `02-accounts.md`: `UC` (bank, KM) with card `4821`, `IN` (bank, KM) with card `1234`, and the online account `AirCash - KM`.

---

## US-PLN-01: Plan an expense

| ID | Title | Covers | Type | Technique | Level | Test data | Expected result | Risk | Priority |
|---|---|---|---|---|---|---|---|---|---|
| TC-PLN-001 | A planned item is saved in the month shown, and only there | AC1, AC5, AC14 | + / − | – | API, UI, DB | December 2090: Kasko with the date 25 December and the note "Mobile banking", Card, `UC`, `4821`. Read November, December and January. UI: go to the month with Next, with the browser clock in November 2090, and add the item there | 201; state *planned*; every value as entered, exactly 122.54 in the database. A date in the future is accepted. November and January have no items, and there is no new expense. UI: the page stays on December 2090 and shows the item | R15 | High |
| TC-PLN-002 | Required and optional fields | AC2, AC3, AC5 | + / − | EP | API, UI | A request with only month, description, amount, currency and category (control); then without the description, with a description of spaces, without the amount, without the category, without the currency. UI: open the form; save it empty | Control: 201, the other fields are empty. UI: the currency is KM and there is no payment method. "Description is required." (twice), "Amount is required.", "Category is required.", "Currency is required." API: 400 and no row | R6 | Medium |
| TC-PLN-003 | The expected date is in the planned month | AC4 | + / − | BVA | Unit, API, UI | December 2090: 30 Nov, 1 Dec, 31 Dec, 1 Jan 2091. February 2092: 29 Feb, 1 Mar. UI: 1 Jan 2091, then 31 Dec | 1 Dec, 31 Dec and 29 Feb are accepted. The others: "The date must be in the planned month." and nothing is saved | R3 | High |
| TC-PLN-004 | The amount follows the rules of an expense amount | AC5 | + / − | BVA, EP | API, UI | API: `0`, `0.01`, `999999.99`, `1000000.00`, `10.555`. Form: `122,54`, `122.54`, `1,000`, `abc` | `0.01`, `999999.99` and both 122.54 are saved exactly. `0`: "Amount must be greater than 0." `1000000.00`: "Amount can be at most 999,999.99." `10.555` and `1,000`: "Amount can have at most 2 decimals." `abc`: "Amount is not a valid number." | R19 | High |
| TC-PLN-005 | Maximum length of the description and the note | AC5 | + / − | BVA | API | Description of 100 and 101 characters; note of 1000 and 1001 | 100 and 1000: 201. "Description can have at most 100 characters." / "Note can have at most 1000 characters." | R6 | Medium |
| TC-PLN-006 | Payment method, account and card | AC5, AC11 | + / − | DT | API, UI | The payment table below. UI: open the form; choose Card, `UC` and `4821`; clear the payment method | As in the table. UI: account and card are disabled until a payment method is chosen; after clearing it they are empty and disabled | R20 | Medium |
| TC-PLN-007 | A new item cannot use an archived category, account or card | AC5 | + / − | DT | API, UI | Archived category Travel, archived account `IN`, archived card `4821` on the active `UC`. Control: active ones | "This category is archived.", "This account is archived.", "This card is archived."; 400 and no row. The form does not offer them. Control: 201 | R7 | High |
| TC-PLN-008 | Items in different currencies and from different accounts | AC6 | + / − | EP | API, DB | One month: 100.00 KM from `UC`, 15.00 EUR from `UC`, 20.00 USD from `AirCash - KM`, 30.00 CAD without an account; `GBP` | Four items, each with its own currency and amount. `GBP`: 400 "Currency is not supported." | R13 | High |
| TC-PLN-009 | A double click on Save plans one item | AC7 | + / − | EG | UI, API | Double click on Save for Kasko; read the month through the API | One request and one item | R17 | Medium |
| TC-PLN-010 | Items of another user | AC8 | + / − | DT | API, DB | A and B each have an item in the same month. A reads the month; then read one item, skip, undo skip, change, pay and delete, in this order, with the ID of A's item (control) and of B's item. A adds an item with B's category, account and card | A sees only A's item, and the sums have only its amount. A's item: success. B's item: 404 for each operation, unchanged in the database, no expense. B's category, account and card: 400 "Category is not valid.", "Account is not valid.", "Card is not valid." | R2 | High |
| TC-PLN-011 | A category, account or card used by the plan cannot be deleted | AC9, AC10 | + / − | DT, ST | API, UI | The delete table below. Then: change the category of the item from `Hobby` to Bills and delete `Hobby`; the same for an account and a card. UI: delete `Hobby` while the item uses it | As in the table. After the change: 204. UI: the message of AC9 on the page of the category, and Archive is offered | R7 | High |
| TC-PLN-012 | Deleting a category while an item starts to use it | AC9 | + / − | EG | Integration, DB | At the same moment: delete the unused category `Hobby`, and add an item with it. The same for an account | Either the item exists and the delete is 409, or the category is gone and the item gets 400. Never 500, never an item without its category | R7 | High |
| TC-PLN-013 | A month or a date that is not valid | AC12, AC13 | + / − | EP, BVA | Unit, API | Month, for reading, adding, copying and Delete all: none, `2090-13`, `2090-1`, `abc`, `1999-12`, `2101-01`. Expected date: `2090-02-29`, `2090-12-25T10:00`, `abc`. Control: reading `2000-01` and `2100-12`; the date `2092-02-29` in February 2092 | 400 "Month is required.", "Month is not valid." or "Date is not valid.", never 500. Control: success | R6 | Medium |

**Payment table (TC-PLN-006).** The complete table is in `04-expenses.md` (TC-EXP-031); here one row for each outcome, and the rows without a payment method.

| Payment method | Account | Card | Result |
|---|---|---|---|
| None | None | None | Saved |
| None | `UC` | None | "An account or a card needs a payment method." |
| None | None | `4821` | "An account or a card needs a payment method." |
| Card | None | `4821` | Saved with the account `UC` |
| Card | `UC` | `1234` (of `IN`) | "The card does not belong to the selected account." |
| Cash | `UC` | None | "A cash expense cannot have an account or a card." |
| Bank transfer | `AirCash - KM` | None | "A bank transfer must be from a bank account and cannot have a card." |

**Delete table (TC-PLN-011).** The same three rows for a category, an account and a card. The first two answers are 409.

| Used by | Answer for a category |
|---|---|
| A planned item only: *planned* (future), *skipped* (current), *planned* (past), and *paid* when its expense uses another category | "This category is used by planned expenses. Change them first, or archive it instead." |
| A planned item and an expense | "This category has expenses. Archive it instead." |
| Nothing | 204 |

## US-PLN-02: Pay or skip a planned expense

| ID | Title | Covers | Type | Technique | Level | Test data | Expected result | Risk | Priority |
|---|---|---|---|---|---|---|---|---|---|
| TC-PLN-014 | Paying makes one linked expense | AC1, AC2, AC21, AC22 | + / − | ST | API, UI, DB | Current month: Kasko with the note "Mobile banking", Card, `UC`, `4821`. UI: click Pay, look at the form, change the amount to `124.10`, save. API and UI: pay another item with the date of yesterday. One more item that is not paid. UI: also pay an item of December 2090 | The form has all values of the item, no merchant, and the date is today. One expense of exactly 124.10; the item is *paid* and linked to it, its planned amount is still 122.54. The item that is not paid is still *planned*. The date of yesterday is accepted. UI: after saving, the plan of the month of the item opens, the current month and then December 2090 | R15 | High |
| TC-PLN-015 | A payment that is not finished changes nothing | AC3, AC20, AC22 | + / − | ST, EG | API, UI, DB | UI: click Pay, then Cancel, for an item of the current month and one of December 2090. API: pay with the amount `0`. An item of December 2090: pay it with the date of the day after tomorrow (not tomorrow, so the test cannot fail around midnight, as in TC-EXP-010), in the API and in the form; then with the date of today (control) | Cancel: *planned*, no expense, and the plan of the month of the item opens. A refused save leaves the form open. API: 400 "Amount must be greater than 0.". The day after tomorrow: "Date cannot be in the future." (API 400), *planned*, no expense. Control: 201 and *paid* | R15 | High |
| TC-PLN-016 | State transitions of an item | AC4, AC5, AC6, AC7, AC16 | + / − | ST | API, UI, DB | The state table below, in the current month and in the past month. UI: Skip, Undo skip, Pay | As in the table. The number of expenses changes only with a successful payment. UI: a *skipped* item stays in the list and has Undo skip and no Pay; a *paid* item has neither Pay, Skip nor Undo skip | R15 | High |
| TC-PLN-017 | Paying an item of another month | AC8, AC9 | + / − | BVA | Integration, API | Clock 2 Dec 2026: items of November 2026 and January 2027; pay both, skip another one of November. API: the same with a past and a future item and the real clock | The expenses have the date 2 Dec 2026 and are in December in the reports. The items stay in the plans of November and January, *paid*. The other item is *skipped*. The plan of December has no items | R14 | High |
| TC-PLN-018 | Deleting the expense returns the item to planned | AC10 | + / − | ST | API, UI, DB | A paid item in the current month and one in the past month; delete their expenses. UI: Cancel first, then confirm. Control: delete an expense without a plan | The question names the item and its month: "Delete this expense? Kasko insurance in the plan of November 2025 will be planned again." Cancel: still *paid*. Confirm: the expense is gone, the item is *planned* without a link and can be paid again. Control: "Delete this expense? This cannot be undone." and no item changes | R15 | High |
| TC-PLN-019 | A change of the expense keeps the link | AC11 | + / − | ST | API | Kasko paid 124.10. Change the expense: the amount to 130.00, the category to Fuel, the date to the month before, the currency to EUR | After each change the item is *paid* with the same link, in its month. The paid amount is KM 130.00 (difference `+7.46`), at the end EUR 130.00 without a difference; the planned amount 122.54 and the category Bills of the item never change | R15 | High |
| TC-PLN-020 | An item is paid once | AC12, AC17 | + / − | EG | UI, Integration, DB | UI: the pay form in two tabs, save in both. Integration, at the same moment: two payments; then for another item a payment and a skip | One expense. The second tab: "This item is already paid." Two payments: 201 and 409. Payment and skip: one succeeds, the other is 409 with "This item is already paid." or "This item is skipped."; never *skipped* with an expense, never 500 | R17 | Medium |
| TC-PLN-021 | Paying when the category, account or card is archived | AC13, AC14 | + / − | DT | UI, API | Three users, each with one item: Travel, Card, `UC`, `4821`. Archive only Travel (first), only `UC` (second), only `4821` (third). UI: click Pay. API: pay with the archived values. Control: an item with active values | First: no category, "This category is archived. Choose another one."; saving without one gives "Category is required."; with Bills it is saved. Second: account and card are empty, "This account is archived. Choose another one or leave it empty."; saved without them. Third: `UC` stays, the card is empty, "This card is archived. Choose another one or leave it empty." API: 400 with the messages of US-EXP-01/AC23, the item stays *planned*. Control: no message | R20 | Medium |
| TC-PLN-022 | The payment method of the pay form | AC1, AC15 | + / − | EP | UI | An item without a payment method; an item with Cash; an item with Bank transfer and `UC` | Card without an account and a card; Cash; Bank transfer with `UC` | R20 | Medium |
| TC-PLN-023 | Paying or skipping an item that was deleted | AC18 | + / − | EG | UI, API | Tab 1: the plan and the pay form of an item. Tab 2: delete the item. Tab 1: save the payment. The same with Skip and Undo skip. Control: an item that exists | "This planned item no longer exists." and the item is gone from the list; after saving the payment the message goes on: "No expense was saved." API: 404, no expense. Control: success | R18 | Low |
| TC-PLN-024 | The expense shows the planned item it paid | AC19 | + / − | – | API, UI | The expense of Kasko in December 2090, paid today. Control: an expense without a plan | "Planned: Kasko insurance (December 2090)"; the link opens December 2090. Control: no such text | R15 | High |
| TC-PLN-062 | An action on an out-of-date list is refused and explained | AC23 | + / − | EG | UI | Three items of the current month: A and C *planned*, B *skipped*. With the plan open, pay them through the API (B after Undo skip); then Skip A, Undo skip B and delete C. Delete all in December 2090, with the answer 409 intercepted. Control: Skip an item that did not change | "This item is already paid." for A and B; "A paid item of the current month cannot be deleted." for C; "All items can be deleted only in a future month." for Delete all. After each, the plan shows the new state and nothing else changed. Control: *skipped*, no message | R18 | Low |
| TC-PLN-064 | An action that fails after I left its month | AC24 | + / − | EG | UI | "gym" in December 2090, "rent" in January 2091. From December, Next; Skip "rent", the answer is held back; Back; the answer is 409 "This item is already paid." The same with Delete | Before the answer: December 2090 without a message. After it: "The plan of January 2091 was not changed. This item is already paid.", and December still shows "gym", with its buttons enabled | R14 | High |

**State table (TC-PLN-016).** The result is the new state, or the answer when nothing changes.

| State | Pay | Skip | Undo skip | Delete the linked expense |
|---|---|---|---|---|
| *planned* | *paid* (201) | *skipped* (204) | 204, *planned* | – |
| *skipped* | 409 "This item is skipped." | 204, *skipped* | *planned* (204) | – |
| *paid* | 409 "This item is already paid." | 409 "This item is already paid." | 409 "This item is already paid." | *planned* (204) |

## US-PLN-03: Compare the plan with what I paid

| ID | Title | Covers | Type | Technique | Level | Test data | Expected result | Risk | Priority |
|---|---|---|---|---|---|---|---|---|---|
| TC-PLN-025 | Difference between planned and paid | AC1, AC10 | + / − | BVA | Unit, UI | Planned 122.54; paid 124.10, 122.55, 122.54, 122.53, 120.98. Planned 1000.00, paid 2234.50. UI: 124.10, 120.98 and 122.54; an item that is not paid | `+1.56`, `+0.01`, `0.00`, `-0.01`, `-1.56`, `+1,234.50`. UI: planned `KM 122.54`, paid `KM 124.10`, `+1.56`; an item that is not paid has no paid amount and no difference | R1 | High |
| TC-PLN-026 | Planned, paid and still to pay | AC2 | + / − | EP | Unit, API, UI | 122.54 (paid 124.10), 300.00 (*planned*), 50.00 (*skipped*). Then undo the skip; then pay the 300.00 with 300.00 | Planned 422.54, paid 124.10, still to pay 300.00 (not 298.44). Then 472.54, 124.10, 350.00. Then 472.54, 424.10, 50.00 | R1 | High |
| TC-PLN-027 | Sums are per currency | AC3, AC4 | + / − | EP | Unit, API, UI | KM 100.00 (paid KM 90.00); EUR 50.00 (*planned*); EUR 300.00 (paid KM 590.00) | Planned KM 100.00 and EUR 350.00; paid KM 680.00; still to pay EUR 50.00. The third item shows `EUR 300.00` and `KM 590.00` and no difference. No sum mixes KM and EUR | R13 | High |
| TC-PLN-028 | Planned money is not counted as spent | AC5 | + / − | EP | API | Current month: an overall budget of 1000 and a Bills budget of 500; in Bills 300.00 (*planned*), 50.00 (*skipped*), 122.54 (paid 124.10 today); an item of the past month in Bills, 20.00, paid today. Read the report and the budget before and after the payments | Before: 0.00. After: 144.10 in total and in Bills, 2 expenses; the budget has 144.10 spent. The report of the past month has 0.00 | R15 | High |
| TC-PLN-029 | Warning when the plan is over the budget | AC6, AC7 | + / − | BVA | Unit, API, UI | Budget 1700.00; planned items of 1699.99, 1700.00, 1700.01. Items of 1000.00 (*paid* 900.00), 850.00 (*planned*) and 500.00 (*skipped*). A month without a budget with 1850.00. A month whose budget was removed, with 1850.00 | None, none, a warning. Second set: "Planned KM 1,850.00, budget KM 1,700.00." The last two: none | R10 | Medium |
| TC-PLN-030 | Each budget is compared on its own | AC6, AC11 | + / − | DT | API, UI | Planned Food 400.00 in KM, with the budgets: (a) overall 1700, Food 300; (b) overall 300, Food 500; (c) overall 300, Food 300; (d) overall 1700, Food 500. (a) again with Food archived | (a) only "Food: planned KM 400.00, budget KM 300.00." (b) only "Planned KM 400.00, budget KM 300.00." (c) both. (d) none. Archived: the same as (a) | R10 | Medium |
| TC-PLN-031 | Other currencies are not compared with the budget | AC12 | + / − | EP | API, UI | Budget 1000; planned KM 900.00, EUR 200.00, EUR 100.00 and USD 20.00 (*skipped*). Only a Food budget and EUR 50.00 in Food. Controls: the first items without a budget; only a Food budget and EUR 50.00 in Fuel; a month with KM only | No warning; "Not compared with the budget: EUR 300.00". Food: "Not compared with the budget: EUR 50.00". Controls: no such text | R13 | High |
| TC-PLN-032 | A plan that cannot be loaded, and a month without items | AC8, AC9 | + / − | EG | Unit, UI | The request of the plan answers with an error (intercepted); then it works again. Control: a month without items | "Could not load the plan. Try again." and a Try again button, not "Nothing planned for this month." After Try again, the items are shown. Control: "Nothing planned for this month." and no error | R8 | Medium |
| TC-PLN-033 | The page opens the current month and moves by one | AC13 | + / − | BVA | UI | Browser in the time zone UTC, with the clock at 30 Nov 2090 23:30 UTC (1 Dec 00:30 in Sarajevo); one item in each of November and December 2090 and January 2091. Open the page; Next; Previous twice | December 2090, January 2091, December, November; each shows only its own item | R3 | High |
| TC-PLN-034 | Previous and Next stop at the first and the last month | AC14 | + / − | BVA | UI | Browser clock 15 Jan 2000, then 15 Dec 2100. Control: 15 Dec 2090 | January 2000: Previous is disabled, Next is enabled. December 2100: Next is disabled, Previous is enabled. Control: both enabled | R3 | High |
| TC-PLN-035 | A slow month answer moves one month only | AC15 | + / − | EG | UI | Browser clock in October 2090; one item with its own name in each of October, November and December. The answer for November is held back with `Page.RouteAsync`; click Next twice; release it. Control: Next with no delay | While held: the items of October are not shown under another month. After release: November with its item, not December, and one request was sent. Control: December with its item | R8 | Medium |
| TC-PLN-036 | Order of the items | AC16 | + / − | EP | API, UI | Added in this order: "A" without a date, "B" 25 Dec, "C" 5 Dec, "D" 25 Dec, "E" without a date. Then pay "C" and skip "B" | C, B, D, A, E; the order does not change with the state | R8 | Medium |
| TC-PLN-037 | The state of an item is written as text | AC17 | + / − | EP | UI | A *planned*, a *paid* and a *skipped* item in the current month; then undo the skip | "Planned", "Paid" and "Skipped" are in the accessibility tree, each next to its item. After the undo, the last one is "Planned" and "Skipped" is gone | R12 | Low |
| TC-PLN-063 | The month of the plan is in the address | AC18 | + / − | BVA, EP | UI | `?month=2090-12` with an item: open, reload, Next, then Back. `2000-01`, `2100-12`. Invalid: `1999-12`, `2101-01`, `2026-13`, `abc`, empty | December 2090 with its item, also after reload and Back. `2000-01` and `2100-12` open. Each invalid value: the current month and no error | R6 | Medium |

## US-PLN-04: Copy a month to the next one

| ID | Title | Covers | Type | Technique | Level | Test data | Expected result | Risk | Priority |
|---|---|---|---|---|---|---|---|---|---|
| TC-PLN-038 | Only the chosen items are copied, as they were planned | AC1, AC3, AC6, AC20 | + / − | ST | API, UI, DB | December 2090: rent 600.00 with all fields and the date 5 Dec (*planned*); Kasko without a date, paid 124.10; gym 50.00 (*skipped*); gift 80.00. Copy rent, Kasko and gym | 201. January 2091 has three *planned* items without a link, with 600.00, 122.54 (not 124.10) and 50.00; the other fields are the same, rent has the date 5 Jan and Kasko has no date. The gift is not copied. December is unchanged; there is no new expense. UI: the plan of January 2091 opens. The button is "Copy to January 2091" | R14 | High |
| TC-PLN-039 | The expected date moves by one month | AC4, AC5 | + / − | BVA | Unit, API | The date table below. API: 31 January 2092 and 25 December 2090 | As in the table | R14 | High |
| TC-PLN-040 | Nothing is chosen in advance | AC2, AC14 | + / − | EP | UI, API | December 2090 with three items: open the copy; choose one; clear it; Select all; copy. API: no list of items, and an empty list | Opened: nothing is chosen and Copy is disabled. One: enabled. Cleared: disabled. Select all: three items are copied. API: 400 "Choose at least one item.", nothing is copied. Each item is written as "description · KM amount · state" | R14 | High |
| TC-PLN-041 | A month that has a plan is not changed | AC7, AC17 | + / − | ST | API, UI | January 2091 has one item: *planned*, then *skipped*, then *paid* (after Undo skip); copy December each time. UI: Cancel; then again and Edit existing. Control: the only item of January is deleted, then copy | 409 "January 2091 already has a plan." each time; both months are unchanged. UI: Edit existing, Delete all and copy, and Cancel are offered. Cancel stays on December; Edit existing opens January. Control: 201 | R14 | High |
| TC-PLN-042 | Delete all and copy replaces the plan | AC8 | + / − | ST | API, UI, DB | December 2090 with 3 items; January 2091 with 3 items, one of them *paid*; February 2091 with 1 item. Copy 2 items and confirm | "Delete all 3 planned items of January 2091 and copy 2? Expenses that are already paid stay." January has exactly the 2 copies. The expense of the paid item exists, without a plan. December and February are unchanged. The question is confirmed with "Delete and copy". January emptied after the message: no question, the items are copied without replacing | R14 | High |
| TC-PLN-043 | A replacement that is cancelled or fails keeps the old plan | AC9 | + / − | EG | UI, API, DB | UI: Delete all and copy, then Cancel. API: replace January with one valid item and one that does not exist. Control: the same request with the valid item only | Cancel: no request to replace is sent and January is as it was. API: 400 "Item is not valid."; January still has its old items. Control: 201. When the plan of January cannot be read for the question: "Could not load the plan. Try again.", no question, January as it was | R14 | High |
| TC-PLN-044 | Which month can be copied into | AC10, AC11, AC12 | + / − | DT, BVA | Integration, UI | Fixed clock 15 Dec 2026: the target table below; read the plans of October, November and December 2026 and of December 2100. UI: the past month; the current month with a plan, copied from the month before | As in the table. The answer says that the next month is past, current and future; for December 2100 it is empty. UI: Copy is not offered on the past month, because its next month is also past; for the current month, Edit existing and Cancel are offered, and Delete all and copy is not | R14 | High |
| TC-PLN-045 | Two copies at the same moment | AC13 | + / − | EG | UI, Integration, DB | UI: a double click on Copy. Integration: two equal requests at the same moment; a copy and a new item for the target month at the same moment | UI: one request, the items are copied once and there is no error. Two copies: 201 and 409, the items exist once. Copy and new item: the plan has the copies and the item, or only the item and the copy is 409. Never 500 | R14 | High |
| TC-PLN-046 | Items that cannot be copied | AC15 | + / − | EP | API, DB | From December 2090: an ID that does not exist, an item of November, an item of user B, each together with a valid item. Control: the valid item, sent twice in one request | 400 "Item is not valid.", with equal answers; nothing is copied. Control: 201, one copy | R2 | High |
| TC-PLN-047 | Months that offer no copy | AC16 | + / − | BVA | UI, API | December 2100 with an item; a month without items. API: copy December 2100. Control: November 2100 with an item, while December 2100 has none | Copy is not offered. API: 400 "Month is not valid.", never 500. Control: copied to December 2100 | R6 | Medium |
| TC-PLN-048 | An item with an archived category, account or card is copied | AC18 | + / − | ST | API, UI | December 2090: an item with Travel, `IN` and `1234`; archive Travel and `IN`; copy the item. Control: an item with active ones | Copied with the same category, account and card, marked "Archived". Control: no mark | R7 | High |
| TC-PLN-061 | A chosen item that was deleted stops the copy | AC19, AC20 | + / − | EG | Unit, UI | December 2090 with items A and B, January 2091 empty. Choose both, delete B through the API, Copy. The same with only B chosen. The same with a plan in January and Delete all and copy, B deleted before the confirmation. Control: copy A again | "Item is not valid.", not the general error; January is unchanged. A stays chosen and B is gone; with only B chosen, Copy is disabled. The message stays after the refresh. The page stays on December. Control: A is copied, and January opens | R18 | Low |
| TC-PLN-065 | A copy that fails after I left its month | AC21 | + / − | EG | UI | "gym" in November 2090, "rent" in December. From November, Next; copy "rent" to January 2091, the answer is held back; Back; the answer is 500 | Before the answer: November 2090 without a message. After it: "Nothing was copied to January 2091. Something went wrong. Try again.", and November still shows "gym" | R14 | High |
| TC-PLN-066 | A copy that succeeds after I left its month | AC22 | + / − | EG | UI | "rent" in December 2090, January 2091 empty. Copy "rent" to January, the request is held back; Next; the request goes to the API. The same with "gym" in November 2090 and Previous instead of Next | Next: before the answer, January 2091 with "Nothing planned for this month."; after it, "rent" in January, without a reload of the page and without a message. Previous: November stays open with "gym" and without a message, and "rent" is in January | R14 | Medium |

**Date table (TC-PLN-039):**

| Date | Copied to | Why |
|---|---|---|
| 1 January 2091 | 1 February 2091 | First day |
| 28 January 2091 | 28 February 2091 | The last day that exists in every month |
| 29 January 2091 | 28 February 2091 | Not a leap year |
| 31 January 2091 | 28 February 2091 | Not a leap year |
| 29 January 2092 | 29 February 2092 | Leap year |
| 31 January 2092 | 29 February 2092 | Leap year |
| 31 January 2100 | 28 February 2100 | 2100 is not a leap year, although it can be divided by 4 |
| 28 February 2091 | 28 March 2091 | The original day 31 is not remembered |
| 29 February 2092 | 29 March 2092 | The day exists |
| 30 March 2091 | 30 April 2091 | The day exists |
| 31 March 2091 | 30 April 2091 | A month of 30 days |
| 25 December 2090 | 25 January 2091 | The year changes |
| 31 December 2090 | 31 January 2091 | The year changes |
| None | None | No date to move |

**Target table (TC-PLN-044).** The clock is at 15 December 2026.

| Copied month | Target month | Items in the target | Copy | Delete all and copy |
|---|---|---|---|---|
| December 2026 | January 2027 (future) | None | 201 | 201 |
| December 2026 | January 2027 (future) | Some | 409 "January 2027 already has a plan." | 201 |
| November 2026 | December 2026 (current) | None | 201 | 409 "All items can be deleted only in a future month." |
| November 2026 | December 2026 (current) | Some | 409 "December 2026 already has a plan." | 409 "All items can be deleted only in a future month." |
| October 2026 | November 2026 (past) | None or some | 409 "This month is closed." | 409 "This month is closed." |

## US-PLN-05: Change or delete planned items

| ID | Title | Covers | Type | Technique | Level | Test data | Expected result | Risk | Priority |
|---|---|---|---|---|---|---|---|---|---|
| TC-PLN-049 | Decision table: month × operation × state | AC1, AC2, AC3, AC4, AC5, AC6, AC7, AC8, AC9 | + / − | DT | Integration, API, DB | Fixed clock 15 Dec 2026: every row of the operation table below. API with the real clock: one cell for each different answer | As in the table. After a rejection nothing is changed. After a change, the state and the link are the same. The expense of a deleted *paid* item exists, unchanged | R14 | High |
| TC-PLN-050 | The page offers only what is allowed | AC3, AC6, AC9 | + / − | DT | UI | A past, the current and a future month, each with a *planned* and a *paid* item | Past: no Add, Delete or Delete all; in the form only the note can be changed. Current: Add; Delete only on the *planned* item; no Delete all. Future: Add, Delete on both, Delete all | R14 | High |
| TC-PLN-051 | In a past month only the note can be changed | AC2, AC3 | + / − | EP | API, UI, DB | Past month: change only the note (control); then each other field alone (description, amount, currency, category, expected date, payment method, account, card); then the note together with the amount; then the amount `0` | Control: 200 and the note is saved. Each of the others: 409 "This month is closed." and nothing is saved, also not the note | R14 | High |
| TC-PLN-052 | The month changes at local midnight | AC10, AC14 | + / − | BVA | Integration | Fixed clock 30 Nov 2026 23:59 in Sarajevo (22:59 UTC), then 1 Dec 2026 00:00 (30 Nov 23:00 UTC), each with its own user with items in November and December. Change the amount of the November item (read at 23:59 in both cases), and Delete all in December | 23:59: the change is saved; Delete all is 204, because December is a future month. 00:00: the change is 409 "This month is closed."; Delete all is 409 "All items can be deleted only in a future month." | R3 | High |
| TC-PLN-053 | Questions before a delete | AC4, AC5, AC7, AC8, AC15 | + / − | ST | UI | January 2091 with Kasko (*planned*), rent (*paid*), gym and gift. Delete Kasko, delete rent, then Delete all: each time Cancel first, then confirm. A *planned* item in the current month. A month with one item: Delete all | "Delete Kasko insurance from the plan? This cannot be undone."; "Delete rent from the plan? Its expense stays."; "Delete all 2 planned items of January 2091? Expenses that are already paid stay." After Cancel nothing changes; after confirming, the item is gone and the expense of rent exists. Current month: the first question. One item: "Delete 1 planned item of …" | R14 | High |
| TC-PLN-054 | Delete all touches only one month of one user | AC8 | + / − | EG | API, DB | User A: items in December 2090, January and February 2091; user B: an item in January 2091. A deletes all of January; then again | 204 both times. A's January is empty; December, February and the item of B are unchanged | R2 | High |
| TC-PLN-055 | Two tabs: the second save is rejected | AC11 | + / − | EG | UI, API, DB | Tab 1: the amount to 130.00, save. Tab 2: the note to "x", save. API: a change with the version read before a payment, and before a skip. Control: a change with the new version | "This item was changed in the meantime. Reload it." (409); 130.00 and the old note stay. API: 409 for both. Control: 200 | R18 | Low |
| TC-PLN-056 | Changing or deleting an item that was deleted | AC12 | + / − | EG | UI, API | Delete the item in tab 2; save a change in tab 1; then delete another item in both tabs. Control: an item that exists | "This planned item no longer exists." and the plan is refreshed; after saving the change the message goes on: "Your change was not saved." API: 404, never 500. Control: 200 and 204 | R18 | Low |
| TC-PLN-057 | An archived category, account or card stays on the item | AC13 | + / − | DT | API, UI | An item with Travel, `UC` and `4821`, then all three archived; change the amount in the form. Then change to another archived category, account and card, one at a time | Saved; Travel, `UC` and `4821` are still on the item and the form shows them. Another archived one: 400 with the messages of US-EXP-01/AC23 | R7 | High |
| TC-PLN-058 | A change follows the rules of a new item | AC16, AC17 | + / − | EP | API, UI | One value for each rule: no description, `0`, a date in the next month, an account without a payment method, no version, another month. UI: `0`. Control: a valid change | 400 with "Description is required.", "Amount must be greater than 0.", "The date must be in the planned month.", "An account or a card needs a payment method.", "Version is required.", "Month cannot be changed."; the item is unchanged. Control: 200 | R6 | Medium |
| TC-PLN-059 | A change of a paid item does not change its expense | AC18 | + / − | ST | API, UI, DB | Current month: Kasko paid 124.10. Change the planned amount to 130.00 and the category to Fuel. UI: only the amount | The item is *paid* with the same link, planned 130.00, paid 124.10, difference `-5.90`. The expense in the database still has 124.10 and Bills | R15 | High |

**Operation table (TC-PLN-049).** The clock is at 15 December 2026. *Open* means *planned* or *skipped*.

| Operation | Future, open | Future, *paid* | Current, open | Current, *paid* | Past, open or *paid* |
|---|---|---|---|---|---|
| Add an item | 201 | 201 | 201 | 201 | 409 closed |
| Change the amount | 200 | 200 | 200 | 200 | 409 closed |
| Change the note | 200 | 200 | 200 | 200 | 200 |
| Delete one | 204 | 204, the expense stays | 204 | 409 paid | 409 closed |
| Delete all | 204 | 204, the expense stays | 409 future only | 409 future only | 409 future only |

"Closed" is "This month is closed.", "paid" is "A paid item of the current month cannot be deleted.", and "future only" is "All items can be deleted only in a future month." Adding does not depend on the state. Pay, skip and undo skip are allowed in every month (TC-PLN-016, TC-PLN-017).

## Accessibility

| ID | Title | Covers | Type | Technique | Level | Test data | Expected result | Risk | Priority |
|---|---|---|---|---|---|---|---|---|---|
| TC-PLN-060 | The plan pages pass the automatic accessibility check | – (test plan, R12) | + | – | UI | A plan with items in all three states, an archived category and both budget warnings; a month without items; the form with a validation message; the pay form with an archived account; the copy with chosen items; the message that the month has a plan; an open question; the "Could not load the plan" message | No axe violations of the WCAG 2.1 AA rules. Every form field has a label; the state of an item is written as text | R12 | Low |

**Notes:**
- **Lowest level first.** The expected date, the moved date, the difference, the sums and the comparison with the budget are rules in `Core` with many values as unit tests. The month tables need the clock of the server, so they are integration tests with `FakeTimeProvider`.
- **Seeding endpoint.** Items of a past month cannot be made through the API. The first seeding endpoint that writes to the database comes with these tests (ET16), only in the Test environment, together with the guard that the name of the database contains `E2E`. Integration tests do not need it: they write such an item directly to their own database.
- **Payments in UI tests use the real clock,** because the date of the form comes from the browser and the server rejects a future date. Tests that move the clock of the browser (TC-PLN-001, TC-PLN-033, TC-PLN-034 and TC-PLN-035) do not pay anything.
- **The current month at midnight:** a test that uses the real clock reads the current month before and after its steps; if the month changed in between, it runs its steps again. This can happen only in the last minutes of a month.
- **TC-PLN-026:** 422.54 − 124.10 is 298.44; "still to pay" is 300.00, because it is the sum of the items that are not paid.
- **TC-PLN-028:** 124.10 + 20.00 = 144.10.
- **The month closes while the form is open (TC-PLN-052):** the clock of the server cannot be moved in UI tests, so this is an integration test. How the form shows an answer 409 is checked in TC-PLN-055.
- **The API asks no questions.** TC-PLN-018, TC-PLN-042 and TC-PLN-053 check the questions on the page; the API tests delete at once.
- **Cases of other areas:** TC-AUTH-027 (the new pages) and TC-AUTH-028 (the new endpoints) grow automatically. TC-EXP-034 (delete an expense) keeps its question for an expense without a plan.
