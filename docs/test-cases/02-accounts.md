# Test Cases: Accounts and Cards

**User stories:** `docs/user-stories/02-accounts.md`
**Status:** Draft
**Related risks:** R2 (score 6), R7 (score 6), R13 (score 6), R4 (score 4), R5 (score 4), R6 (score 4), R17 (score 4), R20 (score 4), R12 (score 2)

**Account numbers used below.** The data is synthetic: real bank codes from the public catalog, invented account numbers, and check digits computed outside the app.

| Name | Domestic (BBAN) | IBAN | Bank code |
|---|---|---|---|
| `UC` | `3380001234567863` | `BA393380001234567863` | 338 (UniCredit Bank) |
| `IN` | `1540001234567810` | `BA391540001234567810` | 154 (Intesa Sanpaolo Banka) |
| `SP` | `1990001234567814` | `BA391990001234567814` | 199 (Sparkasse Bank) |
| `UNK` | `9990001234567842` | `BA399990001234567842` | 999 (not in the catalog) |

**Foreign IBANs.** These are published documentation examples:
- `DE89370400440532013000` (Germany, 22 characters)
- `GB82WEST12345698765432` (United Kingdom, 22 characters, letters in the BBAN)
- `FR1420041010050500013M02606` (France, 27 characters)
- `NO9386011117947` (Norway, 15 characters, the shortest)

**Invented edge cases.** Their check digits are correct:
- `DE78338000000123456789`: a German IBAN whose bank code starts with 338, like UniCredit's in BiH.
- `BA1833800012345A7863`: a BiH IBAN with a letter in the BBAN.

---

## US-ACC-01: Add a bank account

