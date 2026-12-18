# Expense Groups

**Phase:** 1b
**Status:** Draft
**Related risks:** R1 (money), R2 (data of another user), R6 (validation gaps), R13 (currencies), R15 (group total), R17 (double submit)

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
| AC4 | I have a group "Basket" | I create or rename another group to ` basket ` | Saving fails with "A group with this name already exists." Names are compared as category names are (US-CAT-02/AC2) |
| AC5 | I am on the group form | I enter a period that ends before it starts | Saving fails with "The start of the period cannot be after its end." |
| AC6 | A group has expenses | I delete the group and confirm | The group is deleted. All its expenses stay, without a group |
| AC7 | User B has groups | I (user A) open my groups, or send an API request with an ID of user B's group | I see only my groups; the request gets 404 |
| AC8 | I am on the new group form | I click Save twice quickly | Only one group is created |

**Risks:** R2, R6, R17
**Notes:**
- The period only describes the group. It does not add expenses by itself, and an expense outside the period can be in the group.
- The note follows the note of an expense: up to 1000 characters.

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

**Risks:** R1, R2, R13, R15
**Notes:**
- An expense is in at most one group (decided 2026-12-17). Several groups per expense would make sense (a gift bought on a trip is in "Trip to Mostar" and in "Birthdays"), and can be added later without losing data; the other direction would lose data.
- The expense details show the group of the expense.
