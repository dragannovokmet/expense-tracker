# Planned Expenses

**Phase:** 1b
**Status:** Draft
**Related risks:** R1 (money), R2 (data of another user), R3 (month boundaries), R6 (validation gaps), R7 (archived and deleted records), R8 (incomplete results), R13 (currencies), R14 (copying a month, closed months), R15 (planned counted as spent), R17 (double submit), R18 (concurrent edits), R19 (amount input)

A planned expense is money I **expect** to spend. It is a separate record, not an expense with a future date: expenses cannot be in the future (US-EXP-01/AC10), and reports must not count money that is not spent yet.

**States:** *planned* → *paid* or *skipped*. There is no "late" state: many payments have a deadline and not a fixed day.

**Months:** *future*, *current* and *past* are decided by the server, in the user's time zone.

| Month | Add | Edit | Delete one | Delete all | Pay, Skip, Undo skip |
|---|---|---|---|---|---|
| Future | Yes | Yes | Yes | Yes | Yes |
| Current | Yes | Yes | Only items that are not paid | No | Yes |
| Past | No | Only the note | No | No | Yes |

---

### US-PLN-01: Plan an expense

**As a** user
**I want** to write down expenses I expect in a month
**so that** they do not surprise me

**Acceptance criteria**

| ID | Given | When | Then |
|---|---|---|---|
| AC1 | I am on the plan of December 2026 | I add "Kasko insurance", `122.54`, category Bills, expected date 25 December | The item is in the plan of December with the state *planned* |
| AC2 | I am adding a planned item | I leave out the description, the amount or the category | Saving fails with "Description is required.", "Amount is required." or "Category is required." |
| AC3 | I am adding a planned item | I leave out the expected date, note, payment method, account and card | It is saved: they are optional |
| AC4 | I am adding an item to December | I choose an expected date outside December | Saving fails with "The date must be in the planned month." |
| AC5 | I am adding a planned item | I enter amount, texts, payment method, account and card | They follow the rules of an expense (US-EXP-01 and US-EXP-02), with the same messages. The rule about a future date does not apply |
| AC6 | – | I add items in KM, EUR, USD or CAD, also from different accounts, to the same month | Each is saved in its currency and never converted |
| AC7 | I am on the plan form | I click Save twice quickly | Only one item is created |
| AC8 | User B has planned items | I (user A) open a plan or send an API request with an ID of user B's item | I see only my items; the request gets 404 |
| AC9 | A category, account or card is used by a planned item and by no expense | I delete that category, account or card | Deleting is refused with "This category is used by planned expenses. Change them first, or archive it instead." (the same for an account and a card) |
| AC10 | The category of AC9 was a mistake | I choose another category on the planned item, then delete the first one | It is deleted |

**Risks:** R2, R6, R7, R13, R17, R19
**Notes:**
- AC2: the description is required, unlike on an expense, because an item without a merchant or a date could not be recognized in the list.
- AC9: extends US-CAT-03/AC7, US-ACC-04/AC6 and US-ACC-03/AC13. Without it, the item would lose its category. A category, account or card can always be edited. Archiving is needed only when the item is in a past month and cannot be changed any more. If there are also expenses, the existing message about expenses is shown.
- The month of an item cannot be changed; the item is deleted and added to the other month.

---

### US-PLN-02: Pay or skip a planned expense

**As a** user
**I want** to turn a planned item into a real expense when I pay it
**so that** I do not enter the same data twice

**Acceptance criteria**

