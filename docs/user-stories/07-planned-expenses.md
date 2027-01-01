# Planned Expenses

**Phase:** 1b
**Status:** Tested
**Related risks:** R1 (money), R2 (data of another user), R3 (month boundaries), R6 (validation gaps), R7 (archived and deleted records), R8 (incomplete results), R10 (budget warnings), R12 (accessibility), R13 (currencies), R14 (copying a month, closed months), R15 (planned counted as spent), R17 (double submit), R18 (concurrent edits), R19 (amount input), R20 (wrong account or card)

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
| AC9 | A category, account or card is used by a planned item (in any month and any state) and by no expense | I delete that category, account or card | Deleting is refused with status 409 and "This category is used by planned expenses. Change them first, or archive it instead." ("This account is used …", "This card is used …") |
| AC10 | The category of AC9 was a mistake | I choose another category on the planned item, then delete the first one | It is deleted |
| AC11 | I am adding a planned item | I choose no payment method | The account and card fields are empty and disabled. An API request with an account or a card but without a payment method is rejected with status 400 and "An account or a card needs a payment method." |
| AC12 | – | An API request adds an item, or reads, copies or deletes a plan, with no month, with a value that is not a month (`2026-13`, `abc`), or with a month outside `2000-01` to `2100-12` | It is rejected with status 400 and "Month is required." or "Month is not valid." |
| AC13 | – | An API request sends an expected date that is not a date (`2026-02-30`, `abc`) or that has a time | It is rejected with status 400 and "Date is not valid." |
| AC14 | I look at the plan of a month that is not the current one | I add an item | It is added to the month shown, and the page stays on that month |

**Risks:** R2, R3, R6, R7, R13, R15, R17, R19, R20
**Notes:**
- AC2: the description is required, unlike on an expense, because an item without a merchant or a date could not be recognized in the list.
- AC9: extends US-CAT-03/AC7, US-ACC-04/AC6 and US-ACC-03/AC13. Without it, the item would lose its category. A category, account or card can always be edited. Archiving is needed only when the item is in a past month and cannot be changed any more. If there are also expenses, the existing message about expenses is shown.
- The month of an item cannot be changed; the item is deleted and added to the other month.
- AC11 (decided 2026-12-21): the rules of US-EXP-02 depend on the payment method, so an account without one could not be checked. When the payment method is cleared, the account and the card are cleared too, as with Cash (US-EXP-02/AC5).
- AC12: the same limits as for a budget (US-BUD-01/AC20).
- AC9: a category, account or card that is deleted at the same moment as an item starts to use it must end in one of the messages, never in a server error.
- AC5: the form starts with the currency KM and without a payment method. The API has no defaults: without a currency the answer is 400 "Currency is required." (US-EXP-01/AC22).
- AC4: the month is always sent; it is never taken from the expected date. The expected date has no time of day.
- AC5, AC16: a date that is only partly typed in the form is not treated as no date: saving fails with "Expected date is not a valid date."
- AC14: the same rule as for a budget (US-BUD-01/AC21). The form has no month field.
- API: `GET /api/planned-expenses?month=2026-12` (the items, the sums, the comparison with the budget, whether the month is future, current or past, and the same for the next month, which is empty for December 2100). An item with a card also has the name and the last 4 digits of the card; `POST /api/planned-expenses` answers 201. Every problem of a request is reported at once, under the name of its field, as for expenses.
- AC11 to AC14 were added in the review before the test cases (ET15, 2026-12-21).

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
| AC7 | An item is *skipped* | I try to pay it | It is not offered. An API request is rejected with status 409 and "This item is skipped." |
| AC8 | An item of November is still *planned* | I pay or skip it in December | It is allowed. The expense has a December date; the item stays in the plan of November |
| AC9 | An item is planned for a future month | I pay it today | It is allowed. The expense has today's date; the item stays in its month |
| AC10 | An expense is linked to the planned item "Kasko insurance" of December 2026 | I delete the expense | I am asked: "Delete this expense? Kasko insurance in the plan of December 2026 will be planned again." After I confirm, the expense is deleted and the item is *planned*, also in a past month |
| AC11 | An expense is linked to a planned item | I change its amount, currency, date or category | The link stays, and the plan shows the new amount and currency that I paid |
| AC12 | The same item is open in two tabs | I pay it in both | One expense is created; the second attempt gets "This item is already paid." |
| AC13 | The category of an item was archived after planning | I click Pay | The form opens without a category and says "This category is archived. Choose another one." It can be saved only with an active category (US-EXP-01/AC23) |
| AC14 | The account or card of an item was archived after planning | I click Pay | The field is empty and says "This account is archived. Choose another one or leave it empty." (or "This card is archived. …"). It can be saved without an account and a card |
| AC15 | An item has no payment method | I click Pay | The payment method is Card, as on the new expense form (US-EXP-01/AC1); account and card are empty |
| AC16 | – | An API request skips an item that is already *skipped*, or undoes the skip of an item that is *planned* | It answers 204 and nothing changes |
| AC17 | An item is *planned* | A request to pay it and a request to skip it arrive at the same moment | One succeeds, the other gets 409 with the message of AC6 or AC7. An item is never *skipped* with an expense |
| AC18 | I deleted the item in another tab | I pay it, skip it or undo its skip | I see "This planned item no longer exists." and the plan is refreshed. No expense is created. When I find out by saving the pay form, the message also says "No expense was saved." The API answers 404 |
| AC19 | An expense is linked to a planned item | I open the expense | I see "Planned: Kasko insurance (December 2026)" with a link to that month |
| AC20 | An item is planned for a future month | I pay it with the date of tomorrow | Saving fails with "Date cannot be in the future." No expense is created and the item stays *planned* |
| AC21 | The pay form of AC1 is open | I change the date to yesterday and save | The expense has the date of yesterday and the item is *paid* |
| AC22 | The pay form of an item of January 2027 is open | I save the payment, or I click Cancel | The plan of January 2027, the month of the item, opens, also when it is not the current month. When saving fails, the form stays open |
| AC23 | The plan is open, and an item on it was paid somewhere else, or its month is no longer open for that action | I click Skip, Undo skip, Delete or Delete all, and the request is refused with status 409 | I see the message of the answer, for example "This item is already paid.", and the plan is refreshed. Nothing is changed |
| AC24 | I use Skip, Undo skip, Delete or Delete all on the plan of January 2027 | I go to December while the action is running, and then it fails | The message names the month: "The plan of January 2027 was not changed.", followed by the reason, for example "This item is already paid." |

