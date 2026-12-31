# Expense Groups

**Phase:** 1b
**Status:** Tested
**Related risks:** R2 (data of another user), R6 (validation gaps), R7 (deleting a group), R8 (incomplete results), R12 (accessibility), R13 (currencies), R15 (group total), R17 (double submit), R18 (concurrent edits)

A group (for example "Basket" or "Trip to Mostar") collects real expenses. Each expense keeps its own date, merchant, category and amount, so reports stay correct and nothing is counted twice.

---

### US-GRP-01: Manage groups

**As a** user
**I want** to create and name groups
**so that** I can follow expenses that belong together

**Acceptance criteria**

| ID | Given | When | Then |
|---|---|---|---|
| AC1 | I am on the new group form | I enter a name and save | The group is created, with no expenses |
| AC2 | I am on the new group form | I also enter a note and a period (from–to) | They are saved and shown in the group |
| AC3 | I am on the group form | I leave the name empty, or enter more than 50 characters | Saving fails with "Name is required." or "Name can have at most 50 characters." |
| AC4 | I have a group "Basket" | I create or rename another group to ` basket ` | Saving fails with "You already have a group with this name." Names are compared as category names are (US-CAT-02/AC2) |
| AC5 | I am on the group form | I enter a period that ends before it starts | Saving fails with "The start of the period cannot be after its end." |
| AC6 | The group "Basket" has 2 expenses | I delete the group and confirm "Delete the group Basket? Its expenses stay." | The group is deleted. Both expenses stay, without a group |
| AC7 | User B has groups | I (user A) open my groups, or send an API request with an ID of user B's group | I see only my groups; the request gets 404 |
| AC8 | I am on the new group form | I click Save twice quickly | Only one group is created |
| AC9 | I am on the group form | I enter a tab, a line break or an invisible character inside the name | Saving fails with "Name cannot contain line breaks or tabs." or "Name cannot contain invisible characters.", as for a category (US-CAT-02/AC11, AC12) |
| AC10 | I am on the group form | I enter a note of 1001 characters | Saving fails with "Note can have at most 1000 characters." 1000 characters are accepted |
| AC11 | I am on the group form | I enter only the start or only the end of the period, or the same day for both | It is saved: both dates are optional, and a period can be one day |
| AC12 | I have a group with expenses | I change its name, note or period, or clear the note and the period | The changes are saved. Its expenses and total are not changed |
| AC13 | I have groups `zoo`, `Čaj` and `Banana` | I open the list of groups | They are sorted by name as categories are: `Banana`, `Čaj`, `zoo`. Each shows its period, the number of its expenses and a total per currency |
| AC14 | I have no groups | I open the list of groups | I see "No groups yet." and an Add group button |
| AC15 | The server cannot return the groups, or one group | I open the page | I see "Could not load the groups. Try again." or "Could not load the group. Try again." and a Try again button, not "No groups yet." |
| AC16 | I am asked to confirm the delete of a group | I cancel | The group and its expenses stay as they were |
| AC17 | I deleted the group in another tab | I change it, delete it again, add expenses to it or remove one from it | I see the list of groups, refreshed, with "This group no longer exists." After Save the message also says "Your change was not saved.", and when I add expenses "No expense was added." The API answers 404 |
| AC18 | – | An API request sends a start or an end of the period that is not a date (`2026-02-30`, `abc`) | It is rejected with status 400 and "Date is not valid." |
| AC19 | A group has a period | I have an expense inside the period, or add one from outside it | The period changes nothing: the first is not added by itself, and the second is accepted |
| AC20 | A group does not exist, or belongs to another user | I open its address | I see "Group not found." and nothing of that group |
| AC21 | – | I save a new group or a change, or confirm a delete | After a save I see the page of the group, where I can add expenses. After a delete I see the list of groups |
| AC22 | I am on the group form | I enter only a part of a date of the period, for example without the year, and save | Saving fails with "Date is not valid." It is not saved as an empty date |

**Risks:** R2, R6, R7, R8, R15, R17, R18
**Notes:**
- AC19: the period only describes the group.
- The note follows the note of an expense: up to 1000 characters.
- AC3 and AC4: spaces around the name are removed before it is checked and saved. A deleted group does not block its name.
- AC11 (decided 2026-12-21): one date is enough, as in the filter of the expense list (US-EXP-04/AC5). The page shows "From 2026-12-01", "Until 2026-12-31" or "2026-12-01 to 2026-12-31".
- Keyboard and screen reader (all stories, ET20): a save, a delete or an Add that fails keeps the focus. When expenses are chosen, Next on the last page gives it to Previous, and Previous on the first page to Next, and a search that finds nothing to add any more gives it to the title (see "Keyboard focus" in `docs/architecture.md`).
- AC13: "Other" has no special place here; it is a rule for categories only.
- Two tabs: the last saved change of a group wins, as for categories. A group has no version, because its money comes from the expenses and cannot be lost this way.
- API: `GET /api/groups`, `GET /api/groups/{id}`, `POST` (201), `PUT /{id}` (200), `DELETE /{id}` (204); 400 for invalid input, 404 for a group that does not exist or belongs to another user, 409 for a duplicate name.
- AC9 to AC19 were added in the review before the test cases (ET15, 2026-12-21).
- AC20 to AC22 were added in the implementation planning (ET18, 2026-12-24). The pages are `/groups`, `/groups/new`, `/groups/{id}`, `/groups/{id}/edit` and `/groups/{id}/add`.

---

### US-GRP-02: Put expenses into a group

**As a** user
**I want** to add expenses to a group and see their total
**so that** I know what the whole thing cost

**Acceptance criteria**

