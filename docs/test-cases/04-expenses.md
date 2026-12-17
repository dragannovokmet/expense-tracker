# Test Cases: Expenses

**User stories:** `docs/user-stories/04-expenses.md`
**Status:** Draft
**Related risks:** R1 (score 6), R2 (score 6), R3 (score 6), R7 (score 6), R13 (score 6), R19 (score 6), R11 (score 3), R6 (score 4), R8 (score 4), R17 (score 4), R20 (score 4), R18 (score 3), R12 (score 2)

**Time zone facts used below.** Every user's time zone in Phase 1a is `Europe/Sarajevo`; the server and CI run in UTC. Checked with .NET (`TimeZoneInfo`) outside the app:

| Local time (Sarajevo) | Offset | UTC | Note |
|---|---|---|---|
| 30 Nov 2026 23:59 | +01:00 | 30 Nov 2026 22:59 | Winter time |
| 1 Dec 2026 00:30 | +01:00 | 30 Nov 2026 23:30 | Local date is 1 Dec, UTC date is still 30 Nov |
| 29 Mar 2026 02:30 | – | – | Does not exist: clocks jump from 02:00 to 03:00 |
| 29 Mar 2026 23:59 | +02:00 | 29 Mar 2026 21:59 | First day of summer time |
| 25 Oct 2026 02:30 | +02:00 or +01:00 | 00:30 or 01:30 | Happens twice: clocks go back from 03:00 to 02:00. .NET picks +01:00 by default |
| 25 Oct 2026 23:59 | +01:00 | 25 Oct 2026 22:59 | Last day of the change to winter time |

**Accounts and cards used below** are the ones from `02-accounts.md`: `UC` (bank account in KM) with card `4821`, `IN` (bank account in KM) with card `1234`, and the online account `AirCash - KM`.

**Amounts in the API** are JSON numbers. A decimal comma exists only in the form (AC15); the API never receives text such as `"35,58"`.

---

## US-EXP-01: Add an expense