**Risks:** R14, R15, R17, R18, R20
**Notes:**
- AC2 and AC12: the expense and the new state are saved together or not at all.
- AC2: an item planned in USD can be paid in KM: the user enters the amount the bank took, and it counts in the KM budget at once (US-BUD-02/AC5).
- AC4: *skipped* means "it did not happen and will not be paid". The item stays as a trace that it was planned.
- AC8: decided 2026-12-17. Otherwise the rent of November paid on 2 December could never be marked as paid. The month is closed for changes of the plan, not for what really happened. Deleting unpaid items of past months is not supported; it would be a new feature if the need appears.
- AC10: decided 2026-12-17. It is the only way from *paid* back to *planned*.
- Linking an expense that already exists to a planned item is not part of Phase 1.
- AC7: the page offers Undo skip on a skipped item; Pay appears after that.
- AC10: the API has no question, a `DELETE` of the expense does both. If I cancel the question, nothing changes (US-EXP-03/AC4).
- AC13 and AC14 (decided 2026-12-21): the field is never emptied without a message, because the user would not notice that the expense lost its account (R20). When the account is archived, its card is not offered either, and only the message about the account is shown. When only the card is archived, the account stays.
- AC1: the merchant is empty, because a planned item has none.
- AC20 and AC21: the rules of a new expense apply (US-EXP-01/AC9, AC10). The month of the item does not move the limit: an item of a future month is paid with a date up to today.
- AC1 and AC2: a change of the item in another tab after the form was opened does not stop the payment: the user confirms the values of the form, and those are saved.
- AC3: the rules of a new expense apply (US-EXP-01) and their messages are shown on the form.
- API: `POST /api/planned-expenses/{id}/pay` with the body of a new expense answers 201 with the expense; `POST …/skip` and `POST …/undo-skip` answer 204.
- AC14 to AC21 were added in the review before the test cases (ET15, 2026-12-21).
- AC22 and AC23 were added before the web implementation (ET17, 2026-12-22).
- AC24 was added on 2026-12-28 (ET19): without a message I would believe that the action was done. The same rule as for the budget (US-BUD-01/AC23).
- The forms are pages of their own: `/planned/new?month=2027-01`, `/planned/{id}` and `/planned/{id}/pay`. `GET /api/planned-expenses/{id}` answers 200 with the item and the kind of its month.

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
| AC6 | The overall budget is 1700.00 and the planned items in KM add up to 1850.00 | I open the plan | I see "Planned KM 1,850.00, budget KM 1,700.00." |
| AC7 | The planned items add up to exactly the budget, or there is no budget valid in the month | I open the plan | There is no warning |
| AC8 | The server cannot return the plan | I open the plan | I see "Could not load the plan. Try again." and a Try again button |
| AC9 | A month has no items | I open the plan | I see "Nothing planned for this month." |
| AC10 | Two items of 122.54 were paid 120.98 and 122.54 | I open the plan | The differences are `-1.56` and `0.00` |
| AC11 | Food has a budget of 300.00 and planned items of 400.00 in KM | I open the plan | I see "Food: planned KM 400.00, budget KM 300.00." Each budget is checked on its own: a category can have a warning without the overall budget, and the other way round |
| AC12 | A month has a budget and planned items in KM and EUR | I open the plan | Only the KM items are compared with the budget, and I see "Not compared with the budget: EUR 300.00" |
| AC13 | – | I open Planned expenses, then click Previous or Next | I see the current month first, then the month before or after it. Past and future months can be opened |
| AC14 | I look at January 2000 or December 2100 | I look at Previous and Next | Previous is disabled in January 2000 and Next in December 2100 |
| AC15 | A month is slow to load | I click Next twice before the first answer arrives | Next moves one month only, and the items on the screen always belong to the month in the header |
| AC16 | A month has items with and without an expected date | I open the plan | Items are sorted by the expected date, earliest first; items without a date are last. Items with the same date are in the order in which they were added |
| AC17 | A month has items in different states | I look at the plan without seeing colors, or use a screen reader | The state of each item is written as text (Planned, Paid or Skipped), not shown only by color |
| AC18 | The address of the plan names a month (`?month=2027-01`) | I open the address, reload the page or go back to it | The plan of January 2027 is shown. An address without a month, with a value that is not a month (`2026-13`, `abc`) or with a month outside `2000-01` to `2100-12` opens the current month, without an error |