| ID | Given | When | Then |
|---|---|---|---|
| AC1 | I have the expenses Bingo 35.58 and Pharmacy 25.00 | I add both to "Basket" | The group lists both, each with its own date, merchant, category and amount, and the total is `KM 60.58` |
| AC2 | A group has expenses | I add or remove an expense | The total is always the sum of the listed expenses. It cannot be typed in |
| AC3 | A group has an expense | I change the amount of that expense, or delete it | The total of the group follows |
| AC4 | A group has expenses in KM and EUR | I open it | There is a total per currency |
| AC5 | An expense is in "Basket" | I try to add it to another group | It is not offered. An API request is rejected with status 409 and "This expense is already in a group." |
| AC6 | An expense is in a group | I remove it from the group | The expense itself is not changed and can be added to another group |
| AC7 | Expenses are in a group | I open reports and the budget | Every expense is counted once, in its own category and on its own date. The group changes nothing |
| AC8 | – | An API request adds an expense of another user to my group | It is rejected with status 400 and "Expense is not valid.", the same as for an expense that does not exist |
| AC9 | A group has no expenses | I open it | I see "No expenses in this group." |
| AC10 | I am on the page of a group | I click Add expenses | I see my expenses without a group, newest first, 20 per page, with the search of the expense list (US-EXP-04/AC9, AC10). I can choose several, also from different pages, and add them at once. As on the expense list, a new search goes back to page 1, a search that is too long is rejected, and a second click on Next or Previous before the page has loaded moves one page only (US-EXP-04/AC17, AC19, AC25) |
| AC11 | I am choosing expenses for a group | I choose none | Add is disabled. An API request without expenses is rejected with status 400 and "Choose at least one expense." |
| AC12 | – | An API request adds several expenses and one of them is not valid (AC8) or already in a group (AC5) | It is rejected with the message of that AC and none of them is added. When the request has both, the answer is the 400 of AC8. An ID sent twice is added once. The answer names in `rejectedExpenseIds` all the expenses that cannot be added, and no expense that can |
| AC13 | An expense has no group | Two requests add it to two groups at the same moment | It is in one group. The other request gets 409 and "This expense is already in a group." |
| AC14 | I am choosing expenses for a group | I click Add twice quickly | Each expense is added once, and I see no error |
| AC15 | An expense is in a group | I edit the expense and save | It stays in the group |
| AC16 | The edit form of an expense is open in one tab | I add the expense to a group, or remove it, in another tab, then save the form | The form is saved. A change of the group is not a change of the expense, so there is no "This expense was changed in the meantime." |
| AC17 | A group has expenses | I open it | They are sorted by date, newest first (for the same date the one entered later is on top, as on the expense list), and all are shown on one page. The total is over all of them |
| AC18 | An expense is in a group | I open the expense | I see the name of its group with a link to the group |
| AC19 | All my expenses are in a group, or I have none | I click Add expenses | I see "No expenses to add." |
| AC20 | An expense is not in this group, for example because I removed it in another tab | I remove it from the group | It is rejected with status 404 and nothing changes. On the page I see "This expense is no longer in this group." and the group is refreshed |
| AC21 | I am choosing expenses for a group | I search for a text that no expense without a group has | I see "No expenses found.", not "No expenses to add." |
| AC22 | The server cannot return the expenses | I click Add expenses | I see "Could not load the expenses. Try again." and a Try again button, not "No expenses to add." |
| AC23 | I am choosing expenses, and one that I chose is deleted or added to a group in another tab | I click Add | I see the message of AC8 or AC5 and nothing is added. All the expenses that cannot be added are dropped from my choice and the list is refreshed. The others stay chosen. When one was deleted and another is in a group, I see only "Expense is not valid.", although both are dropped |
| AC24 | I am choosing expenses for a group | I choose some, then change the search or the page | They stay chosen, also those that are not on the screen. While there are expenses to choose from, or something is chosen, the page shows how many are chosen: "0 chosen" before the first, then "1 chosen", "2 chosen". With "No expenses to add." and nothing chosen, neither the number nor Add is shown |

**Risks:** R2, R8, R13, R15, R17, R18
**Notes:**
- An expense is in at most one group (decided 2026-12-17). Several groups per expense would make sense (a gift bought on a trip is in "Trip to Mostar" and in "Birthdays"), and can be added later without losing data; the other direction would lose data.
- AC10 (decided 2026-12-21): expenses are added on the page of the group. A Group field on the expense form is a possible later feature (Phase 5).
- AC5: this is also the answer when the expense is already in the same group.
- AC6: removing has no question, because it can be undone by adding the expense again.
- AC17 (accepted on purpose, 2026-12-21): a group has no paging. A group collects what belongs together (a basket, a trip), so it stays small for personal use. Paging is added if a group with hundreds of expenses becomes slow.
- AC21 and AC22: the same as on the expense list (US-EXP-04/AC13, AC22).
- AC13 and AC16: the membership is stored in its own table with a unique expense, not as a column of the expense. A column would change the version of the expense (US-EXP-03/AC6) and an open form could not be saved.
- API: `POST /api/groups/{id}/expenses` with `expenseIds` and `DELETE /api/groups/{id}/expenses/{expenseId}` answer 204. The expense list gets the parameter `noGroup=true`.
- AC10 to AC22 were added in the review before the test cases (ET15, 2026-12-21).
- AC23 and AC24 were added in the implementation planning (ET18, 2026-12-24).
- AC12 and AC23: the page uses `rejectedExpenseIds` to know which expenses to drop. An expense of another user and one that does not exist still look the same (AC8).
- AC23 (accepted on purpose, 2026-12-24): with both problems at once only one message is shown, so the user is not told why the expense that is in a group disappeared from the choice. It needs two changes in another tab, and nothing is lost.
