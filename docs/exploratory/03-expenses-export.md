# Session 3: Expenses and Export

**Status:** Planned
**Time box:** 90 minutes
**Risks:** R8 (list results), R9 (export), R11 (session), R12 (accessibility), R18 (two tabs), R19 (amount input), R20 (wrong account or card)
**Data:** The sample user. Microsoft Excel, on Windows with the regional settings for Bosnia and Herzegovina.

## Charter

Explore entering, finding and exporting expenses **the way a person does it at the end of a day**, to find slow or confusing steps, lost input, and lists or files that do not match.

## Ideas

A starting point, not a script.

**Entering**

- Enter ten expenses in a row. What slows you down? What do you have to choose again every time?
- Change the payment method back and forth after choosing an account and a card. Is anything kept or cleared without you noticing?
- Fill in the form, then use Back, Reload or the menu. Is losing the input what you expect?
- Fill in the form, sign out in another tab, then click Save (the same as a session that ended by itself). Is it clear what happened? After signing in, where do you land, and is the input lost?
- Paste amounts copied from a web page, a PDF and Excel.

**Finding**

- Combine a search, a category, an account and a period, open an expense, change it so that it no longer matches, and go back. Is the list where you left it?
- Search for the unusual texts of the sample data: `%`, `_`, `<b>`, the emoji, `Djordja`.
- Go to the last page and delete expenses until the page is empty.
- Look at the merchant of 100 letters and the note of 1000 on a narrow window.

**Export**

- Do the manual test case **TC-CSV-016** (`docs/test-cases/09-export.md`) and write its result into the notes. The sample user has the texts it needs on the 16th of last month: filter the list by that day before the export.
- Export with a filter and compare the number of rows and the sum per currency in Excel with the list.
- Export everything and look at the emoji, the HTML and the longest texts in Excel.

**Keyboard and accessibility** (the last 10 minutes)

- Do the main task of this area without a mouse.
- Open the address of an expense that does not exist. Is the message read by the screen reader, and where does Tab go next?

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