**Risks:** R1, R3, R8, R10, R12, R13, R15
**Notes:**
- AC2: "still to pay" is the sum of items that are *planned*, not planned minus paid: paying more than planned must not make the rest look smaller.
- AC6: planned amounts of *planned* and *paid* items in KM; *skipped* items are not compared. The plan is compared with the budget, not with what was spent: an expense that was not planned does not change the warning.
- The plan counts an item in its planned month; a report counts the expense by its date (US-PLN-02/AC8).
- AC1 and AC10: the difference is paid minus planned, with a sign: a plus means that more was paid than planned. Amounts are written as in the expense list (a comma between thousands).
- AC11: the warnings follow the order of the category list; an archived category with a budget is checked too (US-BUD-02/AC17).
- AC12: the line is shown only when a budget is valid in the month, overall or for the category of such an item. *Skipped* items are not in it.
- AC13: "current" is decided in my time zone, not in the time zone of the device (US-REP-01/AC16).
- AC14 and AC15: the same rules as for the budget (US-BUD-02/AC16, AC19).
- AC10 to AC17 were added in the review before the test cases (ET15, 2026-12-21). AC11 took the category warning out of AC6.
- AC18 was added before the web implementation (ET17, 2026-12-22).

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
| AC8 | January 2027 has 3 items and I chose Delete all and copy with 2 items | I confirm the second question: "Delete all 3 planned items of January 2027 and copy 2? Expenses that are already paid stay." | All items of that month are replaced by the copies. Expenses linked to deleted items stay |
| AC9 | I chose Delete all and copy | I cancel the second question, or copying fails | The plan of that month is as it was |
| AC10 | The next month is the current month and has a plan | I copy | Delete all and copy is not offered. An API request is rejected with status 409 and "All items can be deleted only in a future month." |
| AC11 | The next month is the current month and has no plan | I copy the previous month | It is allowed |
| AC12 | The next month is in the past | I try to copy | It is not offered. An API request is rejected with status 409 and "This month is closed." |
| AC13 | – | I click Copy twice quickly, or two requests arrive at the same moment | The items are copied once. The second request gets 409 and "January 2027 already has a plan." |
| AC14 | I am copying a month | I open the copy | No item is chosen. Select all chooses every item of the month |
| AC15 | – | An API request copies an item that does not exist, is in another month, or belongs to another user, also together with valid items | It is rejected with status 400 and "Item is not valid." Nothing is copied |
| AC16 | I look at December 2100, or at a month without items | I look for Copy | It is not offered. An API request to copy December 2100 is rejected with status 400 and "Month is not valid." |
| AC17 | I got the message of AC7 | I choose Edit existing, or Cancel | Edit existing opens the plan of January 2027. Cancel leaves me on December. Nothing is changed |
| AC18 | The category, account or card of an item is archived | I copy the item | It is copied with the same category, account and card, and they are marked "Archived" |
| AC19 | I chose 2 items to copy, and one of them was deleted in another tab | I click Copy, or confirm Delete all and copy | I see "Item is not valid.". Nothing is copied or deleted, the plan is refreshed and the other item stays chosen. When no chosen item is left, Copy is disabled |
| AC20 | I am copying a month | The items are copied, with or without Delete all and copy | The plan of the month they were copied to opens. After a refusal I stay on the month I am copying |
| AC21 | I copy December 2026 to January 2027 | I go to another month while the copy is running, and then it fails | I see "Nothing was copied to January 2027.", followed by the reason, for example "Something went wrong. Try again." |
| AC22 | I copy December 2026 to January 2027 | I go to January while the copy is running, and then it succeeds | The plan of January shows the copied items, without a reload of the page. If I went to a month other than January, that month stays as it is, without a message |
| AC23 | I was asked "Delete all 3 planned items of January 2027 and copy 2? …" | An item is added to January 2027 in another tab, and then I confirm | I see "An item was added to January 2027 in the meantime. Nothing was deleted." (status 409). Nothing is deleted or copied, and my chosen items stay chosen. The next question counts the new item too |