| ID | Title | Covers | Type | Technique | Level | Test data | Expected result | Risk | Priority |
|---|---|---|---|---|---|---|---|---|---|
| TC-EXP-001 | Add an expense; it is at the top of the list | AC2 | + | – | UI, API, DB | Amount `35.58`, category Food, the form defaults for the rest; the user has two older expenses | 201. The database has exactly 35.58. The new expense is the first row of the list | R1 | High (Smoke) |
| TC-EXP-002 | New expense form defaults | AC1 | + | – | UI | Open the form | Date is today in `Europe/Sarajevo` and time is now (to the minute), currency KM, payment method Card. The test computes "today" itself from the time zone, before and after opening the form, and accepts either date, so it cannot fail at midnight | – | Medium |
| TC-EXP-003 | All fields are saved and shown | AC3 | + | – | UI, API, DB | Merchant `Bingo`, description `Kasko osiguranje – Golf`, note of 1000 characters with line breaks and local letters, method Card, account `UC`, card `4821` | Every value is stored exactly (DB) and shown in the expense details; line breaks in the note are kept | R20 | Medium |
| TC-EXP-004 | Amount boundaries | AC4, AC5, AC6, AC7 | + / − | BVA | Unit, API, UI | `-5`, `-0.01`, `0`, `0.01`, `999999.99`, `1000000.00`. API: `0`, `0.01`, `999999.99`, `1000000.00`. Form: `0` and `0.01` | `0.01` and `999999.99` are accepted and stored exactly. `0` and negative: "Amount must be greater than 0." `1000000.00`: "Amount can be at most 999,999.99." API: 201 and 400, no row for a rejection | R1 | High |
| TC-EXP-005 | A third decimal is rejected by the API, never rounded | AC8 | + / − | BVA, EG | Unit, API, DB | Create with `10.555`, `10.554` (would round down), `10.556` (would round up). Edit an expense of `10.55` to `10.555`. Controls: `10.55`; `35.580` as a JSON number (not the text of the form, see TC-EXP-018) | The three values: 400 with "Amount can have at most 2 decimals."; no row is created. The edit: 400, the stored amount is still 10.55. `10.55`: 201. `35.580`: 201, stored as 35.58 (a trailing zero is not a third decimal) | R19 | High |
| TC-EXP-006 | Date in the future, at the end of a local day | AC9, AC10, AC19 | + / − | BVA | Unit, Integration | Clock (`FakeTimeProvider`) at 30 Nov 2026 23:59 local: expenses at 30 Nov 23:59 and 1 Dec 00:00. Clock at 30 Nov 2026 10:00: an expense at 30 Nov 15:00 | 30 Nov 23:59: accepted. 1 Dec 00:00: "Date cannot be in the future." 15:00 the same day: accepted, because the rule is about the local date (AC19) | R3 | High |
| TC-EXP-007 | Just after local midnight, when the UTC date is still the day before | AC9, AC10 | + / − | EG | Unit, Integration | Clock at 1 Dec 2026 00:30 local (30 Nov 23:30 UTC): an expense at 1 Dec 00:10; an expense on 2 Dec | 1 Dec: accepted (a rule that uses the UTC date would reject it). 2 Dec: rejected | R3 | High |
| TC-EXP-008 | Days when daylight saving time starts and ends | AC9, AC10 | + / − | BVA | Unit, Integration | Clock at 29 Mar 2026 23:59 local (+02:00): expenses on 29 Mar and 30 Mar. Clock at 25 Oct 2026 23:59 local (+01:00): expenses on 25 Oct and 26 Oct | 29 Mar and 25 Oct: accepted. 30 Mar and 26 Oct: rejected | R3 | High |
| TC-EXP-009 | A local time that does not exist or happens twice | AC20 | + / − | EG | Unit, API, DB | 29 Mar 2026 02:30; 25 Oct 2026 02:30; control: 29 Mar 2026 03:00. API only: `2026-03-29T03:00+02:00` (with an offset) and `not a date` | 29 Mar 02:30: 400 with "This time does not exist in your time zone because of the daylight saving time change." 25 Oct 02:30: accepted and stored with +02:00 (the first of the two, summer time), shown as 02:30. 03:00: accepted with +02:00. A value with an offset and a text that is not a date: 400 with "Date is not valid." (US-EXP-01/AC20 note) | R3 | High |
| TC-EXP-010 | A date in the future through the API, with the real clock | AC10 | + / − | – | API | Yesterday at 12:00 (control); the day after tomorrow at 12:00 | Yesterday: 201. The day after tomorrow: 400 with the AC10 message. Two days ahead, not tomorrow, so the test cannot fail around midnight | R3 | High |
| TC-EXP-011 | Category is required | AC11 | + / − | – | UI, API | No category; control: Food | "Category is required."; API: 400, no row. With Food: saved | R6 | Medium |
| TC-EXP-012 | Maximum length of merchant, description and note | AC12 | + / − | BVA | Unit, API, UI | Merchant and description: 100 and 101 characters; note: 1000 and 1001. Local letters at the boundary (`č` as character 100). Merchant of spaces only. Merchant with a line break and a tab (accepted, any characters are allowed) | 100 and 1000: accepted. 101: "Merchant can have at most 100 characters." / "Description can have at most 100 characters."; 1001: "Note can have at most 1000 characters." Spaces only: stored as empty (no merchant). Form: typing stops at the limit | R6 | Medium |
| TC-EXP-013 | Double click on Save creates one expense | AC13 | + / − | EG | UI, API | Double click on Save for `35.58`, Food | One expense, checked through the API. The API cannot stop this, because two identical expenses are allowed (two coffees of 2 KM on the same day), so the form is the only protection | R17 | Medium |
| TC-EXP-014 | An expense in a foreign currency stays in that currency | AC14 | + / − | EP | API, UI, DB | `15` EUR; one expense in each of KM, EUR, USD, CAD; `GBP`; an EUR expense paid from the KM account `UC` | Stored with its own currency and amount, never converted (EUR 15.00). `GBP`: 400 with "Currency is not supported." An EUR expense on a KM account is accepted (a card payment abroad) | R13 | High |
| TC-EXP-015 | Decimal comma and decimal point | AC15 | + / − | EP | Unit, UI, DB | `35,58`, `35.58`, ` 35,58 `, `35,5`, `35` | All accepted; stored as 35.58, 35.58, 35.58, 35.50 and 35.00 | R19 | High |
| TC-EXP-016 | A third decimal cannot be typed | AC16 | − | BVA | UI | Type `10.55` then `9`; type `10,55` then `9` | The field still shows `10.55` / `10,55` | R19 | High |
| TC-EXP-017 | A pasted third decimal is reported, not cut | AC17 | + / − | EG | UI, API | Paste `10.555`, click Save; then correct to `10.55` and save | First: "Amount can have at most 2 decimals." next to the field, and no expense is created (checked through the API). After the correction: saved as 10.55 | R19 | High |
| TC-EXP-018 | A thousands separator is never misread | AC18 | − | EG | Unit, UI | `1.234`, `1,234`, `1.000`, `1,000`, `1 000`, `1.234,56`, `1,234.56`, `1 234,56`; control: `1000` | `1.234`, `1,234`, `1.000` and `1,000`: "Amount can have at most 2 decimals." (three digits after the separator, also when the value is 1). `1.234,56`, `1,234.56`, `1 000` and `1 234,56`: "Amount is not a valid number." (more than one separator, or a space inside the number). Never stored as 1234, 1.23, 1.00 or 1234.56. `1000`: accepted | R19 | High |
| TC-EXP-019 | Text that is not an amount | AC21 | − | EG | Unit, UI | `abc`, `35..5`, `35,5,1`, `1e3`, `+5`, `٣٥` (Arabic digits), `.5`, `35.`, empty | Empty: "Amount is required." The others: "Amount is not a valid number." | R19 | High |
| TC-EXP-020 | The API has no defaults: required fields | AC22 | + / − | EP | API | A valid request (control), then the same request without amount, currency, date, category or payment method, one at a time; payment method `Crypto` | Control: 201. Each missing field: 400 with "<Field> is required." `Crypto`: 400 with "Payment method is not valid." No row for a rejection | R6 | Medium |
| TC-EXP-021 | An archived category, account or card cannot be used for a new expense | AC23 | + / − | DT | API | Archived category Travel; archived account `IN`; archived card `4821` on the active account `UC`. Control: the active ones | Each archived one: 400 with "This category is archived." / "This account is archived." / "This card is archived." Control: 201. The form never offers them (US-CAT-03/AC2, US-ACC-04/AC7, US-ACC-03/AC13) | R20 | Medium |

