# Test Cases: Categories

**User stories:** `docs/user-stories/03-categories.md`
**Status:** Draft
**Related risks:** R2 (score 6), R7 (score 6), R6 (score 4, including the last active category), R17 (score 4), R16 (score 3), R12 (score 2)

**Color palette used below.** Categories use a fixed palette of 12 colors (US-CAT-02/AC9). Colors do not have to be unique: from the 13th category on, colors repeat. Every color has a contrast of at least 3:1 against white (WCAG 2.1, 1.4.11 non-text contrast), checked by a unit test.

| # | Name | Hex | Contrast vs white | Predefined category |
|---|---|---|---|---|
| 1 | Green | `#2E7D32` | 5.13 | Food |
| 2 | Orange | `#E65100` | 3.79 | Fuel |
| 3 | Blue | `#1565C0` | 5.75 | Bills |
| 4 | Brown | `#6D4C41` | 7.61 | Housing |
| 5 | Red | `#C62828` | 5.62 | Health |
| 6 | Purple | `#6A1B9A` | 9.39 | Clothing |
| 7 | Pink | `#AD1457` | 6.97 | Entertainment |
| 8 | Teal | `#00796B` | 5.32 | Travel |
| 9 | Gray | `#546E7A` | 5.40 | Other |
| 10 | Indigo | `#283593` | 10.39 | – |
| 11 | Olive | `#827717` | 4.56 | – |
| 12 | Cyan | `#00838F` | 4.52 | – |

**Expected order of the predefined categories** (US-CAT-01/AC3): Bills, Clothing, Entertainment, Food, Fuel, Health, Housing, Travel, Other.

---

## US-CAT-01: Use predefined categories

| ID | Title | Covers | Type | Technique | Level | Test data | Expected result | Risk | Priority |
|---|---|---|---|---|---|---|---|---|---|
| TC-CAT-001 | New user gets the predefined categories with their colors | AC1 | + / − | – | Integration, API, UI, DB | A new user. Negative: saving the categories fails during the registration | Exactly 9 active categories with the names and colors from the palette table, in the expected order. The UI list shows the same names and a color swatch next to each. When the categories cannot be saved, no user is created | – | Medium |
| TC-CAT-002 | A change by one user does not affect another existing user | AC2 | + / − | – | API | Users A and B, both registered. A renames Food to `Groceries`, recolors Fuel to Indigo, archives Travel and adds `Kindergarten` | A sees the changes (control). B's list is unchanged: the 9 predefined categories, all active, with the original names and colors | R2 | High |
| TC-CAT-003 | Categories are sorted by name, Other last | AC3 | + / − | EP | Unit, API | Names `zoo`, `Other`, `Cipele`, `apple`, `Čaj`, `Ćevapi`, `Banana`, `Dom`, `Đački dom`. Then `Other` renamed to `Razno`. Then a new category `other` | Order: `apple`, `Banana`, `Čaj`, `Ćevapi`, `Cipele`, `Đački dom`, `Dom`, `zoo`, `Other` (case-insensitive; `Č` and `Ć` sort as `C`, and `Đ` as `D`; checked once with .NET outside the app). After the rename, `Razno` takes its place in the alphabet. A category named `other` (any case) is last | – | Medium |
| TC-CAT-004 | Existing users get the predefined categories when the migration runs | AC1 | + / − | EG | Integration, DB | Its own database, not the shared integration test database, because the test migrates the schema down and up. Database migrated up to the migration before categories; user X created there. Then migrate to the latest migration. Then user Y registers | X has exactly the 9 predefined categories, once. Y also has exactly 9, not 18: the migration copies them only for users that existed when it ran | R16 | Low |

## US-CAT-02: Create a custom category

