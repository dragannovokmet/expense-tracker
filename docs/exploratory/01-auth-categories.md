# Session 1: Authentication and Categories

**Status:** Planned
**Time box:** 60 minutes
**Risks:** R2 (data of another user), R7 (archived categories), R11 (session), R12 (accessibility)
**Data:** The sample user, and a second new user registered by hand.

## Charter

Explore signing in, signing out and managing categories **as a person who makes mistakes and uses several tabs**, to find places where the app confuses them, loses what they typed, or shows data after sign-out.

## Ideas

A starting point, not a script.

**Two users in one browser**

- Sign out in one tab while another tab shows expenses. What does the other tab show, and what does its next click do?
- Then sign in as the second user in the first tab and go back to the other tab. Is anything of the first user still on the screen, or saved under the second user?
- Use Back after signing out.

**Mistakes**

- Let the browser's password manager fill in the forms. Paste an email with spaces.
- Register, leave the form half filled, go to sign-in and come back.
- Open a link to an inner page while signed out, fail the sign-in once, then succeed. Where do you land?
- Sign in with a wrong password for an email that has an account and for one that has not, a few times each. Is the difference in response time visible (the notes of TC-AUTH-017)? Stop before the fifth wrong attempt, which locks the account.

**Categories in daily use**

- A new user looks at the category page for the first time: is it clear what Archive does compared with Delete?
- Rename and recolor a category that has expenses, then look at every page that shows it.
- Give several categories the same color, and one a name of 30 wide letters. Can you still tell them apart in lists and charts?
- Archive a category while a form that uses it is open in another tab.

**Keyboard and accessibility** (the last 10 minutes)

- Do the main task of this area without a mouse.
- Known: on the category page the focus is lost after Archive, Restore and Save, and after saving with Enter. Write down where it should go.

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