| ID | Title | Covers | Type | Technique | Level | Test data | Expected result | Risk | Priority |
|---|---|---|---|---|---|---|---|---|---|
| TC-ACC-001 | Add a bank account through the form | AC1, AC2 | + | – | UI | Name `Tekući račun`, number `UC`; country and currency left at their defaults | The form opens with country Bosnia and Herzegovina and currency KM. After saving, the list shows the account with name `Tekući račun`, bank UniCredit Bank, currency KM and number `****7863` | R4 | Medium |
| TC-ACC-002 | Adding a bank account through the API stores exactly one row | AC4, AC8 | + | – | API, DB | Number `ba39 3380 0012 3456 7863`, currency KM | 201. One row for the user: number `BA393380001234567863`, country `BA`, bank 338, currency code `BAM` | R4 | Medium |
| TC-ACC-003 | Domestic BiH number validation | AC2, AC5, AC11 | + / − | BVA, EP | Unit | Valid: `UC`, `IN`, `SP`. Invalid check digits: last digit changed (`…7864`), two neighboring digits swapped (`…7836`). Invalid format: 15 and 17 digits, a letter inside | Valid numbers pass. Check digits: "Account number is not valid (check digits do not match)." Format: "Account number format is not valid for Bosnia and Herzegovina." | R4 | Medium |
| TC-ACC-004 | IBAN check digits | AC3, AC4, AC5 | + / − | EP, BVA | Unit | Valid: every IBAN from the tables above, the edge cases excepted. Invalid: one character changed, two neighboring characters swapped, check digits `00`, `01` and `99` (outside the allowed range 02–98) | Valid IBANs pass. Each invalid one gets the check digits message from AC5 | R4 | Medium |
| TC-ACC-005 | Every valid BiH IBAN has check digits 39 | AC4, AC5 | + / − | EG | Unit | `BA39` + `UC`, `IN`, `SP`; then `BA38` + `UC` and `BA40` + `UC` | `BA39…` passes. `BA38…` and `BA40…` fail with the check digits message. BiH national check digits always give 39, so this oracle does not depend on our code | R4 | Medium |
| TC-ACC-006 | IBAN length per country | AC6 | + / − | BVA | Unit | BA: 19, 20, 21 characters. DE: 21, 22, 23. NO: 14, 15, 16. LC (Saint Lucia, the longest the IBAN library knows): 31, 32, 33 | Exact length passes. One character shorter or longer fails with "IBAN has the wrong length for <country>." (for example "… for Germany.") | R4 | Medium |
| TC-ACC-007 | Unknown IBAN country code | AC7 | − | EP | Unit | `XX89370400440532013000` (no such country), `US89370400440532013000` (a real country without IBAN) | "Unknown IBAN country code." for both. Positive counterpart: TC-ACC-004 | R4 | Medium |
| TC-ACC-008 | BBAN format per country | AC11 | + / − | EP | Unit | `GB82WEST12345698765432` (letters where the GB format has letters); `BA1833800012345A7863` (a letter where BA allows only digits) | GB is valid. The BA IBAN fails with "Account number format is not valid for Bosnia and Herzegovina.", even though its check digits are correct | R4 | Medium |
| TC-ACC-009 | Number is normalized before validation and storage | AC8 | + | EP | Unit, API, DB | `ba39 3380 0012 3456 7863`, `BA39-3380-0012-3456-7863`, `338-000-12345678-63`, `338 000 12345678 63`, double separators (`BA39  3380--0012 3456 7863`), tab and non-breaking space between groups, spaces around the number | All accepted. Each is stored as `BA393380001234567863` (a domestic number in its IBAN form) | R4 | Medium |
| TC-ACC-010 | Characters other than digits, letters, spaces and hyphens | AC11 | − | EP | Unit, API, DB | `338/000/12345678/63`, `338.000.12345678.63`, `3380001234567863,`, `338_000_12345678_63`. API: the first value | Each: "Account number format is not valid for Bosnia and Herzegovina." API: 400, no account stored. Positive counterpart: TC-ACC-009 | R4 | Medium |
| TC-ACC-011 | Validation rules are wired into the API | AC2, AC5, AC6, AC7, AC11, AC13 | + / − | EP | API, DB | Control: `UC` → 201. Then one value per rule: changed check digit, BA IBAN of 19 characters, `XX89…`, `338/000/12345678/63`, empty number | Control: 201. Each invalid value: 400 with the message of its rule; no account is stored | R4 | Medium |
| TC-ACC-012 | Country follows the IBAN on the form | AC3, AC4 | + / − | EP | UI | Type `DE89370400440532013000`; try to change the country; replace the number with `BA393380001234567863`; clear the number | Country changes to Germany and cannot be changed while the IBAN is there. Then it changes back to Bosnia and Herzegovina. With the number cleared, the country can be chosen again | R4 | Medium |
| TC-ACC-013 | Country sent to the API must match the number | AC3, AC11 | + / − | EG | API, DB | Control: `DE89…` with country `DE`. Then `DE89…` with country `BA`, and the domestic number `UC` with country `DE` | Control: 201, country `DE`. `DE89…` with `BA`: 400 with an error on the country field. `UC` with `DE`: 400 with "Account number format is not valid for Germany." No account is stored for either | R4 | Medium |
| TC-ACC-014 | Same number and currency twice for one user | AC9 | + / − | EP | API, DB | `UC` in KM added (201); then again in KM as `UC`, as `BA393380001234567863` and as `ba39 3380 …`, each time with a new name | Each repeat: 409 with "You already have an account with this number."; one row | R4 | Medium |
| TC-ACC-015 | Same number in another currency is a separate account | AC12, AC9 | + / − | EP | API, DB | `Sparkasse - KM` with `SP` in KM; `Sparkasse - CAD` with `SP` in CAD; then `SP` in CAD again | KM and CAD: 201, two rows with the same number. CAD again: 409 with the AC9 message | R4 | Medium |
| TC-ACC-016 | Two users can add the same number | AC9 | + | EG | API, DB | User A adds `UC` in KM; user B adds `UC` in KM | Both 201. The duplicate check is per user, so user B's answer does not reveal that user A has this account | R2 | High |
| TC-ACC-017 | Number of an archived account is still a duplicate | AC9 | − | EG, ST | API | Add `UC` in KM, archive it, add `UC` in KM again with a new name | 409 with the AC9 message; the archived account is unchanged (it can be restored instead, US-ACC-04/AC9) | R4 | Medium |
| TC-ACC-018 | Same number sent twice at the same moment | AC9 | + / − | EG | Integration, DB | Two parallel requests from one user with `UC` in KM, one as domestic number and one as IBAN, with different names | One gets 201, the other 409; exactly one row. Only a unique index on (user, stored number, currency) can guarantee this, as in TC-AUTH-033. Different names make sure the number index answers, not the name index | R17 | Medium |
| TC-ACC-019 | Account name length and empty name | AC10 | + / − | BVA, EP | Unit, API | Empty, spaces only, 1 character, 50 characters, 51 characters, `Tekući račun – plata` (local letters). API: 50 and 51 characters | 1 and 50 characters and local letters are accepted. Empty and spaces only: "Name is required." 51 characters: "Name can have at most 50 characters." API: 201 and 400 | R6 | Medium |
| TC-ACC-020 | Account name is unique per user | AC14 | + / − | EP | API, DB | User A has `PayPal - EUR`. User A adds `paypal - eur `; archives `PayPal - EUR` and adds `PayPal - EUR` again; adds `PayPal - USD` (control). User B adds `PayPal - EUR` | The first two attempts get 409 with "You already have an account with this name." `PayPal - USD` and user B's account: 201 | R6 | Medium |
| TC-ACC-021 | Same name sent twice at the same moment | AC14 | + / − | EG | Integration, DB | Two parallel requests from one user for an online account `AirCash - KM` | One gets 201, the other 409; exactly one row. Online accounts have no number, so the name index is what stops a double submit | R17 | Medium |
| TC-ACC-022 | Account number is required for a bank account | AC13 | + / − | EP, EG | Unit, API | Empty, spaces only, separators only (`- -`); control: `UC` | Empty, spaces and separators only: "Account number is required." API: 400. Control: accepted | R6 | Medium |
| TC-ACC-023 | Account currencies | AC15, AC1 | + / − | EP | UI, API | Form: the currency list. API: `BAM`, `EUR`, `USD`, `CAD`; then `KM` (a label, not a code), `GBP` and no currency | Form: exactly KM, EUR, USD and CAD, with KM selected. API: the four codes are stored; `KM`, `GBP` and no currency get 400 (the API does not assume a currency; only the form does) | R6 | Medium |
| TC-ACC-024 | Validation messages on the form | AC5, AC10, AC13 | − | – | UI | Empty name with number `…7864` (changed check digit); then a name with an empty number | Each message is shown next to its field; the account is not saved | R4 | Medium |
| TC-ACC-076 | Double click on Save creates one account | AC16 | + / − | EG | UI, API | Double click on Save: a bank account with `UC`, and an online account `AirCash - KM` | One account of each, checked through the API; no duplicate message is shown | R17 | Medium |
| TC-ACC-025 | Account name with HTML is shown as text | AC2 | − | EG | UI | Name `<b>Plata</b><img src=x onerror="window.__xss=1">` (48 characters) | The list shows the name exactly as typed, as text; `window.__xss` is not set | – | Medium |