## US-EXP-02: Payment method and account

| ID | Title | Covers | Type | Technique | Level | Test data | Expected result | Risk | Priority |
|---|---|---|---|---|---|---|---|---|---|
| TC-EXP-022 | A cash expense has no account | AC1, AC5, AC14 | + / − | DT | UI, API, DB | Form: choose Cash. Form: choose `UC` and `4821`, then switch to Cash and save. API: Cash with `UC` | Form: account and card are empty and disabled. After the switch: saved without account and card (DB). API: 400 with "A cash expense cannot have an account or a card." | R20 | Medium |
| TC-EXP-023 | Card or mobile wallet: an account and one of its cards | AC2 | + / − | DT | UI, API | Card and Mobile wallet; account `UC` | The card list shows only the active cards of `UC` (`4821`), not those of `IN`. Saved with `UC` and `4821` | R20 | Medium |
| TC-EXP-024 | Paid by card without an account or a card | AC3, AC12 | + | DT | API, UI | Card, no account, no card; then edit only the amount | Accepted. After the edit, still no account and no card; nothing is guessed | R20 | Medium |
| TC-EXP-025 | Online account paid from its balance | AC4 | + | DT | API | Online account, `AirCash - KM`, no card | Accepted; charged to AirCash | R20 | Medium |
| TC-EXP-026 | PayPal passes the payment to a bank card | AC7 | + | DT | API | Online account, account `UC`, card `4821` | Accepted; charged to `UC` and `4821` | R20 | Medium |
| TC-EXP-027 | Bank transfer: only bank accounts and no card | AC8, AC14 | + / − | DT | UI, API | Form: Bank transfer. API: Bank transfer with `UC` (control), with `AirCash - KM`, with `UC` and `4821` | Form: only bank accounts are offered and there is no card field. API: `UC` 201; the other two: 400 with "A bank transfer must be from a bank account and cannot have a card." | R20 | Medium |
| TC-EXP-028 | Other: account and card are optional | AC9 | + | DT | API | Other with `UC` and `4821`; Other with nothing | Both accepted | R20 | Medium |
| TC-EXP-029 | Choosing a card sets its account | AC10, AC13 | + | DT | UI, API, DB | Form: choose card `4821` first. API: card `4821` without an account | Form: account `UC` is set. API: 201, stored with `UC` | R20 | Medium |
| TC-EXP-030 | A card of another account is rejected | AC11 | − | EG | API, DB | Account `UC` with card `1234` (of `IN`), on create and on edit | 400 with "The card does not belong to the selected account."; nothing is created or changed | R20 | Medium |
| TC-EXP-031 | Decision table: payment method × account type × card | AC1, AC2, AC3, AC4, AC7, AC8, AC9, AC10, AC11, AC13, AC14 | + / − | DT | Unit, API | All combinations of 6 methods × account (none, bank, online) × card (none, of the account, of another account) | Each combination gives the result of its row in the table in the notes. Unit: every row. API: one row per outcome (accepted, each rejection message) | R20 | Medium |

