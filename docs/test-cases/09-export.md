# Test Cases: Export

**User stories:** `docs/user-stories/09-export.md`
**Status:** Reviewed
**Related risks:** R2 (score 6), R6 (score 4), R8 (score 4), R9 (score 4), R17 (score 4)

**The header row** is always `Date;Amount;Currency;Category;Payment method;Account;Card;Merchant;Description;Note;Group`.

**How the file is read.** Tests of the format compare the exact bytes or the exact text of a row. Tests of the content read the file with a CSV parser that is not the code that wrote it.

---

## US-CSV-01: Export expenses to a CSV file

| ID | Title | Covers | Type | Technique | Level | Test data | Expected result | Risk | Priority |
|---|---|---|---|---|---|---|---|---|---|
| TC-CSV-001 | Export downloads a file with all columns | AC1, AC3 | + / − | – | API, UI | Two expenses. UI: click Export and read the downloaded file. The date in the name is computed before and after the click, and either is accepted | `expenses-<today>.csv` with today's date in Sarajevo; the header row and 2 rows of 11 columns. The full account number is nowhere in the file | R9 | Medium |
| TC-CSV-002 | The file has all matching expenses from all pages | AC2 | + / − | EP | API, UI | 21 expenses in Food with the merchant "Bingo" in November 2026, 2 in Fuel, 1 in October. Filter by Food and November, search `bingo`, sort by amount ascending. UI: open page 2, then export. Control: export without filters | 21 rows, in the same order as pages 1 and 2 of the list together; no Fuel and no October. Control: 24 rows, newest first | R8 | Medium |
| TC-CSV-003 | Exact text of a row | AC4, AC11, AC18 | + / − | EP | Unit, API | KM 35.58, 11 Nov 2026 14:05, Food, Mobile wallet, account `UC`, card "Visa" `4821`, merchant "Bingo", description "Weekly", note "Paid", group "Basket". Unit: the text of each payment method. Five more expenses, one for each other payment method, the one with Bank transfer in EUR; none of them in a group | `2026-11-11 14:05;35,58;BAM;Food;Mobile wallet;UC;Visa ****4821;Bingo;Weekly;Paid;Basket`. The others have `Cash`, `Card`, `Online account`, `Bank transfer` (with `EUR`) and `Other`, and an empty Group column. Never `KM`, `MobileWallet`, `BankTransfer` or `35.58` | R9 | Medium |
| TC-CSV-004 | Amounts always have two decimals and no thousands separator | AC13 | + / − | BVA | Unit, API | 0.01, 5, 10.5, 999.99, 1000, 999999.99 | `0,01`, `5,00`, `10,50`, `999,99`, `1000,00`, `999999,99` | R9 | Medium |
| TC-CSV-005 | Local letters | AC5 | + / − | EP | API | Description "Čišćenje, đubrivo, žito, šećer"; the category "Kućni računi" | The file starts with the bytes `EF BB BF`, once. Read as UTF-8, both texts are the same as entered | R9 | Medium |
| TC-CSV-006 | Separators, quotation marks and line breaks in texts | AC6 | + / − | EP | Unit, API | Notes: `a;b`, `say "hi"`, a text with a line break, `";"`, `a,b`, `O'Brien`. Control: `plain` | `"a;b"`, `"say ""hi"""`; every record has 11 columns and ends with CRLF, and every text is the same when it is read back. `plain`, `a,b` and `O'Brien` are written without quotation marks | R9 | Medium |
| TC-CSV-007 | A text never runs as a formula | AC7 | + / − | EP, EG | Unit, API | Merchant `=1+1`, description `+387 65`, note `-5`; the category `@home`, the account `=A1`, the card `+Visa`, the group `-x`; note `=1;2`. Unit also: a tab and a line break at the start. Control: `a=1`, `1-1`, the amount 5.00 | An apostrophe in front: `'=1+1`, `'+387 65`, `'-5`, `'@home`, `'=A1`, `'+Visa ****4821`, `'-x`; `=1;2` is `"'=1;2"`. Control: unchanged | R9 | Medium |
| TC-CSV-008 | An export without expenses | AC8 | + / − | BVA | API, UI | A search that finds nothing; a new user without expenses. Control: a search that finds one | Only the header row, after the BOM. Control: the header and one row | R8 | Medium |
| TC-CSV-009 | Expenses of another user are not exported | AC9 | + / − | – | API | A and B each have an expense in November 2026 with the merchant "Bingo" and their own notes. Both export with the same filters. A filters by the category ID of B | Each file has only the user's own expense. The filter by B's category gives only the header row | R2 | High |
| TC-CSV-010 | An export that fails | AC10 | + / − | EG | Unit, UI | The export request answers with an error, then the connection is lost (intercepted); then it works again | "Could not export the expenses. Try again." both times and no download; the list stays on the screen. Then the file is downloaded and the message is gone | R8 | Medium |
| TC-CSV-011 | Empty fields | AC12 | + / − | EP | Unit, API | A cash expense with only the required fields: KM 5.00, Food, 1 Nov 2026 08:00. Control: the expense of TC-CSV-003 | `2026-11-01 08:00;5,00;BAM;Food;Cash;;;;;;` (11 columns). Control: no empty column | R9 | Medium |
| TC-CSV-012 | A filter that is not applied is not used | AC14 | + / − | EG | UI | Expenses of KM 5.00 and KM 50.00. Set the minimum amount to `10` and apply (the list has one expense). Type `1` without applying, export; type `1,000`, export. Control: apply `1`, export | Both files and the list have only KM 50.00; for `1,000` the message of US-EXP-04/AC24 is shown. Control: both expenses | R8 | Medium |
| TC-CSV-013 | A double click makes one file | AC15 | + / − | EG | UI | A double click on Export while the answer is held back with `Page.RouteAsync`; release it; then click again | One request and one download. The later click makes a second file | R17 | Medium |
| TC-CSV-014 | The date in the file name is the local date | AC16 | + / − | BVA | Integration | Fixed clock 30 Nov 2026 23:59 in Sarajevo, then 1 Dec 2026 00:30 (30 Nov 23:30 UTC) | `expenses-2026-11-30.csv`, then `expenses-2026-12-01.csv` | R9 | Medium |
| TC-CSV-015 | A request with filters that are not valid | AC17 | + / − | EP | API | A period that ends before it starts; a minimum above the maximum; a search of 101 characters; `sort=name`; `direction=up`. Control: valid filters; valid filters with `page=99` | 400 with the messages of the expense list, as a problem answer and not a file. Controls: the same file with and without `page=99` | R6 | Medium |
| TC-CSV-017 | Export waits for the list | AC19 | + / − | EG | UI | The request of the list is held back, then released; then it answers with an error (intercepted); then Try again works. A new user without expenses | Export is disabled while the list loads and after the error. It is enabled when the list is shown, also with "No expenses yet." | R8 | Medium |
| TC-CSV-016 | The file opens in Excel with a double click | AC4, AC5, AC6, AC7, AC13 | + / − | – | Manual | Windows with the regional settings for Bosnia and Herzegovina, Excel. A file with the expenses of TC-CSV-003, 005, 006 and 007. Steps: export in the browser; double click the file; select the Amount column; look at the texts | Each value is in its own column. Excel adds up the amounts, so they are numbers. The local letters are correct. No text is calculated: `'=1+1` is shown as text | R9 | Medium |

**Notes:**
- **TC-CSV-016 is manual** and stays manual: Excel is not available in CI. It is done once before the exit of Phase 1 and after every change of the format, and its result goes into the notes of the exploratory session.
- **TC-CSV-007:** a tab or a line break at the start is only a unit test. A saved text cannot start with one, because the spaces around it are removed (US-CSV-01, notes).
- **For implementation:** the name of the file is in the `Content-Disposition` header. The page and the API have different origins, so CORS must expose that header (`WithExposedHeaders`). The texts of the payment methods are now in the Web project; the API needs the same texts, so they move to `Core`.
- **The Group column** needs the groups (`08-groups.md`), so the export is built after them.
- **Cases of other areas:** TC-AUTH-028 (the new endpoint) grows automatically. The Export button is on the expense list, so the axe check of that page covers it.