## US-ACC-02: Recognize the bank from the account number

| ID | Title | Covers | Type | Technique | Level | Test data | Expected result | Risk | Priority |
|---|---|---|---|---|---|---|---|---|---|
| TC-ACC-026 | Bank is recognized from both forms of the number | AC1 | + | EP | Unit | `UC`, `IN`, `SP`, each as a domestic number and as an IBAN | UniCredit Bank, Intesa Sanpaolo Banka, Sparkasse Bank, and the same bank for both forms. The expected names are written in the test by hand, not read from the catalog | R5 | Medium |
| TC-ACC-027 | Every code in the catalog is recognized | AC1 | + | EP | Unit | For every code in the catalog: a valid number built with that code, as a domestic number and as an IBAN | Each number is recognized as the bank with that code. This checks the lookup for every code; the names are checked by TC-ACC-026 | R5 | Medium |
| TC-ACC-028 | Bank catalog is complete and consistent | AC1 | + / − | – | Unit | The catalog; the list of sourced codes on the date they were checked (US-ACC-02 notes), written in the test as literals (code and name) | The catalog contains exactly the banks of the list: none missing, none extra, the same name for each code. Every code has exactly 3 digits and codes are unique | R5 | Medium |
| TC-ACC-029 | Recognized bank cannot be changed | AC1 | − | EG | UI, API, DB | Form: number `UC`. API: number `UC` with bank name `Moja banka` | Form: the bank field shows UniCredit Bank and is read-only. API: 400 with an error on the bank field; no account is stored. Positive counterpart: TC-ACC-001 and 002 | R5 | Medium |
| TC-ACC-030 | Unknown bank code | AC2 | + / − | EP | Unit, UI | `UNK`; control: `UC` | `UC`: bank recognized. `UNK`: the number is valid, the bank field is empty and editable, and the account is saved with the typed bank name | R5 | Medium |
| TC-ACC-031 | Bank is recognized only for BiH numbers | AC3 | + / − | EP, EG | Unit, API | `DE89370400440532013000` with bank name `Commerzbank`; `DE78338000000123456789` (bank code starts with 338); control: `UC` | `UC`: UniCredit Bank. `DE78…` is not recognized as UniCredit Bank: the bank field stays empty. `DE89…`: 201, stored with the typed bank name and no catalog bank | R5 | Medium |
| TC-ACC-032 | User's own bank name is offered again, once | AC4 | + / − | EP, EG | API, UI | Add `UNK` with `Moja banka`; add another account and type `moja banka `; add a foreign IBAN with `UniCredit Bank` (a catalog name) | The second time, `Moja banka` is offered. The user's bank list contains it once, because names are compared without case and surrounding spaces. A catalog name is not added again as the user's own bank | R5 | Medium |
| TC-ACC-033 | User's own bank name stays private | AC5 | + / − | – | API | User A adds `UNK` with a unique bank name (`Moja banka <guid>`); then user B opens the bank list | User A's list contains the name (control); user B's does not. The global bank catalog does not offer that name | R2 | High |
| TC-ACC-078 | Typed bank name length | AC6 (US-ACC-02) | + / − | BVA | Unit, API | A foreign IBAN with a typed bank name of 1, 100 and 101 characters; spaces only | 1 and 100 characters: accepted (API 201). 101: "Bank name can have at most 100 characters." (API 400, error on the bank name field). Spaces only: no bank name, accepted | R6 | Medium |