**Risks:** R2, R6, R7, R14, R18
**Notes:**
- A month is always copied to the month right after it.
- AC4: copying February to March keeps 28: the original day 31 is not remembered. The user corrects the date; repeating payments with a rule are Phase 5.
- AC8: deleting and copying is one transaction.
- AC18: an active category is chosen when the copy is paid (US-PLN-02/AC13, AC14).
- AC4: only a day that does not exist in the next month moves, to the last day of that month: 31 March → 30 April, 29 January → 28 February.
- AC7: the check is made by the server when the items are copied, so an item added in another tab a moment earlier is not lost.
- AC8 and AC10: the API has no question; the request says that existing items may be replaced. For a month that is not in the future this is always refused with 409, also when the month has no items.
- AC14 (decided 2026-12-21): nothing is chosen in advance, so a yearly payment (Kasko) is not copied by accident.
- API: `POST /api/planned-expenses/copy` with `month` (the source), `itemIds` and `replace` answers 201 with the new items. With `replace`, `replaceIds` are the items of the next month that the user was asked about (AC23); without them only a month without items can be replaced. An ID sent twice is copied once.
- AC14 to AC18 were added in the review before the test cases (ET15, 2026-12-21).
- Texts of the page (ET17, 2026-12-24): the button on the plan of December 2026 is "Copy to January 2027"; in the copy an item is written as "rent · KM 600.00 · Planned" (description, planned amount, state); the button that confirms the second question of AC8 is "Delete and copy".
- AC8: when the next month was emptied after the message of AC7, there is no second question: the chosen items are copied and nothing is deleted.
- AC19 was added before the web implementation (ET17, 2026-12-22).
- AC21 was added on 2026-12-28 (ET19), for the same reason as US-PLN-02/AC24.
- AC22 was added on 2026-12-28 (ET19): January was read before the copy was made, so it would still say that nothing is planned.
- AC23 was added on 2027-01-01 (ET20), with US-PLN-05/AC19: an item the question did not count must not be deleted without a word. It replaces the limitation of AC8 that was accepted on 2026-12-22.
- AC20 was added during the web implementation (ET17, 2026-12-23).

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
| AC4 | An item is in a future month, in any state | I delete it and confirm "Delete Kasko insurance from the plan? This cannot be undone." | It is deleted |
| AC5 | An item is in the current month and is not *paid* | I delete it and confirm | It is deleted |
| AC6 | An item is in the current month and is *paid* | I try to delete it | It is not offered. An API request is rejected with status 409 and "A paid item of the current month cannot be deleted." |
| AC7 | A *paid* item is in a future month | I delete it and confirm "Delete Kasko insurance from the plan? Its expense stays." | Only the item and the link are deleted. The expense stays |
| AC8 | I am on the plan of January 2027, a future month, with 3 items | I choose Delete all and confirm "Delete all 3 planned items of January 2027? Expenses that are already paid stay." | All items of that month are deleted, and no others |
| AC9 | I am on the plan of the current or a past month | I look for Delete all | It is not offered. An API request is rejected with status 409 and "All items can be deleted only in a future month." |
| AC10 | It is 23:59 on 30 November in my time zone | One minute passes | November changes from the current to a past month and December from a future to the current month, although it is still 30 November in UTC |
| AC11 | The same item is open in two tabs | I save a change in both | The second save is rejected with status 409 and "This item was changed in the meantime. Reload it." |
| AC12 | I deleted the item in another tab | I change it or delete it | I see "This planned item no longer exists." and the plan is refreshed. When I find out by saving the form, the message also says "Your change was not saved." The API answers 404 |
| AC13 | The category, account or card of an item is archived | I change another value of the item | The archived one stays and saving works. A change to a different archived one is rejected with the US-EXP-01/AC23 message |
| AC14 | I opened the form of an item of November at 23:59 on 30 November | I save another amount after midnight | The server decides by its own clock: 409 and "This month is closed." Nothing is changed |
| AC15 | I was asked to confirm a delete (one item or all) | I cancel | Nothing is deleted |
| AC16 | I change an item | I enter invalid values | The rules and messages of US-PLN-01 apply, and the item keeps its old values |
| AC17 | – | An API request changes an item without its version, or sends another month | It is rejected with status 400 and "Version is required." or "Month cannot be changed." |
| AC18 | A *paid* item is in a future or the current month | I change its planned amount or its category | The item is changed and the difference is calculated again. The expense is not changed |
| AC19 | I was asked "Delete all 3 planned items of January 2027? …" | An item is added to January 2027 in another tab, and then I confirm | I see "An item was added to January 2027 in the meantime. Nothing was deleted." (status 409) and the plan is refreshed. The next question counts the new item too |

