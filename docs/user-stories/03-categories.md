# Categories

**Phase:** 1a
**Status:** Tested
**Related risks:** R7 (deleting or archiving), R2 (data of another user), R6 (validation gaps), R12 (accessibility), R17 (double submit), R16 (migration)

---

### US-CAT-01: Use predefined categories

**As a** new user
**I want** a ready set of common categories
**so that** I can start recording expenses right away

**Acceptance criteria**

| ID | Given | When | Then |
|---|---|---|---|
| AC1 | I have just registered | I open the category list | I see Food, Fuel, Bills, Housing, Health, Clothing, Entertainment, Travel and Other, each with its own color |
| AC2 | I have renamed the predefined category "Food" to "Groceries" | Another user opens their category list | They still see "Food" |
| AC3 | I have categories `zoo`, `Čaj`, `Other`, `Banana` | I open the category list | They are sorted by name, without regard to case: `Banana`, `Čaj`, `zoo`, and `Other` is last |

**Risks:** R2, R16
**Notes:**
- AC3: "Other" is last because of its name (any case), not because of a hidden flag. If I rename it to "Razno", it is sorted with the others. The sort order ignores diacritics (`Č` and `Ć` sort as `C`, `Đ` as `D`); sorting by the alphabet of our language comes with localization in Phase 5.
- Users who already exist when categories are introduced get the same predefined set once, through the database migration.
- Each user gets their own copy of the predefined categories at registration. From then on they behave like the user's own categories and can be renamed, recolored and archived. A change never affects other users.

---

### US-CAT-02: Create a custom category

**As a** user
**I want** to create my own categories
**so that** expenses are grouped the way I think about them

**Acceptance criteria**

| ID | Given | When | Then |
|---|---|---|---|
| AC1 | I am on the new category form | I enter the name "Kindergarten", choose a color and save | The category appears in my list and can be selected for expenses |
| AC2 | I already have categories "Fuel" and "Čišćenje" | I create a category named ` fuel ` or `ciscenje` | Saving fails with "You already have a category with this name." (compared without case, diacritics and leading and trailing spaces) |
| AC3 | User B has a category "Kindergarten" | I (user A) create "Kindergarten" | It is allowed; names are unique only within my own categories |
| AC4 | I am on the new category form | I leave the name empty or enter only spaces | Saving fails with "Name is required." |
| AC5 | I am on the new category form | I enter a name of 30 characters | It is accepted |
| AC6 | I am on the new category form | I enter a name of 31 characters | Saving fails with "Name can have at most 30 characters." |
| AC7 | I am on the new category form | I enter a name with local characters (`Čišćenje i održavanje`) | It is saved and shown exactly as entered |
| AC8 | I am on the new category form | I do not choose a color | The first palette color I do not use yet is assigned; when I use all of them, the one I use least |
| AC9 | – | An API request creates or changes a category with a color that is not in the palette (for example `#FFFFFF`) | It is rejected with status 400 and "Color is not valid." |
| AC10 | I am on the new category form | I click Save twice quickly | Only one category is created |
| AC11 | – | A category is created or changed with a tab or line break inside its name | Saving fails with "Name cannot contain line breaks or tabs." |
| AC12 | – | A category is created or changed with another control or invisible character anywhere in its name (for example a zero width space) | Saving fails with "Name cannot contain invisible characters." |

**Risks:** R6, R2, R17
**Notes:**
- Colors come from a fixed palette of 12 colors (listed in `docs/test-cases/03-categories.md`), each with a contrast of at least 3:1 against white. Colors do not have to be unique: with more than 12 categories they repeat. The color is a visual aid; the name identifies the category. The form offers only palette colors, each with its name, so AC9 can happen only through the API.
- AC2: names are compared with the same normalization as the expense search (US-EXP-04/AC10): without case and diacritics, and `đ` matches both `d` and `dj`. People often type without diacritics, so otherwise `Caj` and `Čaj` would become two categories that look the same in filters and reports. The name is stored and shown as entered, without the spaces around it (AC7).
- AC4–AC7: spaces before and after the name are removed before it is checked and saved, so a name of 30 characters with spaces around it is accepted. Everything between them is stored exactly as entered (AC7).
- AC4–AC6: the length is counted as the browser counts it (UTF-16 code units), so an emoji usually counts as 2 characters: 15 emoji are accepted and 16 are not.
- AC11 (added on 2026-12-14): a name is one line of text. Tabs and line breaks around it are removed, like spaces. The same rules (AC11, AC12) apply to account, card, bank and provider names.
- AC12 (added on 2026-12-14): an invisible character would make `Fuel` pass as a second category next to `Fuel` (AC2). The characters that build an emoji (a joiner between symbols, the tags of a flag) are allowed. A name of only invisible characters is empty (AC4).
- AC12, known limitation: a few characters look blank but Unicode counts them as letters or symbols (for example U+3164 Hangul filler and U+2800 blank Braille pattern). They are accepted, in category, account, card, bank and provider names.
- AC8: a color counts as used by my active and archived categories; a deleted category no longer uses its color. When several colors are used equally little, the first of them in palette order is assigned.
- AC9: a color is sent as `#RRGGBB`, in any letter case, and stored in upper case (`#2e7d32` is stored as `#2E7D32`). A request without a color gets the default color (AC8); an empty text is not a color and is rejected with "Color is not valid." A change (of name or color) must send the color: without it, it is rejected with the same message, so a color never changes by omission.