## US-ACC-03: Add cards to an account

| ID | Title | Covers | Type | Technique | Level | Test data | Expected result | Risk | Priority |
|---|---|---|---|---|---|---|---|---|---|
| TC-ACC-034 | Add cards through the form | AC1, AC3, AC4, AC5 | + / − | – | UI | Account `UC`. Card `Shop & Fun Sparkasse`, `4821` typed, type changed from Debit to Credit. Card `Visa`, `1234`, type left as it is. Account `IN` with card `Maestro`, `9999` | The type is Debit when the form opens. The details of `UC` show `Shop & Fun Sparkasse · Credit · ****4821` and `Visa · Debit · ****1234`, and not the card `****9999` of `IN` | R20 | Medium |
| TC-ACC-035 | Adding a card through the API stores it under the account | AC1, AC4 | + | – | API, DB | Account `UC`; card `Visa Debit`, `4821`, no type sent | 201. One card row linked to that account: type Debit, not virtual, last digits `4821` | R20 | Medium |
| TC-ACC-036 | Last 4 digits validation | AC2 | + / − | BVA, EP | Unit, API | Valid: `4821`, `0000`, `0042`, ` 4821 ` (surrounding spaces). Invalid: `482`, `48210`, `48a1`, `48 21`, empty. API: `0042` and `482` | Valid values are accepted; `0042` is stored and shown as `0042`, not `42`, and the spaces are removed. Each invalid value: "Enter the last 4 digits of the card." API: 201 and 400 | R6 | Medium |
| TC-ACC-037 | A full card number is never accepted or stored | AC3 | − | EG | UI, API, DB | Form: type 16 digits; paste `4111 1111 1111 1111`. API: `4111111111111111` | Form: typing stops after 4 digits. A pasted longer value is rejected with the AC2 message and is never cut to its first 4 digits (`4111` would be the bank's prefix, not the last 4). API: 400, and the account has no card with that number in the database | R6 | Medium |
| TC-ACC-038 | Card type values | AC4 | + / − | EP | API | Debit, Credit, Charge, Prepaid; no type; `Gold` | The four types are stored. No type: stored as Debit. `Gold`: 400 | – | Medium |
| TC-ACC-039 | Virtual card on an online account | AC6, AC7 | + / − | – | API, UI | Online account `AirCash - KM` (US-ACC-05). Card `AirCash virtual`, `1234`, Prepaid, virtual. Card `AirCash Mastercard`, `5678`, not virtual | Both cards are saved under the AirCash account. Only the virtual card has the "Virtual" label | R20 | Medium |
| TC-ACC-040 | A card belongs to exactly one account | AC8 | + / − | EG | API, DB | Accounts `UC` and `IN`. Card `4821` on `UC`; then an edit that moves it to the account of `IN`; then a new card `4821` on `IN` | The move is rejected with 400, and the card stays on `UC`. The new card on `IN` is a second, separate card | R20 | Medium |
| TC-ACC-041 | Card name length and empty name | AC9 | + / − | BVA, EP | Unit, API | Empty, spaces only, 1 character, 50, 51, `Shop & Fun Sparkasse`. API: 50 and 51 | 1, 50 and `Shop & Fun Sparkasse` are accepted. Empty and spaces only: "Card name is required." 51: "Card name can have at most 50 characters." API: 201 and 400 | R6 | Medium |
| TC-ACC-042 | Warning when adding a card with the same last 4 digits | AC10 | + / − | EP | UI, API | Account with card `4821`. Add `4821` and cancel; add `4821` and confirm; control: add `1234`. Then archive both `4821` cards and add `4821` again | `4821`: the question "This account already has a card ending in 4821. Add it anyway?" When every card with these digits is archived, the question says "an archived card" instead of "a card". Cancel: still one card ending in 4821 (checked through the API). Add: two. `1234`: saved without a question | – | Medium |
| TC-ACC-043 | Warning when editing a card to the digits of another card | AC10, AC11 | + / − | EG | UI | Cards `4821` and `1234` on one account. Change `1234` to `4821`; change only the name of `4821` | The first change asks the AC10 question, ending "Save it anyway?" with a Save button. Renaming `4821` does not ask: its own digits are not a duplicate | – | Medium |
| TC-ACC-044 | Edit a card | AC11 | + / − | EP | API, DB | Card `Visa`, `1234`, Debit, physical. Change it to `Visa Gold`, `5678`, Credit, virtual; then send an empty name and `567` | The first change: 200, and every field is stored. The invalid values: 400 with the AC9 and AC2 messages; the card is unchanged | R6 | Medium |
| TC-ACC-045 | Card lifecycle | AC12, AC13, AC14 | + / − | ST | API, DB | Cards without expenses. Transitions: active → archived → active; delete from active and from archived. Invalid: archive an archived card, restore an active one, any operation on a deleted card | Valid transitions succeed; a deleted card is gone from the database. Archive or restore of a card already in that state: 204, no change. Deleted card: 404 | R7 | High |
| TC-ACC-046 | A card with expenses cannot be deleted | AC13 | + / − | ST | API, UI, DB | Card with one expense; control: the same card after the expense is deleted | With the expense: 409, and the form offers Archive; the card and the expense are unchanged. After the expense is deleted, the card can be deleted. Planned until expenses exist | R7 | High |
| TC-ACC-047 | Archived card is not offered for new expenses | AC13, AC14 | + / − | ST | API, UI | Account with cards `4821` (active) and `1234` (archived); then `1234` restored; then the account archived | Cards for a new expense: `4821` only; after the restore, both. After the account is archived, none of its cards. UI part when the expense form exists | R20 | Medium |
| TC-ACC-077 | Double click on Save creates one card | AC15 | + / − | EG | UI, API | Account `UC`; double click on Save for card `Visa`, `4821` | One card, checked through the API. The API cannot stop this, because two cards with the same digits are allowed (AC10) | R17 | Medium |
| TC-ACC-048 | Archived card stays on old expenses | AC13 | + | – | API, UI | Card with 2 expenses, then archived | Both expenses still show the card. Planned until expenses exist | R7 | High |

## US-ACC-04: View, edit, archive and delete accounts

| ID | Title | Covers | Type | Technique | Level | Test data | Expected result | Risk | Priority |
|---|---|---|---|---|---|---|---|---|---|
| TC-ACC-049 | Account list shows only the masked number | AC1, AC2, AC16 | + / − | EG | UI, API | Accounts `UC` and `DE89…` | The list shows name, bank, currency, `****7863` and `****3000`. The full number is nowhere in the page, not even hidden. API: the list has only the last 4 digits; the details of the same account have the full number (control) | – | Medium |
| TC-ACC-050 | Reveal the full number in the details | AC2, AC8 (US-ACC-01) | + / − | – | UI | Account added as domestic number `338-000-12345678-63` | Details show `****7863`; after Reveal, `BA39 3380 0012 3456 7863` | – | Medium |
| TC-ACC-051 | Rename an account | AC3 | + | – | API, UI | Rename `Tekući račun` to `Plata`; one expense paid from it | The list and the expense show `Plata`. Partial until expenses exist | – | Medium |
| TC-ACC-052 | Rename to the name of another account | AC17 | + / − | EP, EG | API | Accounts `Plata` and `Štednja`. Rename `Štednja` to `plata`; rename `Štednja` to `štednja` (its own name in another case); rename it to `Štednja 2` | `plata`: 409 with "You already have an account with this name." Its own name in another case is not a duplicate: 200. `Štednja 2`: 200 | R6 | Medium |
| TC-ACC-053 | Change the number of an account with expenses | AC4, AC12 | + / − | ST | UI, DB | Control: account without expenses, number changed from `UC` to `IN`. Account with 30 expenses: change to `IN`, cancel the first time, confirm the second | Without expenses: saved, no question. Cancel: the number stays `UC`. Confirm: the question is "This account has 30 expenses. The new number applies to all of them."; afterwards the number is `IN` and all 30 expenses still have this account. Partial until expenses exist | R7 | High |
| TC-ACC-054 | Changed number is validated like a new one | AC10 | + / − | EP | API | Accounts `UC` in KM and `IN` in KM, and `SP` in CAD. Change `UC` to: a changed check digit, `XX89…`, `338/000/12345678/63`, an empty number, the number of `IN`; its own number in the IBAN form; the number of `SP` | Invalid values: 400 with the US-ACC-01 messages. Number of `IN` (same currency): 409. Nothing changes in any of these. Its own number in the other form: 200. Number of `SP`: 200, because the currency is different (US-ACC-01/AC12) | R4 | Medium |
| TC-ACC-055 | Bank is recognized again after the number changes | AC11 | + / − | EP | API, UI | Change `UC` to `IN`; then to `UNK`; then to `DE89…` | `IN`: bank Intesa Sanpaolo Banka, shown on the account and its expenses. `UNK` and `DE89…`: UniCredit Bank is no longer shown, the bank field is empty and can be typed (US-ACC-02/AC2, AC3); for `DE89…` the country is Germany. The expense part is Partial until expenses exist | R5 | Medium |
| TC-ACC-056 | Delete an account without expenses | AC5 | + | ST | API, DB | Account `UC` with one card and no expenses | 204. The account and its card are gone from the database | R7 | High |
| TC-ACC-057 | An account with expenses cannot be deleted | AC6 | + / − | ST | API, UI, DB | Account with one expense; control: the same account after the expense is deleted | With the expense: 409, and the form offers Archive; the account and the expense are unchanged. After the expense is deleted, the account can be deleted (an end-to-end case with US-EXP). Planned until expenses exist | R7 | High |
| TC-ACC-058 | Account lifecycle | AC5, AC9 | + / − | ST | API | Accounts without expenses. Transitions: active → archived → active; delete from active and from archived. Invalid: archive an archived account, restore an active one, any operation on a deleted account | Valid transitions succeed. Archive or restore of an account already in that state: 204, no change. Deleted account: 404 | R7 | High |
| TC-ACC-059 | Archived account is not offered for new expenses | AC7, AC9 | + / − | ST | API, UI | Accounts `UC` (active) and `IN` (archived); then `IN` restored | Accounts for a new expense: `UC` only; after the restore, both. UI part when the expense form exists | R20 | Medium |
| TC-ACC-060 | Archived account stays on old expenses and in totals | AC8 | + | – | API, UI | Account with 2 expenses, then archived | Both expenses still show the account and are counted in the totals per account. Planned until expenses (and reports, Phase 1b) exist | R7 | High |
| TC-ACC-061 | Currency can change only while the account has no expenses | AC13 | + / − | ST | API, DB | Control: account in KM without expenses → EUR. Account in KM with one expense → EUR | Without expenses: 200, currency EUR. With an expense: 409 with "Currency cannot be changed for an account with expenses."; the currency stays KM. The part with an expense is Planned until expenses exist | R13 | High |
| TC-ACC-062 | Currency change that would create a duplicate | AC13, AC9 (US-ACC-01) | − | EG | API | `SP` in KM and `SP` in CAD, no expenses; change the CAD account to KM | 409 with "You already have an account with this number."; both accounts are unchanged. Positive counterpart: the control of TC-ACC-061 | R4 | Medium |
| TC-ACC-063 | Empty account list | AC14 | + / − | – | UI | New user; control: a user with one account | New user: "No accounts yet." and an Add account button that opens the form. User with an account: the list, without the message | – | Medium |
| TC-ACC-064 | Online and bank accounts in the list | AC15 | + / − | – | UI | Online account `PayPal - EUR` and bank account `UC` | PayPal is shown with its provider in place of the bank and without a number. `UC` is shown with its bank and masked number | – | Medium |
| TC-ACC-080 | Account list that cannot be loaded | AC1 | − | EG | UI | The server answers the list request with an error (the request is intercepted in the test); then the request works again | The page shows "Could not load the accounts. Try again." and a Try again button, not an empty list and not a crash. After Try again, the list is shown and the message is gone. Positive counterpart: TC-ACC-049 | – | Medium |

## US-ACC-05: Add an online account

| ID | Title | Covers | Type | Technique | Level | Test data | Expected result | Risk | Priority |
|---|---|---|---|---|---|---|---|---|---|
| TC-ACC-065 | Account type switch on the form | AC1, AC2 | + / − | – | UI | Open the form; switch to Online account; switch back | It opens as Bank account. For Online account: no account number, country or bank field, and a provider field. Back to Bank account: the bank fields return and the provider field is gone | – | Medium |
| TC-ACC-066 | Add an online account with a provider from the list | AC3 | + | EP | API, UI | API: each provider (PayPal, AirCash, Revolut, Wise, Skrill, Payoneer). Form: AirCash | Each is stored and listed | R6 | Medium |
| TC-ACC-067 | Online account with bank fields is rejected | AC2 | − | EG | API, DB | Online account with an account number; with a country; with a bank | 400 for each; nothing stored. Positive counterpart: TC-ACC-066 | R6 | Medium |
| TC-ACC-068 | Provider is required | AC5 | + / − | EP | Unit, API | Empty, spaces only; control: `PayPal` | Empty and spaces only: "Provider is required." (API: 400). Control: stored | R6 | Medium |
| TC-ACC-069 | User's own provider stays private | AC4 | + / − | – | API, DB | User A adds an online account with provider `Paysera <guid>`; user A adds another online account; user B opens the provider list | User A is offered the provider (control); user B is not | R2 | High |
| TC-ACC-070 | Online account lifecycle | AC6 | + / − | ST | API | The transitions of TC-ACC-058, for an online account; a rename; a currency change without expenses | Same results as for bank accounts; there are no number fields to change | R7 | High |
| TC-ACC-071 | Account type cannot be changed after saving | AC7 | + / − | EG | UI, API | Edit form of a saved account. API: change a bank account to online, and an online account to bank; control: the same request with only a new name | The edit form has no type switch. API: 400 for both, and the account is unchanged. Control: 200 | R6 | Medium |
| TC-ACC-079 | Provider name length | AC8 (US-ACC-05) | + / − | BVA | Unit, API | A typed provider of 1, 50 and 51 characters | 1 and 50 characters: accepted (API 201). 51: "Provider can have at most 50 characters." (API 400, error on the provider field). Positive counterpart: TC-ACC-068 | R6 | Medium |

## Access control for accounts and cards (US-AUTH-04)

TC-AUTH-030 to TC-AUTH-032 are repeated for every new resource. For accounts and cards they are:

| ID | Title | Covers | Type | Technique | Level | Test data | Expected result | Risk | Priority |
|---|---|---|---|---|---|---|---|---|---|
| TC-ACC-072 | Account list contains only the user's own accounts | US-AUTH-04/AC3 | + / − | – | API | Users A and B, with two accounts each | A sees only A's two accounts; B sees only B's | R2 | High |
| TC-ACC-073 | Another user's account cannot be read or changed | US-AUTH-04/AC4 | + / − | DT | API, DB | User A calls each account operation on A's own account (control), then on B's: details (full number), edit, change of number, archive, restore, delete | Own account: success. B's account: 404 for each, and it is unchanged in the database. An invalid or conflicting edit of B's account also answers 404, with no field errors | R2 | High |
| TC-ACC-074 | Another user's accounts and cards cannot be used for cards | US-AUTH-04/AC4 | + / − | DT | API, DB | User A does each card operation on A's own account and card (control): add a card to an account, edit, archive, restore and delete a card. Then the same on B's bank account, B's online account and B's card | Own: success. B's: 404 for each; nothing is added or changed | R2 | High |

## Accessibility

| ID | Title | Covers | Type | Technique | Level | Test data | Expected result | Risk | Priority |
|---|---|---|---|---|---|---|---|---|---|
| TC-ACC-075 | Account pages pass the automatic accessibility check | – (test plan, R12) | + | – | UI | Account list, new account form (bank and online), account details with a card, the duplicate card question | No axe violations of the WCAG 2.1 AA rules (test plan, 5.1). Every form field has a label | R12 | Low |

**Notes:**
- **Lowest level first.** The account number rules (TC-ACC-003 to 010) are checked with many values as unit tests. The API (TC-ACC-011) and the form (TC-ACC-024) check one value per rule to prove that the rule is wired in.
- **Independent oracle.** Expected values must not come from the code under test:
  - The valid numbers come from the tables above. Their check digits were computed once, outside the app, and the method was checked against the published examples.
  - The bank names in TC-ACC-026 are written by hand.
  - TC-ACC-005 relies on a fact that does not depend on our code: every valid BiH IBAN starts with `BA39`.
  - A test that builds IBANs from our own country table and then validates them with the same table would always pass, so it is not used for validation. TC-ACC-027 does build numbers from the catalog, but only to check the lookup for every code, not the bank names.
- **Mod 97** detects every changed single character and every swap of two neighboring characters. TC-ACC-003 and 004 use exactly these two kinds of mistakes, because they are the most common typing errors.
- **Currency codes.** KM is the name of the currency; the API and the database use its ISO 4217 code `BAM` (as bank statements and exchange rate lists do), and the UI shows KM. "In KM" in the test data means the code `BAM` in API requests.
- **Storage form.** A number is stored without separators and in upper case. A BiH domestic number is stored in its IBAN form. That is why `UC` and `BA393380001234567863` are one account (TC-ACC-014, 018) and are always shown the same way (TC-ACC-050).
- **Duplicates.** A duplicate is the same number **and** the same currency for the same user (US-ACC-01/AC9, AC12). Names are unique per user, for all account types (AC14). Both rules are backed by unique indexes, which TC-ACC-018 and 021 check with parallel requests.
- **The question about a card with the same digits (TC-ACC-042, 043) is a form feature only.** The API accepts such cards, so no API test expects a rejection.
- **Archive and restore are idempotent.** An archive of an archived account or card, or a restore of an active one, returns 204 and changes nothing (TC-ACC-045, 058).
- **Dependencies on later features.** Some test cases need expenses (US-EXP):
  - Planned: TC-ACC-046, 048, 057 and 060. TC-ACC-060 also needs reports for the totals (Phase 1b).
  - Partial: TC-ACC-051, 053, 055 and 061. The parts without expenses are automated now.
  - UI part later: TC-ACC-047 and 059 are automated through the API now; their UI part comes with the expense form.

  The traceability matrix shows the status of each.
- **Existing tests that grow automatically:**
  - TC-AUTH-027 includes the new pages (`/accounts`, ...) through its route inventory.
  - TC-AUTH-028 includes the new endpoints through OpenAPI. It currently fails on path templates with `{`, so it must be extended together with the first endpoint that has an ID in its path (`/api/accounts/{id}`).
- **TC-ACC-080** was added during the implementation of the list page (2026-12-11): a list that fails to load must not look like an empty list.
- **TC-ACC-076 to 079** were added after the review, so they are listed under their story and their numbers do not follow the order of the table (IDs are permanent). For accounts, TC-ACC-018 and 021 also stop a double submit in the database; for cards, the form is the only protection.
- **Online accounts share the rules of bank accounts** (US-ACC-05/AC6). The cases with expenses (TC-ACC-057, 060, 061) are tested once, on a bank account, because both types use the same rules. TC-ACC-070 checks the transitions for an online account. If the implementation ever branches by account type for these rules, the cases are repeated for online accounts.
- **No smoke test in this area.** The smoke set in the test plan (section 5.1) is sign-in and adding an expense. An expense does not need an account, so none of these test cases is smoke, and TC-ACC-001 takes its priority from R4.
- **Known limitation:** bank accounts in countries without IBAN (for example the United States and Canada) cannot be added in Phase 1 (US-ACC-01 notes), so there are no test cases for them.