## US-EXP-03: Edit and delete an expense

| ID | Title | Covers | Type | Technique | Level | Test data | Expected result | Risk | Priority |
|---|---|---|---|---|---|---|---|---|---|
| TC-EXP-032 | Edit the amount | AC1 | + | – | UI, API, DB | `35.58` → `36.58` | The list and the database show 36.58 | R1 | High |
| TC-EXP-033 | Edit follows the create rules | AC2 | − | EP | API, UI | One value per rule: `0`, `10.555`, the day after tomorrow, no category, merchant of 101 characters | Each: 400 with the US-EXP-01 message; the expense is unchanged | R6 | Medium |
| TC-EXP-034 | Delete asks for confirmation; cancel keeps the expense | AC3, AC4 | + / − | ST | UI, API, DB | Delete and cancel; then delete and confirm | Cancel: unchanged (API). Confirm: gone from the list and the database | – | Medium |
| TC-EXP-035 | Edit keeps an archived account and card; a change to an archived one is rejected | AC5, AC8 | + / − | DT | API, UI | Expense with `UC` and `4821`; then `UC` archived. Edit the amount; then change the account to the archived `IN`. Second expense, set up on its own: active `IN` without a card, card `1234` archived; change the card to `1234`. Category: TC-CAT-022 | Amount change: saved; account and card are still `UC` and `4821`, and the form shows them as selected. Change to `IN`: 400 with "This account is archived." Change to `1234`: 400 with "This card is archived." The expense is unchanged after each rejection | R20 | Medium |
| TC-EXP-036 | Two tabs: the second save is rejected | AC6 | + / − | EG | UI, API, DB | Two browser contexts with the same expense. Tab 1: amount → 36.58, save. Tab 2: description → `Kasa`, save. API: PUT with an old version; PUT without a version | Tab 2: "This expense was changed in the meantime. Reload it." (409); the database has 36.58 and the old description. API: old version 409; no version 400 | R18 | Low |
| TC-EXP-037 | Delete of an expense that no longer exists | AC7 | + / − | EG | UI, API | Delete in tab 1; then delete in tab 2. API: DELETE twice | Tab 2: "This expense no longer exists." and the list is refreshed. API: 204, then 404; never 500 | R18 | Low |
| TC-EXP-038 | After the last expense is deleted, its category and account can be deleted | AC3 | + / − | ST | API, DB | Category Kindergarten and account `IN`, each with one expense. Delete both: 409. Delete the expense. Delete both again | First: 409 for both (US-CAT-03/AC7, US-ACC-04/AC6). After the expense is deleted: 204 for both. Links US-CAT-03/AC6 and US-ACC-04/AC5 | R7 | High |
| TC-EXP-039 | An expense is deleted even if it was changed in another tab | AC9 | + | EG | API | Expense edited (new version); then DELETE | 204: delete does not check the version | R18 | Low |

## US-EXP-04: Expense list with filters, search, sorting and paging