---

### US-CAT-03: Rename, archive, restore and delete a category

**As a** user
**I want** to change or retire categories I no longer use
**so that** the list of choices stays short without losing history

**Acceptance criteria**

| ID | Given | When | Then |
|---|---|---|---|
| AC1 | A category has expenses | I rename it | The new name is shown on all its existing expenses and in reports |
| AC2 | A category has expenses | I archive it | It is no longer offered when adding a new expense |
| AC3 | A category is archived | I open old expenses, filters and reports | Its expenses still show the category and are counted in reports; the category can be chosen in filters |
| AC4 | An expense has an archived category | I edit the expense (for example its amount) | The archived category stays on the expense and saving works |
| AC5 | A category is archived | I restore it | It is offered again for new expenses |
| AC6 | A category has no expenses | I delete it | The category is deleted |
| AC7 | A category has expenses | I try to delete it | Deleting is not allowed; I am offered to archive it instead |
| AC8 | All my categories but one are archived | I try to archive the last active category | It is not allowed: at least one category must stay active, so that new expenses can be recorded |
| AC9 | All my categories but one are deleted or archived | I try to delete the last active category | It is not allowed, for the same reason as in AC8 |
| AC10 | I deleted the category "Travel" (it had no expenses) | I create a new category "Travel" | It is allowed; a deleted category does not block its name |
| AC11 | I archived the category "Travel" | I create a new category "travel" | Saving fails with "You have an archived category with this name. Restore it instead?" and I am offered to restore it |
| AC12 | I have a category | I change its color | The new color is shown in the list and on its expenses |
| AC13 | A category has no expenses | I click Delete | I am asked to confirm; if I cancel, the category stays |
| AC14 | I have active and archived categories | I open the category list | Active categories are shown by default; I can switch to Archived or All, and archived categories are marked |
| AC15 | I archived the category "Travel" | I rename another category to "travel" | Saving fails with "You have an archived category with this name." No restore is offered |
| AC16 | I have one active category | I try to archive or delete it | Saving fails with "At least one category must stay active." (the message for AC8 and AC9). If it also has expenses, Archive is not offered instead, because archiving is not allowed either |

**Risks:** R7 (score 6), R6
**Notes:**
- AC12–AC16 and US-CAT-01/AC3, US-CAT-02/AC9, AC10 were added after the review of the test cases (2026-12-12).
- An archived category can be renamed and recolored and stays archived, as an archived account can be edited.
- AC14: the list API takes `status` = `active` (default), `archived` or `all`; any other value is rejected with status 400 and "Status must be active, archived or all.", as for accounts.
- AC8, AC9 and AC16: the rule "at least one active category" belongs to risk R6 (test plan): without an active category no expense can be recorded, but nothing is lost and restoring a category fixes it.
- Keyboard and screen reader (all stories, ET20): Archive gives the focus to Restore and the other way round. After Save the focus goes to the title, so a screen reader reads the saved name. An action that fails keeps the focus (see "Keyboard focus" in `docs/architecture.md`).
- AC13: archiving has no confirmation, because it can be undone (AC5).
- AC15: a rename does not offer a restore, because that would make two changes the user did not ask for.
- **API status codes:** 201 created; 200 for a change (name, color); 204 for delete, archive and restore, also when the category is already in the requested state; 400 for invalid input; 404 for a category that does not exist, was deleted, or belongs to another user (US-AUTH-04/AC4); 409 for a conflict with existing data (duplicate or archived name, a category with expenses (AC7), the last active category (AC8, AC9)). The message for AC7 is "This category has expenses. Archive it instead."
- A new user can delete or archive all predefined categories except one (AC8, AC9). Restoring the predefined set ("reset to defaults") is out of scope.
- AC10, AC11: a name must be unique among my active and archived categories. A deleted category no longer exists, so its name is free. An archived category keeps its name, because restoring it is better than having two categories with the same name in filters and reports.
- Reports are in `05-reports.md`. A deleted category had no expenses, so it never appears in reports. Archived categories do appear (AC3). The report stories will repeat this as their own ACs.
- Category states: active ⇄ archived; deleted only while the category has no expenses. Tested with state transition testing and the decision table "category state × action" (test plan, section 5.2), which is in `docs/test-cases/03-categories.md`.
- From Phase 1b on, a category used by a planned expense cannot be deleted either (US-PLN-01/AC9). If it also has expenses, the message of AC7 is shown.