| ID | Title | Covers | Type | Technique | Level | Test data | Expected result | Risk | Priority |
|---|---|---|---|---|---|---|---|---|---|
| TC-CAT-005 | Create a custom category | AC1 | + | – | UI, API, DB | `Kindergarten`, color Indigo | 201. The category is stored with the name and color and appears in the list in its alphabetical place. It is offered on the new expense form (UI part when the expense form exists) | – | Medium |
| TC-CAT-006 | Duplicate name, regardless of case, diacritics and surrounding spaces | AC2 | + / − | EP | Unit, API, UI | Existing `Fuel` and `Čišćenje`. Create ` fuel `, `FUEL`, `ciscenje`, `CIŠĆENJE`. Control: `Fuel 2`; `Lunch 🍕` next to an existing `Lunch 🍔`. Unit: the search normalization pairs of US-EXP-04/AC10 (`Đurđevak` = `Djurdjevak` = `Durdevak`) | All four: 409 with "You already have a category with this name."; no new category. `Fuel 2` and `Lunch 🍕`: 201 (different emoji are different names) | R6 | Medium |
| TC-CAT-007 | The same name is allowed for different users | AC3 | + | – | API | User B has `Kindergarten`; user A creates `Kindergarten` | 201 for A. The answer does not reveal that B has a category with this name | R2 | High |
| TC-CAT-008 | Name is required; maximum length | AC4, AC5, AC6, AC11, AC12 | + / − | BVA, EP | Unit, API, UI | Empty, spaces only, 1 character, 30, 31, 30 characters with spaces around them; a line break, a tab and a zero width space inside a name; a name of only a zero width space; an emoji joined from several; 15 and 16 emoji. API: 30 and 31. Form: type 31 characters | 1, 30 and 30 with spaces around them are accepted (spaces are not stored). Empty and spaces only: "Name is required." 31: "Name can have at most 30 characters." API: 201 and 400. Form: typing stops at 30 characters. A line break or tab inside: "Name cannot contain line breaks or tabs." A zero width space inside: "Name cannot contain invisible characters." Only a zero width space: "Name is required." The joined emoji is accepted. 15 emoji are accepted, 16 are not | R6 | Medium |
| TC-CAT-009 | Local characters are kept exactly | AC7 | + | EP | API, UI, DB | `Čišćenje i održavanje`, `Đački dom` | Both names are stored and shown exactly as entered (DB check of the stored text); only the comparison ignores diacritics | R6 | Medium |
| TC-CAT-010 | Default color when no color is chosen | AC8 | + / − | EP | Unit, API | New user (colors 1–9 used once); Travel (Teal) archived. Create 4 categories without a color, then one with Red (control). Unit: users whose categories use the palette in different ways, with deleted categories | The 4 categories get Indigo, Olive, Cyan, then Green: the first unused color, and when all are used, the least used one (ties go to the first in palette order). The archived Travel still counts as using Teal; a deleted category does not count (unit). The control stays Red: a chosen color is never replaced by the default | – | Medium |
| TC-CAT-011 | Color must be one of the palette | AC9 | + / − | EP | Unit, API | All 12 palette colors; `#2e7d32` (lower case); no color; `#FFFFFF`, `red`, `#12345`, empty text | The 12 colors are accepted. `#2e7d32` is accepted and stored as `#2E7D32`. No color: the default (TC-CAT-010). The others: 400 with "Color is not valid." | R6 | Medium |
| TC-CAT-012 | Same name sent twice at the same moment | AC2 | + / − | EG | Integration, DB | Two parallel requests from one user: `Čaj` and `caj` | One gets 201, the other 409; exactly one row. Only a unique index on (user, normalized name) can guarantee this | R17 | Medium |
| TC-CAT-013 | Double click on Save creates one category | AC10 | + / − | EG | UI, API | Double click on Save for `Kindergarten` | One category, checked through the API; no duplicate-name message is shown to the user | R17 | Medium |

## US-CAT-03: Rename, archive, restore and delete a category