| ID | Title | Covers | Type | Technique | Level | Test data | Expected result | Risk | Priority |
|---|---|---|---|---|---|---|---|---|---|
| TC-EXP-040 | Default order and page size | AC1 | + | – | API, UI | 3 expenses on different dates, created in a different order | Newest date first; page size 20 | R8 | Medium |
| TC-EXP-041 | Last page boundary | AC2, AC3 | + / − | BVA | API, UI | 20 expenses; then a 21st | 20: one page, no next page. 21: page 1 has 20, page 2 has 1 (the oldest) | R8 | Medium |
| TC-EXP-042 | Page size and page number | AC4, AC19 | + / − | EP, BVA | API, UI | Sizes 50 and 100; then 10, 0, 101, -1. Page 0 and -1; a page after the last | 50 and 100: that many per page. Other sizes: 400 with "Page size must be 20, 50 or 100." Page 0 or -1: 400 with "Page must be 1 or greater." A page after the last: empty items and the correct total count, not an error | R8 | Medium |
| TC-EXP-043 | Period filter includes the first and the last day, by local date | AC5, AC19 | + / − | BVA | API | Expenses at 31 Oct 23:59, 1 Nov 00:30 (31 Oct in UTC), 30 Nov 23:59, 1 Dec 00:00 local. Period 1–30 Nov. Then period 30 Nov – 1 Nov | 1–30 Nov: exactly the middle two. Reversed period: 400 with "The start of the period cannot be after its end." | R3 | High |
| TC-EXP-044 | Category filter, also with an archived category | AC6 | + / − | EP | API, UI | Expenses in Food, Fuel and Travel (archived). Filter Food; Food + Travel | Food: only Food. Food + Travel: both, including the archived category (US-CAT-03/AC3) | R8 | Medium |
| TC-EXP-045 | Payment method filter | AC7 | + / − | EP | API | One expense per method; filter Cash; Card + Mobile wallet | Only the chosen methods | R8 | Medium |
| TC-EXP-046 | Amount filter includes both ends | AC8, AC19 | + / − | BVA | API | 9.99, 10.00, 50.00, 50.01; filter 10–50. Then 50–10 | 10.00 and 50.00 only. Reversed: 400 with "The minimum amount cannot be greater than the maximum amount." | R8 | Medium |
| TC-EXP-047 | Search in merchant, description and note | AC9, AC19 | + / − | EP, BVA | API, UI | `Bingo` as merchant, `bingo kartica` in the description, `BINGO` in the note of a third expense, `Konzum` (control); search `bingo`. Search of 100 and 101 characters | The three Bingo expenses; not Konzum. 100 characters: 200 (no results). 101: 400 with "Search can have at most 100 characters." | R8 | Medium |
| TC-EXP-048 | Search ignores diacritics; `đ` matches `d` and `dj` | AC10 | + / − | EP | Unit, API | `Čišćenje` found by `cisc`, `čišć`, `CISC`. `Đurđevak` found by `durdevak` and `djurdjevak`, and `Djurdjevak` by `đurđ`. Control: `Konzum` is not found by any of them | Found as described; the control is not found. Unit: the normalization on its own | R8 | Medium |
| TC-EXP-049 | Search treats special characters as text | AC20 | + / − | EG | API | Merchants `Popust 50%`, `Popust 500`, `a_b`, `axb`, `O'Brien`; search `50%`, `a_b`, `O'Brien`, `[a]` | `50%`: only `Popust 50%`. `a_b`: only `a_b`. `O'Brien`: found. `[a]`: nothing, and no error. In SQL `%` and `_` are wildcards, so without escaping they would match more | R8 | Medium |
| TC-EXP-050 | Sorting is correct and stable with equal values | AC11 | + / − | EG | API | 25 expenses with the same date and amount; read pages 1 and 2 (size 20). Then sort by amount ascending and descending, and by date | Every expense appears exactly once over the two pages. Amount and date orders are correct; equal values keep the creation order (the order of creation when sorted ascending, the reverse when descending, so the newest of two equal dates is on top in the default list) | R8 | Medium |
| TC-EXP-051 | Combined filters | AC12 | + / − | EP (pairwise) | API | Pairwise combinations of period × category × payment method × account × search × sorting, with expenses that match all filters and expenses that miss exactly one | Only the expenses that match every filter | R8 | Medium |
| TC-EXP-052 | No results | AC13 | + / − | – | UI | A filter that matches nothing; then Clear filters | "No expenses found."; after Clear, all expenses again | R8 | Medium |
| TC-EXP-053 | Totals per currency over all filtered expenses | AC14 | + / − | EP | API, UI | 21 expenses in KM summing to 250.00 (2 pages) and one of EUR 15.00 | "KM 250.00 · EUR 15.00", on page 1 too; the total includes the expense on page 2 and never adds KM and EUR | R13 | High |
| TC-EXP-054 | "No account" filter | AC15 | + / − | EP | API, UI | Expenses with `UC`, with Cash, and by card without an account; filter "No account" | The Cash expense and the card expense without an account | R8 | Medium |
| TC-EXP-055 | Account filter, also with an archived account | AC16 | + / − | EP | API, UI | Expenses with `UC`, `IN` and none; then `IN` archived. Filter `UC`; `UC` + `IN`; `UC` + No account | Only the chosen accounts; with "No account", also the expenses without one. The archived `IN` is offered in the filter, marked as archived, and its expenses are found | R8 | Medium |
| TC-EXP-056 | A changed filter goes back to page 1 | AC17 | + / − | ST | UI | 45 expenses; open page 3; change the category filter, then the search, then the sorting | After each change: page 1. Control: moving between pages keeps the filter | R8 | Medium |
| TC-EXP-057 | Only the user's own expenses and totals | AC18 | + / − | – | API | Users A and B with expenses that match the same filter and search | A sees only A's expenses, and A's totals include only A's amounts | R2 | High |
| TC-EXP-058 | A list that cannot be loaded | AC22 | + / − | EG | UI | The server answers the list request with an error (intercepted); then it works again | "Could not load the expenses. Try again." and a Try again button, not "No expenses found." After Try again, the list is shown and the message is gone (as TC-ACC-080) | R8 | Medium |
| TC-EXP-059 | Deleting the only expense on the last page | AC21 | + / − | ST | UI | 21 expenses; open page 2 and delete its only expense. Control: 22 expenses, delete one of the two on page 2 | The list shows page 1 with 20 expenses, not an empty page or "No expenses found." Control: page 2 stays open with the remaining expense | R8 | Medium |
| TC-EXP-061 | A user without expenses sees an invitation, not "No results" | AC23 | + / − | – | UI | A new user with no expenses; then the same user after adding one expense, and a filter that matches nothing | New user: "No expenses yet." and an Add expense button, no "No expenses found." After adding one: the expense is listed and "No expenses yet." is gone. With a filter that matches nothing: "No expenses found." (TC-EXP-052), not "No expenses yet." | R8 | Medium |
| TC-EXP-062 | A filter amount that could be misread is rejected | AC24 | + / − | EP, EG | Unit, UI | Accepted: `10`, `10,5`, `10.55`, ` 10,55 `, `0`; empty. Rejected: `1,000`, `1.000`, `10.555`, `1.234,56`, `1 000`, `abc`, `-5`, `1e3`, `.5`. UI: expenses of 10.00, 10.50 and 20.00; minimum `10,5`; then `1,000`, `1.000`, `abc`, `1.234,56` | Accepted values: no message; the minimum `10,5` shows 2 of 3 expenses. `1,000`, `1.000`, `10.555`: "Amount can have at most 2 decimals." The others: "Amount is not a valid number." The list does not change when a value is rejected | R19 | Medium |
| TC-EXP-063 | The list keeps its buttons and the focus while a page loads | AC25 | + / − | – | UI | 41 expenses (3 pages). Enter on Next (focus set by keyboard). Then a double click on Next with the answer of the server slowed down (intercepted) | Page 2 of 3, the Next button has the focus and the results are no longer busy. Double click: page 2 of 3, not page 3 | R12 | Medium |
| TC-EXP-064 | A user who signs in after the session ended does not inherit the filters | AC26 | + / − | ST | UI | User A searches for text that matches nothing ("No expenses found."). The session cookie of A is removed and the page asks the server again (Apply filters): the sign-in page opens. User B (one expense) signs in without a reload | B sees their expense, not "No expenses found.", and the search field is empty | R11 | Medium |