| ID | Given | When | Then |
|---|---|---|---|
| AC1 | An item is *planned* | I click Pay | The expense form opens with the amount, currency, category, description, note, payment method, account and card of the item. The date is now |
| AC2 | The form of AC1 is open | I change the amount to `124.10` and save | One expense of KM 124.10 is created, the item is *paid* and linked to it. The planned amount stays 122.54 |
| AC3 | The form of AC1 is open | I cancel, or saving fails | No expense is created and the item stays *planned* |
| AC4 | An item is *planned* | I click Skip | It is *skipped*, no expense is created, and the item stays in the list |
| AC5 | An item is *skipped*, in any month | I click Undo skip | It is *planned* again |
| AC6 | An item is *paid* | I try to skip it, pay it again, or return it to *planned* | It is not offered. An API request is rejected with status 409 and "This item is already paid." |
| AC7 | An item is *skipped* | An API request tries to pay it | It is rejected with status 409 and "This item is skipped." |
| AC8 | An item of November is still *planned* | I pay or skip it in December | It is allowed. The expense has a December date; the item stays in the plan of November |
| AC9 | An item is planned for a future month | I pay it today | It is allowed. The expense has today's date; the item stays in its month |
| AC10 | An expense is linked to a planned item | I delete the expense | The question says that the planned item will be *planned* again. After I confirm, the expense is deleted and the item is *planned*, also in a past month |
| AC11 | An expense is linked to a planned item | I change its amount, date or category | The link stays and the plan shows the new actual amount |
| AC12 | The same item is open in two tabs | I pay it in both | One expense is created; the second attempt gets "This item is already paid." |
| AC13 | The category, account or card of an item was archived after planning | I click Pay | The form opens, and I must choose an active one (US-EXP-01/AC23) |

**Risks:** R6, R14, R15, R17, R18
**Notes:**
- AC2 and AC12: the expense and the new state are saved together or not at all.
- AC2: an item planned in USD can be paid in KM: the user enters the amount the bank took, and it counts in the KM budget at once (US-BUD-02/AC5).
- AC4: *skipped* means "it did not happen and will not be paid". The item stays as a trace that it was planned.
- AC8: decided 2026-12-17. Otherwise the rent of November paid on 2 December could never be marked as paid. The month is closed for changes of the plan, not for what really happened. Deleting unpaid items of past months is not supported; it would be a new feature if the need appears.
- AC10: decided 2026-12-17. It is the only way from *paid* back to *planned*.
- Linking an expense that already exists to a planned item is not part of Phase 1.

---

### US-PLN-03: Compare the plan with what I paid

**As a** user
**I want** to see planned and paid amounts side by side
**so that** I plan the next month better

**Acceptance criteria**

| ID | Given | When | Then |
|---|---|---|---|
| AC1 | Kasko was planned 122.54 and paid 124.10 | I open the plan of the month | The item shows planned `KM 122.54`, paid `KM 124.10` and the difference `+1.56` |
| AC2 | A month has items of 122.54 (paid 124.10), 300.00 (*planned*) and 50.00 (*skipped*) | I open the plan | Planned is `KM 422.54`, paid `KM 124.10`, still to pay `KM 300.00`. Skipped items are not counted |
| AC3 | A month has items in KM and EUR | I open the plan | Every sum is per currency |
| AC4 | An item planned in EUR was paid in KM | I open the plan | Both amounts are shown, without a difference. The paid amount is in the KM sum |
| AC5 | A month has items that are *planned* | I open the report or the budget of that month | They are not counted as spent. A *paid* item is counted once, through its expense |
| AC6 | The overall budget is 1700.00 and the planned items in KM add up to 1850.00 | I open the plan | I see "Planned KM 1,850.00, budget KM 1,700.00." The same check is made for each category with a budget |
| AC7 | The planned items add up to exactly the budget, or there is no budget | I open the plan | There is no warning |
| AC8 | The server cannot return the plan | I open the plan | I see "Could not load the plan. Try again." and a Try again button |
| AC9 | A month has no items | I open the plan | I see "Nothing planned for this month." |

**Risks:** R1, R8, R13, R15
**Notes:**
- AC2: "still to pay" is the sum of items that are *planned*, not planned minus paid: paying more than planned must not make the rest look smaller.
- AC6: planned amounts of *planned* and *paid* items in KM; *skipped* items are not compared. Items in other currencies are listed as not included, as in US-BUD-02/AC5.
- The plan counts an item in its planned month; a report counts the expense by its date (US-PLN-02/AC8).