| ID | Title | Covers | Type | Technique | Level | Test data | Expected result | Risk | Priority |
|---|---|---|---|---|---|---|---|---|---|
| TC-CAT-014 | Rename a category with expenses | AC1 | + | – | API, UI | Food with 2 expenses; rename to `Groceries` | Both expenses show `Groceries` in the list and the details. Reports: Phase 1b. Planned until expenses exist | – | Medium |
| TC-CAT-015 | Rename follows the create rules; own name is not a duplicate | AC1, US-CAT-02/AC2, US-CAT-02/AC4, US-CAT-02/AC6 | + / − | EP | API | Categories Food and Fuel. Rename Food to `fuel`, to empty, to 31 characters; then to `FOOD`; then to `FOOD` again | `fuel`: 409 with the AC2 message. Empty and 31 characters: 400 with the AC4 and AC6 messages. Food is unchanged after each rejection. `FOOD`: 200, stored as `FOOD` (a change of case of its own name is allowed). The same name again: 200, no change | R6 | Medium |
| TC-CAT-016 | Rename to the name of an archived category | AC15 | − | EG | API, UI | Archived `Travel`; rename Food to `travel` | 409 with "You have an archived category with this name." No restore is offered on rename. Food is unchanged | R6 | Medium |
| TC-CAT-017 | Change the color of a category | AC12 | + / − | EP | API, UI | Food → Indigo; then Food → `#FFFFFF` | Indigo: 200, the list shows the new color; its expenses too (that part when expenses exist). `#FFFFFF`: 400 with the TC-CAT-011 message; the color stays Indigo | R6 | Medium |
| TC-CAT-018 | Category lifecycle without expenses | AC5, AC6 | + / − | ST | API, DB | Categories without expenses; the user always has other active categories. Transitions: active → archived → active; delete from active and from archived; rename and recolor an archived category. Invalid: archive an archived category, restore an active one, any operation on a deleted category | Valid transitions succeed; a deleted category is gone from the database. A renamed or recolored archived category stays archived. Archive or restore of a category already in that state: 204, no change. Deleted category: 404 | R7 | High |
| TC-CAT-019 | A category with expenses cannot be deleted | AC7 | + / − | ST | API, UI, DB | Category with one expense, active and then archived; control: the same category after the expense is deleted | With the expense, in both states: 409 with "This category has expenses. Archive it instead."; for the active one the form offers Archive; the category and the expense are unchanged. After the expense is deleted, the category can be deleted. Planned until expenses exist | R7 | High |
| TC-CAT-020 | Archived category is not offered for new expenses | AC2, AC5 | + / − | ST | API, UI | Categories Food (active) and Travel (archived); then Travel restored | Categories for a new expense: Travel is missing; after the restore, it is offered. UI part when the expense form exists | – | Medium |
| TC-CAT-021 | Archived category stays on old expenses and in filters | AC3 | + | – | API, UI | Travel with 2 expenses, then archived | Both expenses still show Travel. The category filter of the expense list offers Travel, marked as archived, and filtering by it returns both expenses. Reports: Phase 1b. Planned until expenses exist | R7 | High |
| TC-CAT-022 | Editing an expense keeps its archived category | AC4 | + / − | DT | API, UI | Expense in Travel, then Travel archived. Edit the amount; control: change the category to another archived category | Amount change: saved, the category is still Travel. The form shows Travel as the selected category even though it is not offered for new expenses. Change to another archived category: 400 with "This category is archived." (US-EXP-03/AC8). Planned until expenses exist | R7 | High |
| TC-CAT-023 | The last active category cannot be archived | AC8, AC16 | + / − | ST, BVA | API, UI | User with 2 active categories (others archived or deleted). Archive one (control), then the other | First: 204. Second: 409 with "At least one category must stay active."; it stays active | R6 | Medium |
| TC-CAT-024 | The last active category cannot be deleted | AC9, AC16 | + / − | ST, DT | API, UI | One active category and one archived category, both without expenses. Delete the active one; then delete the archived one (control) | Active: 409 with the TC-CAT-023 message; nothing is deleted. Archived: 204 (it is not active, so the rule does not apply) | R6 | Medium |
| TC-CAT-025 | The last two active categories archived at the same moment | AC8 | − | EG | Integration, DB | User with exactly 2 active categories; two parallel archive requests, one for each | One gets 204, the other 409; exactly one category stays active. A check followed by a separate update would let both pass | R6 | Medium |
| TC-CAT-026 | A deleted category does not block its name | AC10 | + | – | API | Delete Travel (no expenses); create `Travel` | 201; a new category | – | Medium |
| TC-CAT-027 | An archived category blocks its name and is offered for restore | AC11 | + / − | – | API, UI | Archive Travel; create `travel`; click Restore in the message | 409 with "You have an archived category with this name. Restore it instead?" After Restore: Travel is active with its original name `Travel` and color, and no new category was created | R6 | Medium |
| TC-CAT-028 | Deleting the last active category that has expenses | AC7, AC9, AC16 | − | DT | API, UI | One active category with expenses; the others archived | 409 with the TC-CAT-023 message, and no Archive offer, because archiving is not allowed either; the last-active rule is checked first | R6 | Medium |
| TC-CAT-029 | Delete asks for confirmation | AC13 | + / − | – | UI | Category without expenses; delete and cancel, then delete and confirm | Cancel: the category stays (checked through the API). Confirm: it is deleted | R7 | High |
| TC-CAT-030 | Category list status filter | AC14 | + / − | EP | API, UI | Food (active), Travel (archived) | Active (default): Food only. Archived: Travel only. All: both, Travel marked as archived. API: `status` is `active`, `archived` or `all`; another value: 400 with "Status must be active, archived or all." | – | Medium |

## US-AUTH-04: Categories of another user

| ID | Title | Covers | Type | Technique | Level | Test data | Expected result | Risk | Priority |
|---|---|---|---|---|---|---|---|---|---|
| TC-CAT-031 | Category list contains only the user's own categories | US-AUTH-04/AC3 | + / − | – | API | Users A and B; each adds one custom category | A sees A's 10 categories; B sees B's 10 | R2 | High |
| TC-CAT-032 | Another user's category cannot be changed | US-AUTH-04/AC4 | + / − | DT | API, DB | User A does each category operation on A's own category (control), then on B's: rename, recolor, archive, restore, delete | Own category: success. B's category: 404 for each, and it is unchanged in the database | R2 | High |

