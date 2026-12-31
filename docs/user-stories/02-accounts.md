# Accounts and Cards

**Phase:** 1a
**Status:** Tested
**Related risks:** R4 (account number validation), R5 (bank recognition), R7 (deleting or archiving), R2 (data of another user), R6 (validation gaps), R12 (accessibility), R13 (currencies), R17 (double submit), R20 (wrong account or card)

---

### US-ACC-01: Add a bank account

**As a** user
**I want** to add my bank accounts with their account numbers
**so that** I can link expenses to the account they were paid from

**Acceptance criteria**

| ID | Given | When | Then |
|---|---|---|---|
| AC1 | I am on the new account form | I open it | Country is set to Bosnia and Herzegovina and currency to KM by default |
| AC2 | I am on the new account form | I enter a name and a valid 16-digit BiH account number and save | The account is saved and appears in my account list |
| AC3 | I am on the new account form | I enter a valid IBAN of another country (for example a German `DE` IBAN) | Country changes automatically to that country (Germany) |
| AC4 | I am on the new account form | I enter a valid BiH IBAN (`BA` followed by 18 digits) | The account is saved; country stays Bosnia and Herzegovina |
| AC5 | I am on the new account form | I enter an account number with wrong check digits | Saving fails with "Account number is not valid (check digits do not match)." |
| AC6 | I am on the new account form | I enter an IBAN with the wrong length for its country (one character too short or too long) | Saving fails with "IBAN has the wrong length for <country>." |
| AC7 | I am on the new account form | I enter an IBAN with a country code that does not exist in the IBAN registry (for example `XX`) | Saving fails with "Unknown IBAN country code." |
| AC8 | I am on the new account form | I enter the number with spaces, hyphens or lower-case letters (`ba39 3380 …`, `338-000-12345678-63`) | It is accepted and stored in a normalized form (no spaces or hyphens, upper case). It is always shown in groups of 4 (`BA39 3380 0012 3456 7863`), however it was entered |
| AC9 | I already have an account with this number in the same currency | I add the same number again, in the same currency | Saving fails with "You already have an account with this number." |
| AC10 | I am on the new account form | I leave the name empty, or enter a name longer than 50 characters | Saving fails with "Name is required." or "Name can have at most 50 characters." |
| AC11 | I am on the new account form | I enter an account number with a character other than digits, letters, spaces and hyphens (for example `/` or `.`), or a number that does not match the format of its country (a BiH number of 15 or 17 digits, a letter in a BiH number) | Saving fails with "Account number format is not valid for <country>." |
| AC12 | I have an account in KM | I add an account with the same number in CAD | The account is saved as a separate account. One bank account number can hold several currencies |
| AC13 | Account type is Bank account | I leave the account number empty | Saving fails with "Account number is required." |
| AC14 | I already have an account named `PayPal - EUR` (active or archived) | I add an account named `paypal - eur ` | Saving fails with "You already have an account with this name." Names are compared without case, diacritics and surrounding spaces (`Stednja` = `Štednja`) |
| AC15 | I am on the new account form | I open the currency list | KM, EUR, USD and CAD are offered. The API rejects any other currency |
| AC16 | I am on the new account form | I click Save twice quickly | Only one account is created |

