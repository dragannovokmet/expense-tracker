# Export

**Phase:** 1b
**Status:** Implemented
**Related risks:** R2 (data of another user), R6 (validation gaps), R8 (incomplete results), R9 (CSV content), R17 (double submit)

---

### US-CSV-01: Export expenses to a CSV file

**As a** user
**I want** to export my expenses to a file
**so that** I can work with them in Excel and keep a copy

**Acceptance criteria**

| ID | Given | When | Then |
|---|---|---|---|
| AC1 | I have expenses | I click Export on the expense list | A file `expenses-2026-12-17.csv` is downloaded (today's date in my time zone), with a header row and one row per expense |
| AC2 | The list is filtered, searched and sorted, and has several pages | I export | The file has all expenses that match, from all pages, in the order of the list |
| AC3 | – | I open the file | The columns are Date, Amount, Currency, Category, Payment method, Account, Card, Merchant, Description, Note, Group |
| AC4 | I have an expense of 35.58 KM on 11 November 2026 at 14:05 | I export | The row has `2026-11-11 14:05`, `35,58` and `BAM` |
| AC5 | An expense has "Čišćenje, đubrivo, žito, šećer" in its description | I open the file in Excel | All letters are correct |
| AC6 | A text has a semicolon, a quotation mark or a line break | I export | The text stays in one column of one record, and is the same when the file is read back (except the apostrophe of AC7) |
| AC7 | A text starts with `=`, `+`, `-`, `@`, a tab or a line break | I export | The value starts with an apostrophe (`'=1+1`), so Excel shows it as text and does not run it |
| AC8 | No expenses match the filters | I export | The file has only the header row |
| AC9 | User B has expenses that match my filters | I (user A) export | The file has only my expenses |
| AC10 | The server cannot make the file | I click Export | I see "Could not export the expenses. Try again." and no file is downloaded |
| AC11 | I have an expense for each payment method, one of them with the card "Visa" ending in 4821 | I export | The payment methods are written as on the page: `Cash`, `Card`, `Mobile wallet`, `Online account`, `Bank transfer`, `Other`. The card is `Visa ****4821` |
| AC12 | An expense has no account, card, merchant, description, note or group | I export | The fields are empty, and the row still has 11 columns |
| AC13 | Expenses have the amounts 5, 1000 and 999999.99 | I export | They are written `5,00`, `1000,00` and `999999,99`: always two decimals and no thousands separator |
| AC14 | A filter field was changed but the list was not: the value is not applied yet, or it is not valid (US-EXP-04/AC24) | I export | The file has the expenses of the list on the screen |
| AC15 | – | I click Export twice quickly | One file is downloaded |
| AC16 | It is 00:30 on 1 December 2026 in my time zone (still 30 November in UTC) | I export | The file is `expenses-2026-12-01.csv` |
| AC17 | – | An API request exports with a filter, search or sorting that is not valid | It is rejected with status 400 and the message of the expense list (US-EXP-04/AC19), and there is no file |
| AC18 | An expense is in the group "Basket" | I export | The Group column of its row has `Basket` |
| AC19 | The list is still loading, or could not be loaded | I try to click Export | Export is disabled. It can be clicked when the list is shown, also an empty one |

**Risks:** R2, R6, R8, R9, R17
**Notes:**
- Format (decided 2026-12-17): UTF-8 with BOM, separator `;`, decimal comma, no thousands separator, so that Excel with the regional settings used in BiH can open it with a double click.
- AC3: an account number is never exported, only the name of the account. A card is its name and last 4 digits.
- AC7: amounts are always positive, so a leading `-` never belongs to a number. A category, account or group name can also start with such a character, so the rule applies to every text column.
- Import of a CSV file is Phase 4.
- AC7: spaces, tabs and line breaks around merchant, description and note are removed when an expense is saved, so a saved text cannot start with a tab or a line break. The rule still covers them, for texts that will come from an import (Phase 4).
- AC6 and AC7: the apostrophe is added first, then the text is quoted (`=1;2` becomes `"'=1;2"`).
- AC8: Export is offered also when the list is empty.
- AC10: an error answer and a lost connection give the same message, and so does a file that the browser cannot save.
- AC14: the file is of the list on the screen at the moment of the click. A filter that is applied while the file is being made does not change it, and the message of a failed export still appears. A message already shown is removed when the list is loaded again.
- AC4: the date is the local date and time of the expense, without the offset.
- AC6: each record ends with CRLF. A line break inside a text is written as it was entered.
- AC16: the server names the file, by the local date of its clock.
- AC3: archived categories, accounts and cards are written with their name, without a mark.
- API: `GET /api/expenses/export` takes the filters, search and sorting of the expense list. The page and the page size are not used, and neither is `noGroup`, which only serves adding expenses to a group (US-GRP-02/AC10).
- AC11 to AC18 were added in the review before the test cases (ET15, 2026-12-21).
- AC14 was widened and AC19 added in the implementation planning (ET18, 2026-12-24): the file follows the list on the screen.
