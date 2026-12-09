# Traceability Matrix

Links every acceptance criterion to the test cases that check it, the automated tests that run them, and the product risks it reduces. The Risks column lists the risks of the test cases written for that AC; positive controls borrowed from another AC are not counted. The priority of each test case comes from its own risk (README). It answers two questions:

- **Is every acceptance criterion tested?** Each row needs at least one positive and one negative test case.
- **What is affected when something changes?** A changed AC shows which test cases and automated tests must be updated.

The method names of the automated tests are listed once per test case, in the second table of each area, so they are not repeated for every AC. **Status** follows the README. The status of an AC is the weakest status of its test cases.

**The control is on the same level as the test it controls.** A UI negative test is paired with a UI positive test, and an API negative test with an API positive test. A row with several levels has a pair on each level.

A positive test case listed for a negative AC is a **positive control**: it shows that the same request or page works in the valid case, so the negative test cannot pass for the wrong reason (for example a request that was never authorized in the first place). Where possible, the control is a step inside the same test case (marked `+ / −`), as in TC-AUTH-026: the same request returns 200 before sign-out and 401 after it.

## Coverage summary

| Area | ACs | ACs with + and − test cases | Automated | Status |
|---|---|---|---|---|
| Authentication | 29 | 29 | 24 | 24 passing in CI, 1 partial, 4 planned |
| Accounts | 60 | 60 | 0 | 77 test cases planned, implementation not started |
| Categories | 21 | – | – | Test cases not written yet |
| Expenses | 55 | – | – | Test cases not written yet |

## Authentication

### Acceptance criteria

