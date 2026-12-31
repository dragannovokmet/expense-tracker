# Session 2: Accounts and Cards

**Status:** Planned
**Time box:** 60 minutes
**Risks:** R4 (account numbers), R5 (bank recognition), R7 (archived accounts), R12 (accessibility), R20 (wrong account or card)
**Data:** The sample user. Account numbers from the test cases (`docs/test-cases/02-accounts.md`), **never real ones**.

## Charter

Explore adding and changing accounts and cards **with numbers copied from real places** (a PDF, a web page, a phone message), to find input that is refused without a clear reason, or accepted wrongly.

## Ideas

A starting point, not a script.

**Entering a number**

- Paste numbers with spaces, dashes, a tab, a label in front (`IBAN: BA39…`), or in lower case. Is the message helpful each time?
- Type a number slowly and watch the country and the bank: do they change at the right moment, and back again when you delete digits?
- Switch between bank and online account in the middle of the form. What happens to what you typed?

**Changing things that are in use**

- Change the number of an account with expenses, cancel, and change it again.
- Archive an account whose card is chosen in an open expense form in another tab.
- Restore the archived account. Are its cards and expenses as before?

**Many accounts and cards**

- Add accounts with similar names (`PayPal - EUR`, `PayPal - USD`) and two cards with the same last 4 digits. Can you choose the right one on the expense form?
- Use names of 50 characters on a narrow window (390 px).

**Keyboard and accessibility** (the last 10 minutes)

- Do the main task of this area without a mouse.
- Does the focus go to a sensible place after every action of the account and of its cards ("Keyboard focus" in `docs/architecture.md`)?

## Notes

| | |
|---|---|
| **Tester** | |
| **Date and duration** | |
| **Commit** | |
| **Browser and window** | |
| **Sample data (seed)** | |

**What was explored**

**What was not reached, and why**

## Findings

| ID | Type | What happened | Decision or link |
|---|---|---|---|