**Risks:** R2, R3, R6, R7, R14, R15, R18
**Notes:**
- The table at the top of this file is the decision table for this story.
- For an item that will not happen, Skip is better than Delete, because it leaves a trace.
- AC1 and AC18: a *paid* item can be changed too, for example to correct the planned amount.
- AC2 and AC3: a change sends all fields of the item, as for an expense. In a past month it is accepted only if every field except the note is the same as before.
- AC3 and AC14: the check of the month comes before the check of the values, so an invalid amount in a past month is also "This month is closed."
- AC11: paying, skipping and undoing a skip also change the version, so a form opened before that must be reloaded. A delete does not check the version, as for an expense (US-EXP-03/AC9).
- API: `PUT /api/planned-expenses/{id}` with `version` answers 200; `DELETE /api/planned-expenses/{id}` and `DELETE /api/planned-expenses?month=2027-01` answer 204, the second one also when the month has no items. Its body, `itemIds`, says which items the user was asked about (AC19); without it only a month without items is 204.
- AC19 (added 2027-01-01, ET20): an item that was deleted after the question does not stop the delete, and one that was changed, paid or skipped is deleted with the others; the expense of a paid item stays.
- Keyboard and screen reader (all stories, ET17): an action of the list can remove the button that was used. The focus then goes to the same item if it is still there, otherwise to the item that took its place (or the last one), and to the title of the page when no item is left. Cancel of the copy returns to the Copy button. The pages that change and pay an item, and the month that opens after a copy, start at their title. A save that fails keeps the focus, after Reload it goes to the title, and an item that was deleted in another tab gives it to the message. In the copy, the focus stays on Copy when the copy fails, goes to "Edit existing" when the next month already has a plan, and returns to "Delete all and copy" when its question is cancelled (ET20).
- AC8: when the month has one item, the text is "Delete 1 planned item of January 2027? …" (and "Delete 1 planned item of January 2027 and copy 2? …" in US-PLN-04/AC8).
- AC12 to AC18 were added in the review before the test cases (ET15, 2026-12-21).