| AC | Risks | Positive test cases | Negative test cases | Levels | Status |
|---|---|---|---|---|---|
| US-AUTH-01/AC1 | R6 | TC-AUTH-001, TC-AUTH-002, TC-AUTH-034 | TC-AUTH-003, TC-AUTH-010, TC-AUTH-034 | UI, API, DB | Passing in CI |
| US-AUTH-01/AC2 | R2 | TC-AUTH-002 | TC-AUTH-003, TC-AUTH-033 | API, Integration, DB | Passing in CI |
| US-AUTH-01/AC3 | R2 | TC-AUTH-004 (first registration stored normalized) | TC-AUTH-004 | API, DB | Passing in CI |
| US-AUTH-01/AC4 | R6 | TC-AUTH-005 (valid emails), TC-AUTH-002 (API), TC-AUTH-001 (UI) | TC-AUTH-005, TC-AUTH-006, TC-AUTH-011 | Unit, API, UI | Passing in CI |
| US-AUTH-01/AC5 | R6 | TC-AUTH-007 (8 characters), TC-AUTH-009 (8 characters, API), TC-AUTH-002 (API), TC-AUTH-001 (UI) | TC-AUTH-007, TC-AUTH-009, TC-AUTH-011 | Unit, API, UI | Passing in CI |
| US-AUTH-01/AC6 | R6 | TC-AUTH-007 | TC-AUTH-007 (7 and 129 characters) | Unit | Passing in CI |
| US-AUTH-01/AC7 | R6 | TC-AUTH-008 | TC-AUTH-008 | Unit | Passing in CI |
| US-AUTH-01/AC8 | R6 | TC-AUTH-001 (matching confirmation) | TC-AUTH-010 | UI, API (confirmation is not sent to the API) | Passing in CI |
| US-AUTH-01/AC9 | R2 | TC-AUTH-012 (user can sign in) | TC-AUTH-012 (plain password not stored, password and hash not returned) | Integration, DB | Passing in CI |
| US-AUTH-01/AC10 | R2 | TC-AUTH-013 | TC-AUTH-013 (no changes of another user copied) | API | Planned |
| US-AUTH-02/AC1 | R11 | TC-AUTH-014 (UI), TC-AUTH-016 (API control) | TC-AUTH-036 (UI), TC-AUTH-016 (API) | UI, API | Passing in CI |
| US-AUTH-02/AC2 | R11 | TC-AUTH-015 | TC-AUTH-015 (one character different) | API | Passing in CI |
| US-AUTH-02/AC3 | R2, R11 | TC-AUTH-016 (control: correct password), TC-AUTH-014 (UI) | TC-AUTH-016, TC-AUTH-036 (UI) | API, UI | Passing in CI |
| US-AUTH-02/AC4 | R2, R11 | TC-AUTH-016 (control: known email), TC-AUTH-014 (UI) | TC-AUTH-017, TC-AUTH-036 (UI) | API, UI | Passing in CI |
| US-AUTH-02/AC5 | R2 | TC-AUTH-018 (4 failures, not locked) | TC-AUTH-018 (5 failures, locked) | Integration | Passing in CI |
| US-AUTH-02/AC6 | R2 | TC-AUTH-019 (5:00) | TC-AUTH-019 (4:59) | Integration | Passing in CI |
| US-AUTH-02/AC7 | R2 | TC-AUTH-019, TC-AUTH-020 | TC-AUTH-019 (4:59) | Integration | Passing in CI |
| US-AUTH-02/AC8 | R2 | TC-AUTH-021 | TC-AUTH-021 (5th failure locks) | Integration | Passing in CI |
| US-AUTH-02/AC9 | R11, R2 | TC-AUTH-022 | TC-AUTH-023 | UI | Passing in CI |
| US-AUTH-02/AC10 | R2 | TC-AUTH-038 (control: Secure in Production) | TC-AUTH-038 (Development has no Secure) | Integration, UI | Passing in CI |
| US-AUTH-03/AC1 | R11 | TC-AUTH-024 | TC-AUTH-035 | UI | Passing in CI |
| US-AUTH-03/AC2 | R11 | TC-AUTH-025 (control: data visible before sign-out) | TC-AUTH-025 | UI | Partial |
| US-AUTH-03/AC3 | R11 | TC-AUTH-026 (control: 200 before sign-out) | TC-AUTH-026 | API | Passing in CI |
| US-AUTH-03/AC4 | R11 | TC-AUTH-037 (control: sign-out works when the server is available) | TC-AUTH-037 | UI, Unit | Passing in CI |
| US-AUTH-04/AC1 | R11 | TC-AUTH-027 (signed in, every page opens) | TC-AUTH-027 | UI | Passing in CI |
| US-AUTH-04/AC2 | R2 | TC-AUTH-028 (control: with a session), TC-AUTH-029 | TC-AUTH-028 | API | Passing in CI |
| US-AUTH-04/AC3 | R2 | TC-AUTH-030, TC-ACC-072 | TC-AUTH-030, TC-ACC-072 | API | Planned |
| US-AUTH-04/AC4 | R2 | TC-AUTH-031 (control: own expense), TC-ACC-073, TC-ACC-074 (control: own account and card) | TC-AUTH-031, TC-ACC-073, TC-ACC-074 | API, DB | Planned |
| US-AUTH-04/AC5 | R2 | TC-AUTH-032 (own account and category) | TC-AUTH-032 | API, DB | Planned |

### Automated tests per test case

The level in front of a name is the test project (`tests/ExpenseTracker.UnitTests`, `IntegrationTests`, `ApiTests`, `UiTests`). 33 test cases are automated, 1 is partial and 4 wait for later features.