**Risks:** R4, R6, R17, R2
**Notes:**
- IBAN rules (length and position of the bank code per country) come from one source, the SWIFT IBAN Registry, for about 80 countries. Check digits are verified with mod 97 (ISO 7064).
- The domestic BiH format has 16 digits and its own check digits. A BiH IBAN is `BA39` followed by the same 16 digits.
- Test data uses invented account numbers with correct check digits and real bank codes from the public catalog (test plan, section 7).
- Supported account currencies in Phase 1: KM (main currency and default), EUR, USD, CAD. More can be added later. The API and the database use ISO 4217 codes (`BAM`, `EUR`, `USD`, `CAD`); the UI shows `BAM` as KM.
- This story covers bank accounts. Online accounts (PayPal, AirCash...) are added with US-ACC-05.
- AC11–AC16 were added after the review of the test cases (2026-12-08); their numbers follow AC10 (IDs are permanent). US-ACC-02/AC6 and US-ACC-05/AC8 (maximum length of a typed bank name and provider) were added on 2026-12-09, when the database columns were defined.
- AC10, US-ACC-02/AC6, US-ACC-03/AC2 and US-ACC-05/AC5 (added on 2026-12-14): names typed by the user (account, card, bank, provider) are one line of visible text. A tab or line break inside a name is rejected with "Name cannot contain line breaks or tabs.", "Card name cannot contain line breaks or tabs.", "Bank name cannot contain line breaks or tabs." or "Provider cannot contain line breaks or tabs.". Around the name they are removed, like spaces. Any other control or invisible character (for example a zero width space or a soft hyphen), anywhere in the name, is rejected with "Name cannot contain invisible characters." (or "Card name …", "Bank name …", "Provider …"), because two names that look the same would otherwise pass the duplicate check. The characters that build an emoji are allowed. A name of only invisible characters is empty. The bank name is optional: left empty or with only spaces it means no bank name, but one of only invisible characters is rejected with "Bank name cannot contain invisible characters.".
- AC10: the maximum lengths of all these names are counted as the browser counts them (UTF-16 code units), so an emoji usually counts as 2 characters.
- AC15: the API accepts exactly the codes `BAM`, `EUR`, `USD` and `CAD`. `eur` or a code with spaces around it is rejected.
- AC8 and AC11: a tab and a non-breaking space count as a space. They appear when a number is copied from a PDF statement or a web page.
- AC9 and AC12: banks in BiH do it in two ways. Some give a foreign currency account its own number, separate from the KM account (for example UniCredit and Intesa). Others have one multi-currency account, where one number (IBAN) holds several currencies (for example Sparkasse with KM and CAD). Both cases work the same way in the app: each currency is added as its own account, so a duplicate is the same number **and** the same currency. Statement lines in Phase 4 are matched by number and currency.
- AC14: since 2026-12-12, names are compared without diacritics too, with the same normalization as category names and the expense search (US-CAT-02/AC2, US-EXP-04/AC10), so the rule is the same on every screen. Before that change, `Stednja` and `Štednja` were two different names.
- AC14: an account is chosen by its name on the expense form, so two accounts with the same name could not be told apart. Several currencies of one PayPal account are added as `PayPal - EUR` and `PayPal - USD`. Grouping them under one account (sub-accounts) is planned for Phase 5, together with account balances.
- A BiH domestic number is stored in its IBAN form (`BA39` followed by the 16 digits), so the two forms of one number are one account (AC9) and are shown the same way (AC8).
- Country: the country is taken from the IBAN and cannot be changed while an IBAN is entered. The domestic 16-digit format is accepted only for Bosnia and Herzegovina. The API rejects a country that does not match the IBAN.
- **Known limitation:** countries without IBAN (for example the United States and Canada) cannot be added as bank accounts in Phase 1, because there is no rule to check their account numbers. This is added as a feature when it is needed (PLAN.md).
- The API rejects fields that do not belong to the request (for example a bank name for a recognized bank code, or bank fields on an online account) with status 400, instead of ignoring them, so client mistakes are visible.
- **Messages that only API clients see** (the form prevents these cases), as errors on the named field:
  - `type`: "Account type must be Bank or Online." and, when it differs from the saved one, "Account type cannot be changed."
  - `currency`: "Currency is not supported."
  - `country`: "Country does not match the account number."
  - `bankName`: "Bank name is set automatically for this account number." (a recognized bank, US-ACC-02/AC1)
  - `number` and `country` on an online account, and `bankName`: "This field is not used for online accounts."
  - `provider` on a bank account: "This field is not used for bank accounts."

---

### US-ACC-02: Recognize the bank from the account number

**As a** user
**I want** the bank to be recognized from my BiH account number
**so that** I do not have to choose or type it myself

**Acceptance criteria**

| ID | Given | When | Then |
|---|---|---|---|
| AC1 | The first three digits of a BiH account number are a bank code from the catalog | I enter the account number (domestic format or IBAN) | The bank name is filled in automatically and cannot be edited |
| AC2 | The first three digits are not in the catalog | I enter the account number | The bank field stays empty and I can type the bank name myself |
| AC3 | The account is from another country | I enter its IBAN | The bank is not recognized automatically; I can type the bank name myself |
| AC4 | I typed a bank name that is not in the catalog | I add another account | My bank name is offered for selection |
| AC5 | User A typed a bank name that is not in the catalog | User B adds an account | User A's bank name is not offered to user B and is not added to the global catalog |
| AC6 | I am typing a bank name | The name is longer than 100 characters | Saving fails with "Bank name can have at most 100 characters." |