## Accessibility

| ID | Title | Covers | Type | Technique | Level | Test data | Expected result | Risk | Priority |
|---|---|---|---|---|---|---|---|---|---|
| TC-EXP-060 | Expense pages pass the automatic accessibility check | – (test plan, R12) | + | – | UI | Expense list with filters and totals, an empty result, the new expense form with validation messages, the details, the delete question, the "changed in the meantime" message | No axe violations of the WCAG 2.1 AA rules. Every form field has a label | R12 | Low |

**Decision table for TC-EXP-031** (A = accepted, ✗ = rejected with the named message):

| Payment method | No account | Bank account | Online account | Card of the account | Card of another account |
|---|---|---|---|---|---|
| Cash | A | ✗ cash | ✗ cash | ✗ cash | ✗ cash |
| Card, Mobile wallet | A | A | A | A | ✗ card does not belong |
| Online account | A | A (PayPal to a card) | A | A | ✗ card does not belong |
| Bank transfer | A | A | ✗ bank transfer | ✗ bank transfer | ✗ bank transfer |
| Other | A | A | A | A | ✗ card does not belong |

A card without an account is accepted for every method that allows a card; the account is taken from the card (AC10, AC13).

**Notes:**
- **Lowest level first.** Amount parsing and rules (TC-EXP-004, 005, 015, 018, 019), the date rule (TC-EXP-006 to 009), text lengths (TC-EXP-012), the payment table (TC-EXP-031) and the search normalization (TC-EXP-048) are tested with many values as unit tests. The API and the form check one or two values to prove that the rule is wired in.
- **Date rules need a controlled clock.** The API and UI tests run against a started app with the real clock, so the boundary cases (TC-EXP-006 to 008) are integration tests with `FakeTimeProvider`. The API test TC-EXP-010 uses values far from the boundary, so it cannot fail at midnight.
- **Storage of the date.** The expense date is stored as `datetimeoffset` (local time with its offset, for example `2026-11-30 23:59 +01:00`). Sorting uses the moment in time; the local date (for filters and reports) comes from the local part.
- **Independent oracle.** The time zone table was produced with .NET outside the app. Expected amounts, messages and totals are written by hand from the ACs.
- **Search.** Text and search term go through the same normalization (lower case, no diacritics, `đ` → `d`, `dj` → `d`). A side effect: a real `dj` in a word matches `d` too (`Djelo` is found by `delo`); accepted, because it only adds a result and never hides one. Category and account names use the same rule (US-CAT-02/AC2, US-ACC-01/AC14).
- **A page after the last** is not an error in the API (TC-EXP-042): it can be requested directly, or appear after a delete. The list page then moves to the last page that has expenses (TC-EXP-059).
- **Order of answers for a change:** 404 first (no such expense, or another user's), then 400 for anything invalid (including a missing or unreadable version), and only then 409 for an old version. A request that is invalid and has an old version is 400 (checked before anything is saved); the conflict shows on the next try. A missing version gets "Version is required."; a version that cannot be read at all gets a general 400 from the framework.
- **Delete does not check the version** (TC-EXP-039). An expense is one row; the version is only a stamp on that row, changed by every save, and no history is kept. Delete removes the row, whatever its current values.
- **Double submit.** The API cannot recognize a repeated request, because two identical expenses are allowed. The form is the only protection in Phase 1 (TC-EXP-013). An idempotency key for repeated requests is a candidate for Phase 3, when the Android app may resend a request after a lost connection.
- **API status codes:** 201 created; 200 updated; 204 deleted; 400 invalid input; 404 for an expense that does not exist, was deleted, or belongs to another user; 409 when the expense was changed in the meantime.
- **Pairwise (TC-EXP-051):** all combinations of five filters and the sorting would be too many; pairwise selection covers every pair of filter values with far fewer tests (test plan, section 5.2).
- **Account test cases completed with this feature:** TC-ACC-046, 048, 051, 053, 055, 057, 060 (totals per account need reports, Phase 1b) and 061, and the UI parts of TC-ACC-047 and 059. TC-ACC-075 gets a real "account with expenses" instead of the replaced API answer.
- **Category test cases completed with this feature:** TC-CAT-014, 019, 021 and 022, and the UI parts of TC-CAT-005 and 020.
- **Foreign records in a request** (TC-AUTH-032): a category, account or card of another user, or one that does not exist, gets the same 400 ("Category is not valid.", "Account is not valid.", "Card is not valid."); the test also checks that both answers are equal.
- **Authentication test cases completed with this feature:** TC-AUTH-025 (full), TC-AUTH-030 to 032. TC-AUTH-027 (the `/expenses` page) and TC-AUTH-028 (the new endpoints) grow automatically. TC-AUTH-032 also gets user B's card.
- **US-EXP-02/AC6** (an archived account is not offered on the form) has no test case of its own: the UI parts of TC-ACC-059 (account) and TC-ACC-047 (cards) check it.
- **Numbering:** TC-EXP-061 was added last (2026-12-14, with US-EXP-04/AC23) but stays in the US-EXP-04 section, next to the other list test cases; TC-EXP-060 (accessibility) keeps its own section at the end. IDs are permanent, so the order of IDs in the file is not always ascending (as with TC-ACC-078 and 079).
- **Smoke:** TC-EXP-001 (add an expense and see it in the list) is in the smoke set (test plan, section 5.1).