| Test case | Status | Automated tests | Note |
|---|---|---|---|
| TC-AUTH-001 | Passing in CI | UI: `RegisterTests.Registering_through_the_form_signs_the_user_in_and_shows_the_empty_expense_list` |  |
| TC-AUTH-002 | Passing in CI | API: `RegisterTests.Registration_stores_exactly_one_user` |  |
| TC-AUTH-003 | Passing in CI | API: `RegisterTests.Registration_with_an_existing_email_is_rejected` |  |
| TC-AUTH-004 | Passing in CI | API: `RegisterTests.Email_is_compared_without_case_and_surrounding_spaces`<br>Unit: `EmailRulesTests.Email_is_normalized_to_trimmed_lower_case` |  |
| TC-AUTH-005 | Passing in CI | Unit: `EmailRulesTests.Valid_email_is_accepted`<br>Unit: `EmailRulesTests.Invalid_email_is_rejected`<br>Unit: `EmailRulesTests.Email_length_is_limited_to_254_characters` |  |
| TC-AUTH-006 | Passing in CI | API: `RegisterTests.Invalid_email_is_rejected` |  |
| TC-AUTH-007 | Passing in CI | Unit: `PasswordRulesTests.Password_shorter_than_8_characters_is_rejected`<br>Unit: `PasswordRulesTests.Password_at_a_length_boundary_is_accepted`<br>Unit: `PasswordRulesTests.Password_longer_than_128_characters_is_rejected` |  |
| TC-AUTH-008 | Passing in CI | Unit: `PasswordRulesTests.Password_without_a_letter_or_a_digit_is_rejected`<br>Unit: `PasswordRulesTests.Password_with_a_letter_and_a_digit_is_accepted` |  |
| TC-AUTH-009 | Passing in CI | API: `RegisterTests.Password_length_boundary_is_8_characters` |  |
| TC-AUTH-010 | Passing in CI | UI: `RegisterTests.Different_password_confirmation_is_rejected_and_no_user_is_created` |  |
| TC-AUTH-011 | Passing in CI | UI: `RegisterTests.Validation_messages_are_shown_next_to_the_fields_and_nothing_is_sent_until_fixed` |  |
| TC-AUTH-012 | Passing in CI | Integration: `RegistrationTests.Registration_response_contains_neither_the_password_nor_the_hash`<br>Integration: `UserStorageTests.Password_is_stored_only_as_a_hash` |  |
| TC-AUTH-013 | Planned | – | Needs categories |
| TC-AUTH-014 | Passing in CI | UI: `SignInTests.Signing_in_through_the_form_shows_the_expense_list` |  |
| TC-AUTH-015 | Passing in CI | API: `SignInTests.Email_case_and_surrounding_spaces_are_ignored_at_sign_in` |  |
| TC-AUTH-016 | Passing in CI | API: `SignInTests.Wrong_password_is_rejected` |  |
| TC-AUTH-017 | Passing in CI | API: `SignInTests.Unknown_email_gets_the_same_answer_as_a_wrong_password` |  |
| TC-AUTH-018 | Passing in CI | Integration: `LockoutTests.Four_failed_attempts_do_not_lock_the_account`<br>Integration: `LockoutTests.Fifth_failed_attempt_locks_the_account` |  |
| TC-AUTH-019 | Passing in CI | Integration: `LockoutTests.Account_stays_locked_until_five_minutes_have_passed` |  |
| TC-AUTH-020 | Passing in CI | Integration: `LockoutTests.Counter_starts_again_after_the_lockout_ends` |  |
| TC-AUTH-021 | Passing in CI | Integration: `LockoutTests.Successful_sign_in_resets_the_counter` |  |
| TC-AUTH-022 | Passing in CI | UI: `SignInTests.After_signing_in_the_user_returns_to_the_page_they_asked_for`<br>Unit: `ReturnUrlRulesTests.Address_inside_the_app_is_accepted` |  |
| TC-AUTH-023 | Passing in CI | UI: `SignInTests.Return_address_to_another_site_is_ignored`<br>Unit: `ReturnUrlRulesTests.Address_to_another_site_is_replaced_with_the_start_page`<br>Unit: `ReturnUrlRulesTests.Encoded_slashes_are_not_decoded_and_stay_inside_the_app`<br>Unit: `ReturnUrlRulesTests.Invisible_and_look_alike_characters_stay_inside_the_app` |  |
| TC-AUTH-024 | Passing in CI | UI: `SignOutTests.Signing_out_shows_the_sign_in_page_at_exactly_login` |  |
| TC-AUTH-025 | Partial | UI: `SignOutTests.After_signing_out_the_back_button_and_a_direct_address_lead_to_sign_in` | There are no expenses yet: the placeholder page is checked, not that an expense disappears |
| TC-AUTH-026 | Passing in CI | API: `SessionTests.Old_session_is_rejected_after_sign_out` |  |
| TC-AUTH-027 | Passing in CI | UI: `ProtectedPagesTests.Protected_page_needs_sign_in` | Covers every page that exists today; new pages are picked up automatically |
| TC-AUTH-028 | Passing in CI | API: `EndpointProtectionTests.Every_endpoint_requires_a_session` |  |
| TC-AUTH-029 | Passing in CI | API: `SessionTests.Public_endpoints_work_without_a_session` |  |
| TC-AUTH-030 | Planned | – | Needs accounts, categories and expenses. The accounts part is TC-ACC-072 |
| TC-AUTH-031 | Planned | – | Needs expenses. The same check for accounts and cards is TC-ACC-073 and 074 |
| TC-AUTH-032 | Planned | – | Needs accounts, categories and expenses |
| TC-AUTH-033 | Passing in CI | Integration: `RegistrationTests.Two_registrations_with_the_same_email_at_the_same_moment_create_one_user`<br>Integration: `UserStorageTests.Database_rejects_a_second_user_with_the_same_email`<br>Integration: `DatabaseSchemaTests.Email_index_is_unique` |  |
| TC-AUTH-034 | Passing in CI | API: `RegisterTests.Password_is_not_trimmed`<br>Unit: `PasswordRulesTests.Password_is_not_trimmed` |  |
| TC-AUTH-035 | Passing in CI | UI: `SignOutTests.Signing_out_in_a_second_tab_after_the_session_ended_still_leads_to_sign_in`<br>Unit: `AuthApiTests.Sign_out_succeeds_when_the_session_is_ended_or_was_already_gone` |  |
| TC-AUTH-036 | Passing in CI | UI: `SignInTests.Wrong_credentials_show_one_message_and_keep_the_user_signed_out` |  |
| TC-AUTH-037 | Passing in CI | UI: `SignOutTests.Sign_out_that_the_server_does_not_confirm_keeps_the_user_signed_in`<br>Unit: `AuthApiTests.Sign_out_fails_when_the_server_answers_with_an_error`<br>Unit: `AuthApiTests.Sign_out_fails_when_the_server_cannot_be_reached`<br>Unit: `AuthApiTests.Sign_out_fails_on_timeout` |  |
| TC-AUTH-038 | Passing in CI | Integration: `SessionCookieTests.Session_cookie_is_HttpOnly_and_SameSite_Lax_and_Secure_in_production`<br>UI: `SessionCookieTests.Session_cookie_is_not_readable_by_page_scripts_after_signing_in` |  |