## Accessibility

| ID | Title | Covers | Type | Technique | Level | Test data | Expected result | Risk | Priority |
|---|---|---|---|---|---|---|---|---|---|
| TC-CAT-033 | Category pages pass the automatic accessibility check | – (test plan, R12) | + | – | UI | Category list (each status), new category form with the color choice, the delete question, the archived-name message with Restore, a category that cannot be deleted | No axe violations of the WCAG 2.1 AA rules. Every color choice has an accessible name (the color name), so the color is not given by color alone | R12 | Low |

**Decision table "category state × action"** (test plan, section 5.2). Each cell is covered by TC-CAT-018, 019, 021, 023, 024 or 028:

| State of the category | Rename or recolor | Archive | Restore | Delete |
|---|---|---|---|---|
| Active, no expenses, other active categories exist | 200 | 204 | 204, no change | 204 (after the confirmation in the UI) |
| Active, with expenses, other active categories exist | 200 | 204 | 204, no change | 409 "This category has expenses. Archive it instead." |
| The last active one, no expenses | 200 | 409 "At least one category must stay active." | 204, no change | 409 "At least one category must stay active." |
| The last active one, with expenses | 200 | 409 "At least one category must stay active." | 204, no change | 409 "At least one category must stay active.", no Archive offer |
| Archived, no expenses | 200, stays archived | 204, no change | 204 | 204 |
| Archived, with expenses | 200, stays archived | 204, no change | 204 | 409 "This category has expenses. Archive it instead." |
| Deleted | 404 | 404 | 404 | 404 |

**Notes:**
- **Lowest level first.** Name, color and default-color rules (TC-CAT-008, 010, 011) and the sort order (TC-CAT-003) are checked with many values as unit tests. The API and the form check one or two values to prove that the rule is wired in.
- **Predefined categories are part of the code, not a migration seed.** The list lives in Core (like the bank catalog) and is copied to the user in the same transaction as the registration. The migration copies it once for users that already exist (TC-CAT-004). The copy skips a predefined name the user already has (compared like AC2 of US-CAT-02), so it never creates a duplicate. Before this migration no user can have categories, so TC-CAT-004 reaches that case by running the SQL of the copy a second time. Every user owns their copy (US-CAT-01 notes), so there is no global category table.
- **Sort order is done in the API, not in SQL,** so the same rule applies everywhere and can be unit tested. Sorting by our own language (C, Č and Ć as separate letters) comes with localization in Phase 5.
- **Colors are not unique.** The palette has 12 colors, and with more categories they repeat. The color is a visual aid; the name identifies the category.
- **Names are unique among active and archived categories** of one user, compared without case, diacritics and surrounding spaces, with the same normalization as the expense search (US-EXP-04/AC10). People often type without diacritics, so `Caj` and `Čaj` would otherwise become two categories that look the same in filters and reports. The name is stored exactly as entered. Both rules are backed by a unique index, which TC-CAT-012 checks with parallel requests.
- **"At least one active category"** (AC8, AC9) is checked inside a transaction that locks the user's categories, so two parallel requests cannot both pass (TC-CAT-025).
- **Archive and restore are idempotent,** as for accounts: archiving an archived category or restoring an active one returns 204 and changes nothing, so a repeated request (double click, two tabs, retry after a timeout) gives the same result as one request (TC-CAT-018).
- **API status codes** follow the accounts: 201 created; 200 for a change (name, color); 204 for delete, archive and restore; 400 for invalid input; 404 for a category that does not exist, was deleted, or belongs to another user; 409 for a conflict with existing data (duplicate name, archived name, category with expenses, last active category).
- **Dependencies on expenses (US-EXP):**
  - Planned: TC-CAT-014, 019, 021, 022 and 028.
  - Part with expenses later: TC-CAT-005 and 020 (the expense form) and TC-CAT-017 ("its expenses too").
  - UI part of TC-CAT-009 is not automated yet.
  - Until expenses exist, TC-CAT-033 shows the state "a category that cannot be deleted" with a replaced API answer (the request is intercepted in the test), as TC-ACC-075 does.
- **Existing tests that grow automatically:** TC-AUTH-027 (the `/categories` page) and TC-AUTH-028 (the new endpoints, including `{id}`). TC-AUTH-013 (a new user gets exactly the predefined categories) is automated with this feature. TC-AUTH-032 (an expense with another user's category) is automated with expenses.
- **No smoke test in this area.** The smoke set is sign-in and adding an expense. Adding an expense needs a category, so TC-CAT-001 is checked indirectly by the smoke test of adding an expense.