---

### US-PLN-04: Copy a month to the next one

**As a** user
**I want** to copy chosen items to the next month
**so that** I do not enter regular payments again

**Acceptance criteria**

| ID | Given | When | Then |
|---|---|---|---|
| AC1 | December has items and January has none | I copy December and choose some items | Only the chosen items are in January. December is not changed |
| AC2 | I am copying a month | I choose no item | Copy is disabled. An API request is rejected with status 400 and "Choose at least one item." |
| AC3 | A copied item was *paid* or *skipped* | I open the next month | The copy is *planned* and has no link. It has the **planned** amount, not the paid one |
| AC4 | An item has the expected date 31 January | I copy it to February | The date is 28 February, or 29 February in a leap year |
| AC5 | An item of December has the expected date 25 December 2026 | I copy it | The date is 25 January 2027 |
| AC6 | An item has no expected date | I copy it | The copy has no date |
| AC7 | The next month already has at least one item, in any state | I copy | Nothing is changed. I see "January 2027 already has a plan." and can choose Edit existing, Delete all and copy (future months only), or Cancel |
| AC8 | I chose Delete all and copy | I confirm the second question | All items of that month are replaced by the copies. Expenses linked to deleted items stay |
| AC9 | I chose Delete all and copy | I cancel the second question, or copying fails | The plan of that month is as it was |
| AC10 | The next month is the current month and has a plan | I copy | Delete all and copy is not offered. An API request is rejected with status 409 and "All items can be deleted only in a future month." |
| AC11 | The next month is the current month and has no plan | I copy the previous month | It is allowed |
| AC12 | The next month is in the past | I try to copy | It is not offered. An API request is rejected with status 409 and "This month is closed." |
| AC13 | – | I click Copy twice quickly, or two requests arrive at the same moment | The items are copied once |

**Risks:** R3, R14, R17
**Notes:**
- A month is always copied to the month right after it.
- AC4: copying February to March keeps 28: the original day 31 is not remembered. The user corrects the date; repeating payments with a rule are Phase 5.
- AC8: deleting and copying is one transaction.
- An item with an archived category, account or card is copied with it and marked; an active one is chosen when it is paid (US-PLN-02/AC13).

---

### US-PLN-05: Change or delete planned items

**As a** user
**I want** to correct the plan while the month is still open
**so that** the plan stays useful, and old months stay as they were

**Acceptance criteria**

| ID | Given | When | Then |
|---|---|---|---|
| AC1 | An item is in a future or the current month | I change its values | The changes are saved. The state and the link do not change |
| AC2 | An item is in a past month | I change its note | It is saved |
| AC3 | An item is in a past month | I try to change anything else, add an item or delete one | It is not offered. An API request is rejected with status 409 and "This month is closed." |
| AC4 | An item is in a future month, in any state | I delete it and confirm | It is deleted |
| AC5 | An item is in the current month and is not *paid* | I delete it and confirm | It is deleted |
| AC6 | An item is in the current month and is *paid* | I try to delete it | It is not offered. An API request is rejected with status 409 and "A paid item of the current month cannot be deleted." |
| AC7 | A *paid* item is in a future month | I delete it | Only the item and the link are deleted. The expense stays |
| AC8 | I am on the plan of a future month | I choose Delete all and confirm | All items of that month are deleted, and no others |
| AC9 | I am on the plan of the current or a past month | I look for Delete all | It is not offered. An API request is rejected with status 409 and "All items can be deleted only in a future month." |
| AC10 | It is 23:59 on 30 November in my time zone | One minute passes | November changes from the current to a past month and December from a future to the current month, although it is still 30 November in UTC |
| AC11 | The same item is open in two tabs | I save a change in both | The second save is rejected with status 409 and "This item was changed in the meantime. Reload it." |

**Risks:** R3, R14, R18
**Notes:**
- The table at the top of this file is the decision table for this story.
- For an item that will not happen, Skip is better than Delete, because it leaves a trace.
