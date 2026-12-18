# Export

**Phase:** 1b
**Status:** Draft
**Related risks:** R2 (data of another user), R8 (incomplete results), R9 (CSV content)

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
| AC6 | A text has a semicolon, a quotation mark or a line break | I export | The text stays in one column of one record, and is the same when the file is read back |
| AC7 | A text starts with `=`, `+`, `-`, `@`, a tab or a line break | I export | The value starts with an apostrophe (`'=1+1`), so Excel shows it as text and does not run it |
| AC8 | No expenses match the filters | I export | The file has only the header row |
| AC9 | User B has expenses that match my filters | I (user A) export | The file has only my expenses |
| AC10 | The server cannot make the file | I click Export | I see "Could not export the expenses. Try again." and no file is downloaded |

**Risks:** R2, R8, R9
**Notes:**
- Format (decided 2026-12-17): UTF-8 with BOM, separator `;`, decimal comma, no thousands separator, so that Excel with the regional settings used in BiH can open it with a double click.
- AC3: an account number is never exported, only the name of the account. A card is its name and last 4 digits.
- AC7: amounts are always positive, so a leading `-` never belongs to a number. A category, account or group name can also start with such a character, so the rule applies to every text column.
- Import of a CSV file is Phase 4.