**Risks:** R5, R2
**Notes:**
- The Central Bank of Bosnia and Herzegovina keeps the bank codes but does not publish the full list. The catalog is built from public sources (the Central Bank, ministries, tax administrations and the banks' own sites), and each code names its source in the code. A code without a source is not added; the user types the bank name (AC2). It covers banks from both entities, because each bank has its own code.
- The catalog is organized by country, so adding another country later is one new file. It is part of the code, not a database table, so there is only one copy of it.
- Data-driven tests go over every code in the catalog, plus unknown codes.
- Recognition works only for BiH numbers: a foreign IBAN whose bank code starts with the same digits (for example `DE78 338…`) is not recognized as a BiH bank.

---

### US-ACC-03: Add cards to an account

**As a** user
**I want** to add the cards linked to an account
**so that** I can record which card I paid with

**Acceptance criteria**

| ID | Given | When | Then |
|---|---|---|---|
| AC1 | I have an account | I add a card with a name (for example "Visa Debit") and the last 4 digits | The card is saved under that account |
| AC2 | I am adding a card | I enter 3 or 5 digits, or letters, as the last 4 digits | Saving fails with "Enter the last 4 digits of the card." |
| AC3 | I am adding a card | I try to enter a full card number | It is not possible: the field accepts only 4 digits |
| AC4 | I am adding a card | I open the form | Card type is set to Debit; I can change it to Credit, Charge or Prepaid |
| AC5 | I have a card of type Credit | I open the account details | The card is shown with its type ("Shop & Fun Sparkasse · Credit · ****4821") |
| AC6 | I have an online account (US-ACC-05), for example AirCash | I add a card to it | The card is saved under the online account, the same way as under a bank account |
| AC7 | I am adding a card | I mark it as virtual | The card is saved as virtual and shown with a "Virtual" label |
| AC8 | A card is saved under one account | I look for a way to link it to a second account | It is not possible: a card belongs to exactly one account. One account can have several cards |
| AC9 | I am adding a card | I leave the card name empty, or enter a name longer than 50 characters | Saving fails with "Card name is required." or "Card name can have at most 50 characters." |
| AC10 | The account already has a card ending in 4821 | I add another card ending in 4821 | The form asks "This account already has a card ending in 4821. Add it anyway?" If the card with these digits is archived, the question says "an archived card" instead of "a card". Cancel saves nothing; Add saves the card |
| AC11 | I have a card | I change its name, type, virtual flag or last 4 digits and save | The card is saved. The rules for adding apply (AC2, AC9), and AC10 applies when the new digits are those of another card on the account |
| AC12 | A card has no expenses | I delete it | The card is deleted |
| AC13 | A card has expenses | I try to delete it | Deleting is not allowed; I am offered to archive it instead. An archived card is not offered for new expenses, and old expenses still show it |
| AC14 | A card is archived | I restore it | It is offered again for new expenses |
| AC15 | I am adding a card | I click Save twice quickly | Only one card is created |

**Risks:** R6, R7, R17, R20, R2
**Notes:**
- The app never stores full card numbers, only a name and the last 4 digits. This avoids storing sensitive card data at all.
- AC2 and AC3: spaces around the 4 digits are removed. A pasted longer value is rejected with the AC2 message and never cut to 4 digits, because the first 4 digits of a card number are the bank's prefix, not the last 4.
- Card types:
  - **Debit:** spends money from the account directly.
  - **Credit:** a credit limit, repaid from the account in installments or as revolving debt. In BiH, "shopping" and "revolving" cards are credit cards. One card often works in all three ways: installments, deferred payment, revolving.
  - **Charge:** deferred payment; the full debt is taken from the account once a month.
  - **Prepaid:** spends money loaded onto the card in advance.
- A virtual card is a card without a physical plastic (for example an AirCash or Revolut virtual card), used for online payments. "Virtual" is a yes/no flag, separate from the card type, because a virtual card can be debit or prepaid.
- In Phase 1 the card type is only a label, with no logic. A credit card is added under the current account it is repaid from.
- AC9–AC15 were added after the review of the test cases (2026-12-08). AC15 depends on the form alone: the API accepts two cards with the same digits (AC10), so it cannot recognize the second request as a repeat. A card expires every few years and is replaced by a new one, while old expenses keep the old card; that is why cards have the same lifecycle as accounts (active ⇄ archived, deleted only without expenses).
- AC10 when a card is changed (AC11): the question ends with "Save it anyway?" and its button is Save, as the button of the form; when a card is added, it ends with "Add it anyway?" and its button is Add.
- AC10: the question names an archived card because a replacement card often keeps the digits of the expired one, which is archived; the user then knows why the question appears. If the account has both an active and an archived card with these digits, the active one is named.
- AC10 is a warning on the form only. Two cards with the same last 4 digits on one account are possible (a replacement card can keep them), so the API accepts them.
- **Messages that only API clients see** (the form prevents these cases), as errors on the named field:
  - `type`: "Card type must be Debit, Credit, Charge or Prepaid." A missing type is Debit only when adding a card (AC4). Changing a card requires the type, so a request that leaves it out cannot turn a Credit card into Debit. An empty or unknown type is rejected.
  - `accountId`: "A card cannot be moved to another account." (AC8). Sending the card's own account is not a move.
- A card can be added to an archived account. No AC forbids it, and the account can be restored; the card is not offered for new expenses while the account is archived (AC13).
- The cards of an account are in the account details. Cards that can be chosen for a new expense (active cards of active accounts, AC13 and AC14) are listed by `GET /api/cards/for-new-expense`.
- A missing card type in an API request means Debit, the same default as on the form.
- The cards of an archived account are not offered for new expenses, because the account is not offered.
- **API status codes** for cards follow the accounts (US-ACC-04 notes):
  - 201 for a new card and 200 for a successful edit.
  - 204 for delete, archive and restore, also when the card is already in the requested state.
  - 400 for invalid input, and for an edit that moves a card to another account (AC8).
  - 409 for deleting a card with expenses (AC13).
  - 404 for a card or account that does not exist, was deleted, or belongs to another user.
- A purchase with a credit card is recorded once, as an expense with the full amount on the purchase date. Installments and debt repayments are not new expenses. How they are recognized on bank statements is planned for Phase 4 (PLAN.md).
- From Phase 1b on, a card used by a planned expense cannot be deleted either (US-PLN-01/AC9). If it also has expenses, the message of AC13 is shown.

---

### US-ACC-04: View, edit, archive and delete accounts

**As a** user
**I want** to manage my accounts
**so that** my list stays up to date when I close or change an account

**Acceptance criteria**

| ID | Given | When | Then |
|---|---|---|---|
| AC1 | I have accounts | I open the account list | I see name, bank, currency and the account number masked except for the last 4 digits (`****1234`) |
| AC2 | I have an account | I open its details | I can reveal the full account number |
| AC3 | I have an account | I change its name and save | The new name is shown everywhere, including on existing expenses |
| AC4 | An account has 30 expenses | I change its account number | I am asked to confirm: "This account has 30 expenses. The new number applies to all of them." After confirming, the number is changed and the expenses stay linked to the account |
| AC5 | An account has no expenses | I delete it | The account is deleted |
| AC6 | An account has expenses | I try to delete it | Deleting is not allowed; I am offered to archive it instead |
| AC7 | An account is archived | I add a new expense | The archived account is not offered for selection |
| AC8 | An account is archived | I open old expenses and reports | Expenses paid from it still show the account and are counted in reports |
| AC9 | An account is archived | I restore it | It is offered again for new expenses |
| AC10 | An account has expenses | I change its account number to an invalid number, or to the number of another of my accounts | Saving fails with the same messages as in US-ACC-01 (AC5–AC7, AC9, AC11, AC13) |
| AC11 | An account has expenses | I change its number to a number of a different bank | The bank is recognized again from the new number (US-ACC-02) and is shown on the account and on its expenses. Reports are per account, so they do not change |
| AC12 | I cancel the confirmation from AC4 | – | The account number stays unchanged |
| AC13 | An account in KM has expenses | I try to change its currency to EUR | It is not allowed: "Currency cannot be changed for an account with expenses." While the account has no expenses, the currency can be changed |
| AC14 | I have no accounts | I open the account list | I see "No accounts yet." and an Add account button |
| AC15 | I have an online account | I open the account list | It is shown with its provider instead of a bank, and without an account number |
| AC16 | – | An API client requests the account list | Each account has only the last 4 digits of its number; the full number is returned only by the account details |
| AC17 | I have accounts `Plata` and `Štednja` | I rename `Štednja` to `plata` | Saving fails with "You already have an account with this name." (US-ACC-01/AC14) |

**Risks:** R7 (score 6), R13 (score 6), R2, R4, R5, R6, R20
**Notes:**
- Account states: active ⇄ archived. Deleting is possible only from either state while the account has no expenses. This is tested with state transition testing.
- AC16 and AC17 were added after the review of the test cases (2026-12-08). AC10 was extended with US-ACC-01/AC11 and AC13 at the same time. A number that another of my accounts has in a different currency is not a duplicate (US-ACC-01/AC12).
- AC5: deleting an account also deletes its cards. Cards cannot block it: an expense paid with a card is always linked to the card's account too (US-EXP-02/AC10), so a card with expenses means an account with expenses (AC6).
- Archiving an account that is already archived, or restoring an active one, changes nothing and is not an error.
- AC10 and AC17 compare with my **other** accounts. Saving an account with its own number in the other form (domestic or IBAN), or with its own name in another letter case (`Štednja` → `štednja`), is not a duplicate and is saved.
- **API status codes** (what an API client observes):
  - 201 for a new account.
  - 200 for a successful edit.
  - 204 for delete, archive and restore, also when the account is already in the requested state.
  - 400 for invalid input (the messages of US-ACC-01), and for a change of the account type (US-ACC-05/AC7).
  - 409 when the request conflicts with existing data: a duplicate number or name, deleting an account with expenses (AC6), changing the currency of an account with expenses (AC13).
  - 404 for an account that does not exist, was deleted, or belongs to another user (US-AUTH-04/AC4).
- AC4, AC10–AC12: the usual reason to change the number is a typo found after expenses were already entered. All validation rules from US-ACC-01 apply again. AC10–AC12 were added after AC9, so their numbers follow AC9 (IDs are permanent).
- AC4: the details of an account (`GET /api/accounts/{id}`) include `expenseCount`, so the form knows when to ask. The question comes after the number has been checked (AC10), only when the number really changes (a new name alone does not ask), and for one expense the text is "This account has 1 expense. The new number applies to it." After Cancel (AC12) the form stays open with what was typed, and nothing is saved. Added to the app in ET11, step D, together with the test cases of TC-ACC-053.
- AC11: the expense pages show the name of the account (and its card), not the bank, so "shown on its expenses" means that the expenses stay on the account. The bank is shown on the account itself.
- AC13: a wrong account number is usually a typo, so it can be corrected (AC4). A different currency is a different account in the app, so it is added as a new account instead. This holds whether the bank gives the foreign currency account its own number or keeps several currencies under one number (US-ACC-01/AC12). In Phase 4 the account currency is also what the booked amount from the statement is in.
- From Phase 4 the account number is locked once a bank statement has been imported for the account, because the number is then used to match statement lines to the account. Changing it would cause duplicates or unmatched lines on the next import. This becomes a new AC in Phase 4.
- From Phase 1b on, an account used by a planned expense cannot be deleted either (US-PLN-01/AC9). If it also has expenses, the message of AC6 is shown.

---

### US-ACC-05: Add an online account

**As a** user
**I want** to add my online accounts, such as PayPal or AirCash
**so that** I can record expenses paid from their balance

**Acceptance criteria**

| ID | Given | When | Then |
|---|---|---|---|
| AC1 | I am on the new account form | I open it | Account type is set to Bank account; I can change it to Online account |
| AC2 | Account type is Online account | I look at the form | There is no account number, IBAN, country or bank field; there is a provider field |
| AC3 | Account type is Online account | I choose a provider from the list (PayPal, AirCash, Revolut, Wise, Skrill, Payoneer), enter a name and a currency, and save | The account is saved and appears in my account list |
| AC4 | Account type is Online account | The provider is not in the list | I can type the provider name myself; it is offered only to me afterwards (same rule as US-ACC-02/AC4–AC5) |
| AC5 | Account type is Online account | I leave the provider empty | Saving fails with "Provider is required." |
| AC6 | I have an online account | I edit, archive, restore or delete it | The same rules as for bank accounts apply (US-ACC-04), except the rules about the account number |
| AC7 | I have a saved account | I try to change its type (bank to online, or online to bank) | It is not possible: the form does not offer it, and the API rejects it |
| AC8 | Account type is Online account | I enter a provider name longer than 50 characters | Saving fails with "Provider can have at most 50 characters." |

**Risks:** R6, R7, R2
**Notes:**
- An online account holds money that was moved there (for example 100 KM from the current account to AirCash). An expense paid from its balance is charged to the online account, not to the bank account the money came from.
- Moving money from a bank account to an online account is a transfer, not an expense (PLAN.md, Phase 4). Money another person sends to an online account is income (PLAN.md, Phase 5). In Phase 1 neither is recorded, and the balance of an online account is not tracked.
- Stripe is not an online account: it is a service merchants use to charge cards. Paying "via Stripe" is a card payment.
- AC7 was added after the review of the test cases (2026-12-08). A bank account and an online account have different fields, so a change of type is really a new account.
- Account names are unique for all account types (US-ACC-01/AC14).
- Keyboard and screen reader (all stories, ET20): Archive gives the focus to Restore and the other way round, also for a card, and Reveal to Hide. Edit and Add card open on the first field, and Cancel and Save return to the button that opened the form. After a card is deleted, the focus goes to Edit of the card that took its place (or of the last one), or to the heading "Cards" when none is left. An action that fails keeps the focus (see "Keyboard focus" in `docs/architecture.md`).
- Cards on an online account, physical or virtual, are covered by US-ACC-03/AC6 and AC7. They are not repeated here, so each behavior has one AC. Test cases combine them (for example a virtual card on an AirCash account).