## Accounts and Cards

### Acceptance criteria

Where a test case of a neighboring AC is the positive or negative counterpart, it is named with the reason in brackets (README, rules). The Risks column lists only the risks of the test cases written for the AC; the Levels column lists the levels of every test case in the row, borrowed ones included. US-ACC-01/AC11–AC16, US-ACC-03/AC9–AC15, US-ACC-04/AC16–AC17 and US-ACC-05/AC7 were added while the test cases were written. TC-ACC-075 (accessibility) has no acceptance criterion: it checks risk R12 on the account pages.

| AC | Risks | Positive test cases | Negative test cases | Levels | Status |
|---|---|---|---|---|---|
| US-ACC-01/AC1 | R4, R6 | TC-ACC-001, TC-ACC-023 | TC-ACC-023 | API, UI | Planned |
| US-ACC-01/AC2 | R4 | TC-ACC-001, TC-ACC-003, TC-ACC-011 | TC-ACC-003, TC-ACC-011, TC-ACC-025 | Unit, API, UI, DB | Planned |
| US-ACC-01/AC3 | R4 | TC-ACC-004, TC-ACC-012, TC-ACC-013 | TC-ACC-004, TC-ACC-012, TC-ACC-013 | Unit, API, UI, DB | Planned |
| US-ACC-01/AC4 | R4 | TC-ACC-002, TC-ACC-004, TC-ACC-005, TC-ACC-012 | TC-ACC-004, TC-ACC-005, TC-ACC-012 | Unit, API, UI, DB | Planned |
| US-ACC-01/AC5 | R4 | TC-ACC-003, TC-ACC-004, TC-ACC-005, TC-ACC-011, TC-ACC-001 (valid number saved on the form) | TC-ACC-003, TC-ACC-004, TC-ACC-005, TC-ACC-011, TC-ACC-024 | Unit, API, UI, DB | Planned |
| US-ACC-01/AC6 | R4 | TC-ACC-006, TC-ACC-011 | TC-ACC-006, TC-ACC-011 | Unit, API, DB | Planned |
| US-ACC-01/AC7 | R4 | TC-ACC-011, TC-ACC-004 (known country codes) | TC-ACC-007, TC-ACC-011 | Unit, API, DB | Planned |
| US-ACC-01/AC8 | R4 | TC-ACC-002, TC-ACC-009, TC-ACC-050 | TC-ACC-050, TC-ACC-010 (forbidden characters) | Unit, API, UI, DB | Planned |
| US-ACC-01/AC9 | R4, R2, R17 | TC-ACC-014, TC-ACC-015, TC-ACC-016, TC-ACC-018 | TC-ACC-014, TC-ACC-015, TC-ACC-017, TC-ACC-018, TC-ACC-062 | Integration, API, DB | Planned |
| US-ACC-01/AC10 | R6, R4 | TC-ACC-019, TC-ACC-001 (valid name saved on the form) | TC-ACC-019, TC-ACC-024 | Unit, API, UI | Planned |
| US-ACC-01/AC11 | R4 | TC-ACC-003, TC-ACC-008, TC-ACC-011, TC-ACC-013 | TC-ACC-003, TC-ACC-008, TC-ACC-010, TC-ACC-011, TC-ACC-013 | Unit, API, DB | Planned |
| US-ACC-01/AC12 | R4 | TC-ACC-015 | TC-ACC-015 | API, DB | Planned |
| US-ACC-01/AC13 | R4, R6 | TC-ACC-011, TC-ACC-022, TC-ACC-001 (number entered on the form) | TC-ACC-011, TC-ACC-022, TC-ACC-024 | Unit, API, UI, DB | Planned |
| US-ACC-01/AC14 | R6, R17 | TC-ACC-020, TC-ACC-021 | TC-ACC-020, TC-ACC-021 | Integration, API, DB | Planned |
| US-ACC-01/AC15 | R6 | TC-ACC-023 | TC-ACC-023 | API, UI | Planned |
| US-ACC-01/AC16 | R17 | TC-ACC-076 | TC-ACC-076 | API, UI | Planned |
| US-ACC-02/AC1 | R5 | TC-ACC-026, TC-ACC-027, TC-ACC-028, TC-ACC-001, TC-ACC-002 (bank recognized on the form and in the API) | TC-ACC-028, TC-ACC-029 | Unit, API, UI, DB | Planned |
| US-ACC-02/AC2 | R5 | TC-ACC-030 | TC-ACC-030 | Unit, UI | Planned |
| US-ACC-02/AC3 | R5 | TC-ACC-031 | TC-ACC-031 | Unit, API | Planned |
| US-ACC-02/AC4 | R5 | TC-ACC-032 | TC-ACC-032 | API, UI | Planned |
| US-ACC-02/AC5 | R2 | TC-ACC-033 | TC-ACC-033 | API | Planned |
| US-ACC-02/AC6 | R6 | TC-ACC-078 | TC-ACC-078 | Unit, API | Planned |
| US-ACC-03/AC1 | R20 | TC-ACC-034, TC-ACC-035 | TC-ACC-034, TC-ACC-074 (no card on another user's account) | API, UI, DB | Planned |
| US-ACC-03/AC2 | R6 | TC-ACC-036 | TC-ACC-036 | Unit, API | Planned |
| US-ACC-03/AC3 | R20, R6 | TC-ACC-034, TC-ACC-036 (4 digits accepted) | TC-ACC-034, TC-ACC-037 | Unit, API, UI, DB | Planned |
| US-ACC-03/AC4 | R20 | TC-ACC-034, TC-ACC-035, TC-ACC-038 | TC-ACC-034, TC-ACC-038 | API, UI, DB | Planned |
| US-ACC-03/AC5 | R20 | TC-ACC-034 | TC-ACC-034 | UI | Planned |
| US-ACC-03/AC6 | R20 | TC-ACC-039 | TC-ACC-039, TC-ACC-074 (no card on another user's online account) | API, UI, DB | Planned |
| US-ACC-03/AC7 | R20 | TC-ACC-039 | TC-ACC-039 | API, UI | Planned |
| US-ACC-03/AC8 | R20 | TC-ACC-040 | TC-ACC-040 | API, DB | Planned |
| US-ACC-03/AC9 | R6 | TC-ACC-041 | TC-ACC-041 | Unit, API | Planned |
| US-ACC-03/AC10 | – | TC-ACC-042, TC-ACC-043 | TC-ACC-042, TC-ACC-043 | API, UI | Planned |
| US-ACC-03/AC11 | R6 | TC-ACC-043, TC-ACC-044 | TC-ACC-043, TC-ACC-044 | API, UI, DB | Planned |
| US-ACC-03/AC12 | R7 | TC-ACC-045 | TC-ACC-045 | API, DB | Planned |
| US-ACC-03/AC13 | R7, R20 | TC-ACC-045, TC-ACC-046, TC-ACC-047, TC-ACC-048 | TC-ACC-045, TC-ACC-046, TC-ACC-047 | API, UI, DB | Planned |
| US-ACC-03/AC14 | R7, R20 | TC-ACC-045, TC-ACC-047 | TC-ACC-045, TC-ACC-047 | API, UI, DB | Planned |
| US-ACC-03/AC15 | R17 | TC-ACC-077 | TC-ACC-077 | API, UI | Planned |
| US-ACC-04/AC1 | – | TC-ACC-049 | TC-ACC-049 | API, UI | Planned |
| US-ACC-04/AC2 | – | TC-ACC-049, TC-ACC-050 | TC-ACC-049, TC-ACC-050, TC-ACC-073 (another user's number is not revealed) | API, UI, DB | Planned |
| US-ACC-04/AC3 | – | TC-ACC-051 | TC-ACC-052 (rename to an existing name) | API, UI | Planned |
| US-ACC-04/AC4 | R7 | TC-ACC-053 | TC-ACC-053 | UI, DB | Planned |
| US-ACC-04/AC5 | R7 | TC-ACC-056, TC-ACC-058 | TC-ACC-058 | API, DB | Planned |
| US-ACC-04/AC6 | R7 | TC-ACC-057 | TC-ACC-057 | API, UI, DB | Planned |
| US-ACC-04/AC7 | R20 | TC-ACC-059 | TC-ACC-059 | API, UI | Planned |
| US-ACC-04/AC8 | R7 | TC-ACC-060 | TC-ACC-059 (archived account not offered for new expenses) | API, UI | Planned |
| US-ACC-04/AC9 | R7, R20 | TC-ACC-058, TC-ACC-059 | TC-ACC-058, TC-ACC-059 | API, UI | Planned |
| US-ACC-04/AC10 | R4 | TC-ACC-054 | TC-ACC-054 | API | Planned |
| US-ACC-04/AC11 | R5 | TC-ACC-055 | TC-ACC-055 | API, UI | Planned |
| US-ACC-04/AC12 | R7 | TC-ACC-053 | TC-ACC-053 | UI, DB | Planned |
| US-ACC-04/AC13 | R13, R4 | TC-ACC-061 | TC-ACC-061, TC-ACC-062 | API, DB | Planned |
| US-ACC-04/AC14 | – | TC-ACC-063 | TC-ACC-063 | UI | Planned |
| US-ACC-04/AC15 | – | TC-ACC-064 | TC-ACC-064 | UI | Planned |
| US-ACC-04/AC16 | – | TC-ACC-049 | TC-ACC-049 | API, UI | Planned |
| US-ACC-04/AC17 | R6 | TC-ACC-052 | TC-ACC-052 | API | Planned |
| US-ACC-05/AC1 | – | TC-ACC-065 | TC-ACC-065 | UI | Planned |
| US-ACC-05/AC2 | R6 | TC-ACC-065, TC-ACC-066 (online account without bank fields is stored) | TC-ACC-065, TC-ACC-067 | API, UI, DB | Planned |
| US-ACC-05/AC3 | R6 | TC-ACC-066 | TC-ACC-067 (online account with bank fields is not saved) | API, UI, DB | Planned |
| US-ACC-05/AC4 | R2 | TC-ACC-069 | TC-ACC-069 | API, DB | Planned |
| US-ACC-05/AC5 | R6 | TC-ACC-068 | TC-ACC-068 | Unit, API | Planned |
| US-ACC-05/AC6 | R7 | TC-ACC-070 | TC-ACC-070 | API | Planned |
| US-ACC-05/AC7 | R6 | TC-ACC-071 | TC-ACC-071 | API, UI | Planned |
| US-ACC-05/AC8 | R6 | TC-ACC-079 | TC-ACC-079 | Unit, API | Planned |

### Automated tests per test case

No test is automated yet. Test cases that depend on expenses stay Planned or become Partial when accounts are implemented (see the notes in `02-accounts.md`).

| Test case | Status | Automated tests | Note |
|---|---|---|---|
| TC-ACC-001 | Planned | – |  |
| TC-ACC-002 | Planned | – |  |
| TC-ACC-003 | Planned | – |  |
| TC-ACC-004 | Planned | – |  |
| TC-ACC-005 | Planned | – |  |
| TC-ACC-006 | Planned | – |  |
| TC-ACC-007 | Planned | – |  |
| TC-ACC-008 | Planned | – |  |
| TC-ACC-009 | Planned | – |  |
| TC-ACC-010 | Planned | – |  |
| TC-ACC-011 | Planned | – |  |
| TC-ACC-012 | Planned | – |  |
| TC-ACC-013 | Planned | – |  |
| TC-ACC-014 | Planned | – |  |
| TC-ACC-015 | Planned | – |  |
| TC-ACC-016 | Planned | – |  |
| TC-ACC-017 | Planned | – |  |
| TC-ACC-018 | Planned | – |  |
| TC-ACC-019 | Planned | – |  |
| TC-ACC-020 | Planned | – |  |
| TC-ACC-021 | Planned | – |  |
| TC-ACC-022 | Planned | – |  |
| TC-ACC-023 | Planned | – |  |
| TC-ACC-024 | Planned | – |  |
| TC-ACC-025 | Planned | – |  |
| TC-ACC-026 | Planned | – |  |
| TC-ACC-027 | Planned | – |  |
| TC-ACC-028 | Planned | – |  |
| TC-ACC-029 | Planned | – |  |
| TC-ACC-030 | Planned | – |  |
| TC-ACC-031 | Planned | – |  |
| TC-ACC-032 | Planned | – |  |
| TC-ACC-033 | Planned | – |  |
| TC-ACC-034 | Planned | – |  |
| TC-ACC-035 | Planned | – |  |
| TC-ACC-036 | Planned | – |  |
| TC-ACC-037 | Planned | – |  |
| TC-ACC-038 | Planned | – |  |
| TC-ACC-039 | Planned | – |  |
| TC-ACC-040 | Planned | – |  |
| TC-ACC-041 | Planned | – |  |
| TC-ACC-042 | Planned | – |  |
| TC-ACC-043 | Planned | – |  |
| TC-ACC-044 | Planned | – |  |
| TC-ACC-045 | Planned | – |  |
| TC-ACC-046 | Planned | – | Needs expenses |
| TC-ACC-047 | Planned | – | UI part needs the expense form |
| TC-ACC-048 | Planned | – | Needs expenses |
| TC-ACC-049 | Planned | – |  |
| TC-ACC-050 | Planned | – |  |
| TC-ACC-051 | Planned | – | Expense part needs expenses |
| TC-ACC-052 | Planned | – |  |
| TC-ACC-053 | Planned | – | Part with expenses needs expenses |
| TC-ACC-054 | Planned | – |  |
| TC-ACC-055 | Planned | – | Expense part needs expenses |
| TC-ACC-056 | Planned | – |  |
| TC-ACC-057 | Planned | – | Needs expenses |
| TC-ACC-058 | Planned | – |  |
| TC-ACC-059 | Planned | – | UI part needs the expense form |
| TC-ACC-060 | Planned | – | Needs expenses and reports (Phase 1b) |
| TC-ACC-061 | Planned | – | Part with an expense needs expenses |
| TC-ACC-062 | Planned | – |  |
| TC-ACC-063 | Planned | – |  |
| TC-ACC-064 | Planned | – |  |
| TC-ACC-065 | Planned | – |  |
| TC-ACC-066 | Planned | – |  |
| TC-ACC-067 | Planned | – |  |
| TC-ACC-068 | Planned | – |  |
| TC-ACC-069 | Planned | – |  |
| TC-ACC-070 | Planned | – |  |
| TC-ACC-071 | Planned | – |  |
| TC-ACC-072 | Planned | – |  |
| TC-ACC-073 | Planned | – |  |
| TC-ACC-074 | Planned | – |  |
| TC-ACC-075 | Planned | – |  |
| TC-ACC-076 | Planned | – |  |
| TC-ACC-077 | Planned | – |  |
| TC-ACC-078 | Planned | – |  |
| TC-ACC-079 | Planned | – |  |