# Traceability Matrix

Links every acceptance criterion to the test cases that check it, the automated tests that run them, and the product risks it reduces. The Risks column lists the risks of the test cases written for that AC; positive controls borrowed from another AC are not counted. The priority of each test case comes from its own risk (README). It answers two questions:

- **Is every acceptance criterion tested?** Each row needs at least one positive and one negative test case.
- **What is affected when something changes?** A changed AC shows which test cases and automated tests must be updated.

The method names of the automated tests are listed once per test case, in the second table of each area, so they are not repeated for every AC. **Status** follows the README. The status of an AC is the weakest status of its test cases. A control borrowed from a feature that is not built yet (as TC-EXP-038 in US-ACC-04/AC5 was, until the expenses were built) does not lower the status of an AC that its own test cases already cover.

**The control is on the same level as the test it controls.** A UI negative test is paired with a UI positive test, and an API negative test with an API positive test. A row with several levels has a pair on each level.

A positive test case listed for a negative AC is a **positive control**: it shows that the same request or page works in the valid case, so the negative test cannot pass for the wrong reason (for example a request that was never authorized in the first place). Where possible, the control is a step inside the same test case (marked `+ / −`), as in TC-AUTH-026: the same request returns 200 before sign-out and 401 after it.

## Coverage summary

The first two columns count acceptance criteria; the others count test cases (the second table of each area).

| Area | ACs | ACs with + and − test cases | Test cases | Passing in CI | Automated | Partial | Planned | Manual |
|---|---|---|---|---|---|---|---|---|
| Authentication | 29 | 29 | 38 | 38 | 0 | 0 | 0 | 0 |
| Accounts | 62 | 62 | 82 | 82 | 0 | 0 | 0 | 0 |
| Categories | 31 | 31 | 33 | 33 | 0 | 0 | 0 | 0 |
| Expenses | 74 | 74 | 66 | 66 | 0 | 0 | 0 | 0 |
| Reports | 37 | 37 | 33 | 33 | 0 | 0 | 0 | 0 |
| Budget | 54 | 54 | 41 | 41 | 0 | 0 | 0 | 0 |
| Planned Expenses | 98 | 98 | 68 | 68 | 0 | 0 | 0 | 0 |
| Groups | 46 | 46 | 28 | 28 | 0 | 0 | 0 | 0 |
| Export | 19 | 19 | 17 | 16 | 0 | 0 | 0 | 1 |
| Dashboard | 51 | 51 | 28 | 28 | 0 | 0 | 0 | 0 |

A manual test case does not lower the status of an AC whose automated test cases cover it.

## Authentication

### Acceptance criteria

| AC | Risks | Positive test cases | Negative test cases | Levels | Status |
|---|---|---|---|---|---|
| US-AUTH-01/AC1 | R6 | TC-AUTH-001, TC-AUTH-002, TC-AUTH-034 | TC-AUTH-003, TC-AUTH-010, TC-AUTH-034 | UI, API, DB | Passing in CI |
| US-AUTH-01/AC2 | R2 | TC-AUTH-002 | TC-AUTH-003, TC-AUTH-033 | API, Integration, DB | Passing in CI |
| US-AUTH-01/AC3 | R2 | TC-AUTH-004 (first registration stored normalized) | TC-AUTH-004 | API, DB | Passing in CI |
| US-AUTH-01/AC4 | R6 | TC-AUTH-005 (valid emails), TC-AUTH-002 (API), TC-AUTH-001 (UI) | TC-AUTH-005, TC-AUTH-006, TC-AUTH-011 | Unit, API, UI, DB | Passing in CI |
| US-AUTH-01/AC5 | R6 | TC-AUTH-007 (8 characters), TC-AUTH-009 (8 characters, API), TC-AUTH-002 (API), TC-AUTH-001 (UI) | TC-AUTH-007, TC-AUTH-009, TC-AUTH-011 | Unit, API, UI, DB | Passing in CI |
| US-AUTH-01/AC6 | R6 | TC-AUTH-007 | TC-AUTH-007 (7 and 129 characters) | Unit | Passing in CI |
| US-AUTH-01/AC7 | R6 | TC-AUTH-008 | TC-AUTH-008 | Unit | Passing in CI |
| US-AUTH-01/AC8 | R6 | TC-AUTH-001 (matching confirmation) | TC-AUTH-010 | UI, API (confirmation is not sent to the API) | Passing in CI |
| US-AUTH-01/AC9 | R2 | TC-AUTH-012 (user can sign in) | TC-AUTH-012 (plain password not stored, password and hash not returned) | Integration, DB | Passing in CI |
| US-AUTH-01/AC10 | R2 | TC-AUTH-013 | TC-AUTH-013 (no changes of another user copied) | API | Passing in CI |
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
| US-AUTH-03/AC2 | R11 | TC-AUTH-025 (control: data visible before sign-out) | TC-AUTH-025 | UI | Passing in CI |
| US-AUTH-03/AC3 | R11 | TC-AUTH-026 (control: 200 before sign-out) | TC-AUTH-026 | API | Passing in CI |
| US-AUTH-03/AC4 | R11 | TC-AUTH-037 (control: sign-out works when the server is available) | TC-AUTH-037 | UI, Unit | Passing in CI |
| US-AUTH-04/AC1 | R11 | TC-AUTH-027 (signed in, every page opens) | TC-AUTH-027 | UI | Passing in CI |
| US-AUTH-04/AC2 | R2 | TC-AUTH-028 (control: with a session), TC-AUTH-029 | TC-AUTH-028 | API | Passing in CI |
| US-AUTH-04/AC3 | R2 | TC-AUTH-030, TC-ACC-072, TC-CAT-031 | TC-AUTH-030, TC-ACC-072, TC-CAT-031 | API | Passing in CI |
| US-AUTH-04/AC4 | R2 | TC-AUTH-031 (control: own expense), TC-ACC-073, TC-ACC-074 (control: own account and card), TC-CAT-032 (control: own category) | TC-AUTH-031, TC-ACC-073, TC-ACC-074, TC-CAT-032 | API, DB | Passing in CI |
| US-AUTH-04/AC5 | R2 | TC-AUTH-032 (own account and category) | TC-AUTH-032 | API, DB | Passing in CI |

### Automated tests per test case

The level in front of a name is the test project (`tests/ExpenseTracker.UnitTests`, `IntegrationTests`, `ApiTests`, `UiTests`). All 38 test cases are passing in CI; TC-AUTH-001 and TC-AUTH-014 end on the dashboard since ET19. TC-AUTH-025 checks the expense list of a real expense since the expense pages exist (ET11).

| Test case | Status | Automated tests | Note |
|---|---|---|---|
| TC-AUTH-001 | Passing in CI | UI: `RegisterTests.Registering_through_the_form_signs_the_user_in_and_shows_the_empty_dashboard` | Ends on the dashboard since ET19 |
| TC-AUTH-002 | Passing in CI | API: `RegisterTests.Registration_stores_exactly_one_user` |  |
| TC-AUTH-003 | Passing in CI | API: `RegisterTests.Registration_with_an_existing_email_is_rejected` |  |
| TC-AUTH-004 | Passing in CI | API: `RegisterTests.Email_is_compared_without_case_and_surrounding_spaces`<br>Unit: `EmailRulesTests.Email_is_normalized_to_trimmed_lower_case` |  |
| TC-AUTH-005 | Passing in CI | Unit: `EmailRulesTests.Valid_email_is_accepted`<br>Unit: `EmailRulesTests.Invalid_email_is_rejected`<br>Unit: `EmailRulesTests.Email_length_is_limited_to_254_characters` |  |
| TC-AUTH-006 | Passing in CI | API: `RegisterTests.Invalid_email_is_rejected` |  |
| TC-AUTH-007 | Passing in CI | Unit: `PasswordRulesTests.Password_shorter_than_8_characters_is_rejected`<br>Unit: `PasswordRulesTests.Password_at_a_length_boundary_is_accepted`<br>Unit: `PasswordRulesTests.Password_longer_than_128_characters_is_rejected` |  |
| TC-AUTH-008 | Passing in CI | Unit: `PasswordRulesTests.Password_without_a_letter_or_a_digit_is_rejected`<br>Unit: `PasswordRulesTests.Password_with_a_letter_and_a_digit_is_accepted` |  |
| TC-AUTH-009 | Passing in CI | API: `RegisterTests.Password_length_boundary_is_8_characters` |  |
| TC-AUTH-010 | Passing in CI | UI: `RegisterTests.Different_password_confirmation_is_rejected_and_no_user_is_created` | The API check (no user is created) is a step inside the UI test |
| TC-AUTH-011 | Passing in CI | UI: `RegisterTests.Validation_messages_are_shown_next_to_the_fields_and_nothing_is_sent_until_fixed` | The automated control waits for the page after registration, the dashboard |
| TC-AUTH-012 | Passing in CI | Integration: `RegistrationTests.Registration_response_contains_neither_the_password_nor_the_hash`<br>Integration: `UserStorageTests.Password_is_stored_only_as_a_hash` |  |
| TC-AUTH-013 | Passing in CI | API: `PredefinedCategoryTests.User_registered_later_gets_exactly_the_predefined_categories` |  |
| TC-AUTH-014 | Passing in CI | UI: `SignInTests.Signing_in_through_the_form_shows_the_dashboard` | Ends on the dashboard since ET19 |
| TC-AUTH-015 | Passing in CI | API: `SignInTests.Email_case_and_surrounding_spaces_are_ignored_at_sign_in` |  |
| TC-AUTH-016 | Passing in CI | API: `SignInTests.Wrong_password_is_rejected` |  |
| TC-AUTH-017 | Passing in CI | API: `SignInTests.Unknown_email_gets_the_same_answer_as_a_wrong_password` |  |
| TC-AUTH-018 | Passing in CI | Integration: `LockoutTests.Four_failed_attempts_do_not_lock_the_account`<br>Integration: `LockoutTests.Fifth_failed_attempt_locks_the_account` |  |
| TC-AUTH-019 | Passing in CI | Integration: `LockoutTests.Account_stays_locked_until_five_minutes_have_passed` |  |
| TC-AUTH-020 | Passing in CI | Integration: `LockoutTests.Counter_starts_again_after_the_lockout_ends` |  |
| TC-AUTH-021 | Passing in CI | Integration: `LockoutTests.Successful_sign_in_resets_the_counter` |  |
| TC-AUTH-022 | Passing in CI | UI: `SignInTests.After_signing_in_the_user_returns_to_the_page_they_asked_for`<br>Unit: `ReturnUrlRulesTests.Address_inside_the_app_is_accepted`, `ReturnUrlRulesTests.Missing_address_gives_the_start_page` |  |
| TC-AUTH-023 | Passing in CI | UI: `SignInTests.Return_address_to_another_site_is_ignored`<br>Unit: `ReturnUrlRulesTests.Address_to_another_site_is_replaced_with_the_start_page`<br>Unit: `ReturnUrlRulesTests.Encoded_slashes_are_not_decoded_and_stay_inside_the_app`<br>Unit: `ReturnUrlRulesTests.Invisible_and_look_alike_characters_stay_inside_the_app`, `ReturnUrlRulesTests.Missing_address_gives_the_start_page`, `ReturnUrlRulesTests.Default_port_is_the_same_origin_as_no_port` | The start page is the dashboard since ET19 |
| TC-AUTH-024 | Passing in CI | UI: `SignOutTests.Signing_out_shows_the_sign_in_page_at_exactly_login` |  |
| TC-AUTH-025 | Passing in CI | UI: `SignOutTests.After_signing_out_the_back_button_and_a_direct_address_lead_to_sign_in` | Checks a real expense since ET11: it is visible before sign-out and not after it |
| TC-AUTH-026 | Passing in CI | API: `SessionTests.Old_session_is_rejected_after_sign_out` |  |
| TC-AUTH-027 | Passing in CI | UI: `ProtectedPagesTests.Protected_page_needs_sign_in` | Covers every page that exists today, including `/accounts/{id}` and `/categories/{id}` (the test creates an account or a category through the API); new pages are picked up automatically. Extended on 2026-12-11 and 2026-12-15. `/` opens the dashboard since ET19 |
| TC-AUTH-028 | Passing in CI | API: `EndpointProtectionTests.Every_endpoint_requires_a_session` |  |
| TC-AUTH-029 | Passing in CI | API: `SessionTests.Public_endpoints_work_without_a_session` |  |
| TC-AUTH-030 | Passing in CI | API: `ExpenseListTests.List_and_totals_contain_only_the_users_own_expenses`, `ExpenseListTests.A_filter_by_another_users_account_or_category_returns_nothing_and_is_not_an_error` | The accounts part is TC-ACC-072, the categories part TC-CAT-031 |
| TC-AUTH-031 | Passing in CI | API: `ChangeExpenseTests.Another_users_expense_cannot_be_changed_or_deleted`, `ExpenseAccessTests.Another_users_expense_is_not_found_and_the_own_one_is_read` | The same check for accounts and cards is TC-ACC-073 and 074, for categories TC-CAT-032 |
| TC-AUTH-032 | Passing in CI | API: `ChangeExpenseTests.An_expense_cannot_be_changed_to_use_another_users_records`, `ExpenseAccessTests.Another_users_category_account_and_card_are_rejected_and_nothing_is_stored` | Also checks a category, account and card of another user on change |
| TC-AUTH-033 | Passing in CI | Integration: `RegistrationTests.Two_registrations_with_the_same_email_at_the_same_moment_create_one_user`<br>Integration: `UserStorageTests.Database_rejects_a_second_user_with_the_same_email`<br>Integration: `DatabaseSchemaTests.Email_index_is_unique` |  |
| TC-AUTH-034 | Passing in CI | API: `RegisterTests.Password_is_not_trimmed`<br>Unit: `PasswordRulesTests.Password_is_not_trimmed` |  |
| TC-AUTH-035 | Passing in CI | UI: `SignOutTests.Signing_out_in_a_second_tab_after_the_session_ended_still_leads_to_sign_in`<br>Unit: `AuthApiTests.Sign_out_succeeds_when_the_session_is_ended_or_was_already_gone`, `UnauthorizedHandlerTests.Unauthorized_answer_to_a_normal_request_tells_the_app_the_session_is_gone` |  |
| TC-AUTH-036 | Passing in CI | UI: `SignInTests.Wrong_credentials_show_one_message_and_keep_the_user_signed_out`<br>Unit: `AuthApiTests.Wrong_credentials_are_not_reported_as_an_expired_session`, `UnauthorizedHandlerTests.Unauthorized_answer_to_a_request_handled_by_its_caller_raises_nothing` |  |
| TC-AUTH-037 | Passing in CI | UI: `SignOutTests.Sign_out_that_the_server_does_not_confirm_keeps_the_user_signed_in`<br>Unit: `AuthApiTests.Sign_out_fails_when_the_server_answers_with_an_error`<br>Unit: `AuthApiTests.Sign_out_fails_when_the_server_cannot_be_reached`<br>Unit: `AuthApiTests.Sign_out_fails_on_timeout` |  |
| TC-AUTH-038 | Passing in CI | Integration: `SessionCookieTests.Session_cookie_is_HttpOnly_and_SameSite_Lax_and_Secure_in_production`<br>UI: `SessionCookieTests.Session_cookie_is_not_readable_by_page_scripts_after_signing_in` |  |

### Checks without a test case

They count in no column of the summary. Both are in the smoke set (test plan, section 5.1).

| Related to | What is checked | Automated tests |
|---|---|---|
| – (test plan, 5.1) | The API answers and reaches its database | API: `HealthTests.Health_endpoint_returns_healthy` |
| – (test plan, 5.1) | The web app loads: the sign-in page opens and shows that the API is healthy | UI: `LoginPageTests.Login_page_shows_healthy_api_status` |

## Accounts and Cards

### Acceptance criteria

Where a test case of a neighboring AC is the positive or negative counterpart, it is named with the reason in brackets (README, rules). The Risks column lists only the risks of the test cases written for the AC; the Levels column lists the levels of every test case in the row, borrowed ones included. US-ACC-01/AC11–AC16, US-ACC-03/AC9–AC15, US-ACC-04/AC16–AC17 and US-ACC-05/AC7 were added while the test cases were written. TC-ACC-075 (accessibility) has no acceptance criterion: it checks risk R12 on the account pages.

| AC | Risks | Positive test cases | Negative test cases | Levels | Status |
|---|---|---|---|---|---|
| US-ACC-01/AC1 | R4, R6 | TC-ACC-001, TC-ACC-023 | TC-ACC-023 | API, UI | Passing in CI |
| US-ACC-01/AC2 | R4 | TC-ACC-001, TC-ACC-003, TC-ACC-011 | TC-ACC-003, TC-ACC-011, TC-ACC-025 | Unit, API, UI, DB | Passing in CI |
| US-ACC-01/AC3 | R4 | TC-ACC-004, TC-ACC-012, TC-ACC-013 | TC-ACC-004, TC-ACC-012, TC-ACC-013 | Unit, API, UI, DB | Passing in CI |
| US-ACC-01/AC4 | R4 | TC-ACC-002, TC-ACC-004, TC-ACC-005, TC-ACC-012 | TC-ACC-004, TC-ACC-005, TC-ACC-012 | Unit, API, UI, DB | Passing in CI |
| US-ACC-01/AC5 | R4 | TC-ACC-003, TC-ACC-004, TC-ACC-005, TC-ACC-011, TC-ACC-001 (valid number saved on the form) | TC-ACC-003, TC-ACC-004, TC-ACC-005, TC-ACC-011, TC-ACC-024 | Unit, API, UI, DB | Passing in CI |
| US-ACC-01/AC6 | R4 | TC-ACC-006, TC-ACC-011 | TC-ACC-006, TC-ACC-011 | Unit, API, DB | Passing in CI |
| US-ACC-01/AC7 | R4 | TC-ACC-011, TC-ACC-004 (known country codes) | TC-ACC-007, TC-ACC-011 | Unit, API, DB | Passing in CI |
| US-ACC-01/AC8 | R4 | TC-ACC-002, TC-ACC-009, TC-ACC-050 | TC-ACC-050, TC-ACC-010 (forbidden characters) | Unit, API, UI, DB | Passing in CI |
| US-ACC-01/AC9 | R4, R2, R17 | TC-ACC-014, TC-ACC-015, TC-ACC-016, TC-ACC-018 | TC-ACC-014, TC-ACC-015, TC-ACC-017, TC-ACC-018, TC-ACC-062 | Integration, API, DB | Passing in CI |
| US-ACC-01/AC10 | R6, R4 | TC-ACC-019, TC-ACC-001 (valid name saved on the form), TC-ACC-082 | TC-ACC-019, TC-ACC-024, TC-ACC-082 | Unit, API, UI | Passing in CI |
| US-ACC-01/AC11 | R4 | TC-ACC-003, TC-ACC-008, TC-ACC-011, TC-ACC-013 | TC-ACC-003, TC-ACC-008, TC-ACC-010, TC-ACC-011, TC-ACC-013 | Unit, API, DB | Passing in CI |
| US-ACC-01/AC12 | R4 | TC-ACC-015 | TC-ACC-015 | API, DB | Passing in CI |
| US-ACC-01/AC13 | R4, R6 | TC-ACC-011, TC-ACC-022, TC-ACC-001 (number entered on the form) | TC-ACC-011, TC-ACC-022, TC-ACC-024 | Unit, API, UI, DB | Passing in CI |
| US-ACC-01/AC14 | R6, R17 | TC-ACC-020, TC-ACC-021, TC-ACC-081 | TC-ACC-020, TC-ACC-021, TC-ACC-081 | Unit, Integration, API, DB | Passing in CI |
| US-ACC-01/AC15 | R6 | TC-ACC-023 | TC-ACC-023 | API, UI | Passing in CI |
| US-ACC-01/AC16 | R17 | TC-ACC-076 | TC-ACC-076 | API, UI | Passing in CI |
| US-ACC-02/AC1 | R5 | TC-ACC-026, TC-ACC-027, TC-ACC-028, TC-ACC-001, TC-ACC-002 (bank recognized on the form and in the API) | TC-ACC-028, TC-ACC-029 | Unit, API, UI, DB | Passing in CI |
| US-ACC-02/AC2 | R5 | TC-ACC-030 | TC-ACC-030 | Unit, UI | Passing in CI |
| US-ACC-02/AC3 | R5 | TC-ACC-031 | TC-ACC-031 | Unit, API | Passing in CI |
| US-ACC-02/AC4 | R5 | TC-ACC-032 | TC-ACC-032 | API, UI | Passing in CI |
| US-ACC-02/AC5 | R2 | TC-ACC-033 | TC-ACC-033 | API | Passing in CI |
| US-ACC-02/AC6 | R6 | TC-ACC-078, TC-ACC-082 | TC-ACC-078, TC-ACC-082 | Unit, API | Passing in CI |
| US-ACC-03/AC1 | R20 | TC-ACC-034, TC-ACC-035 | TC-ACC-034, TC-ACC-074 (no card on another user's account) | API, UI, DB | Passing in CI |
| US-ACC-03/AC2 | R6 | TC-ACC-036, TC-ACC-082 | TC-ACC-036, TC-ACC-082 | Unit, API | Passing in CI |
| US-ACC-03/AC3 | R20, R6 | TC-ACC-034, TC-ACC-036 (4 digits accepted) | TC-ACC-034, TC-ACC-037 | Unit, API, UI, DB | Passing in CI |
| US-ACC-03/AC4 | R20 | TC-ACC-034, TC-ACC-035, TC-ACC-038 | TC-ACC-034, TC-ACC-038 | API, UI, DB | Passing in CI |
| US-ACC-03/AC5 | R20 | TC-ACC-034 | TC-ACC-034 | UI | Passing in CI |
| US-ACC-03/AC6 | R20 | TC-ACC-039 | TC-ACC-039, TC-ACC-074 (no card on another user's online account) | API, UI, DB | Passing in CI |
| US-ACC-03/AC7 | R20 | TC-ACC-039 | TC-ACC-039 | API, UI | Passing in CI |
| US-ACC-03/AC8 | R20 | TC-ACC-040 | TC-ACC-040 | API, DB | Passing in CI |
| US-ACC-03/AC9 | R6 | TC-ACC-041 | TC-ACC-041 | Unit, API | Passing in CI |
| US-ACC-03/AC10 | – | TC-ACC-042, TC-ACC-043 | TC-ACC-042, TC-ACC-043 | API, UI | Passing in CI |
| US-ACC-03/AC11 | R6 | TC-ACC-043, TC-ACC-044 | TC-ACC-043, TC-ACC-044 | API, UI, DB | Passing in CI |
| US-ACC-03/AC12 | R7 | TC-ACC-045 | TC-ACC-045 | API, DB | Passing in CI |
| US-ACC-03/AC13 | R7, R20 | TC-ACC-045, TC-ACC-046, TC-ACC-047, TC-ACC-048 | TC-ACC-045, TC-ACC-046, TC-ACC-047 | API, UI, DB | Passing in CI |
| US-ACC-03/AC14 | R7, R20 | TC-ACC-045, TC-ACC-047 | TC-ACC-045, TC-ACC-047 | API, UI, DB | Passing in CI |
| US-ACC-03/AC15 | R17 | TC-ACC-077 | TC-ACC-077 | API, UI | Passing in CI |
| US-ACC-04/AC1 | – | TC-ACC-049 | TC-ACC-049, TC-ACC-080 | API, UI | Passing in CI |
| US-ACC-04/AC2 | – | TC-ACC-049, TC-ACC-050 | TC-ACC-049, TC-ACC-050, TC-ACC-073 (another user's number is not revealed) | API, UI, DB | Passing in CI |
| US-ACC-04/AC3 | – | TC-ACC-051 | TC-ACC-052 (rename to an existing name) | API, UI | Passing in CI |
| US-ACC-04/AC4 | R7 | TC-ACC-053 | TC-ACC-053 | API, UI | Passing in CI |
| US-ACC-04/AC5 | R7 | TC-ACC-056, TC-ACC-058, TC-EXP-038 (deleted after its last expense is deleted) | TC-ACC-058 | API, DB | Passing in CI |
| US-ACC-04/AC6 | R7 | TC-ACC-057 | TC-ACC-057, TC-EXP-038 (409 while it still has an expense) | API, UI, DB | Passing in CI |
| US-ACC-04/AC7 | R20 | TC-ACC-059 | TC-ACC-059 | API, UI | Passing in CI |
| US-ACC-04/AC8 | R7 | TC-ACC-060, TC-REP-022 (reports) | TC-ACC-059 (archived account not offered for new expenses) | API, UI | Passing in CI |
| US-ACC-04/AC9 | R7, R20 | TC-ACC-058, TC-ACC-059 | TC-ACC-058, TC-ACC-059 | API, UI | Passing in CI |
| US-ACC-04/AC10 | R4 | TC-ACC-054 | TC-ACC-054 | API | Passing in CI |
| US-ACC-04/AC11 | R5 | TC-ACC-055 | TC-ACC-055 | API, UI | Passing in CI |
| US-ACC-04/AC12 | R7 | TC-ACC-053 | TC-ACC-053 | API, UI | Passing in CI |
| US-ACC-04/AC13 | R13, R4 | TC-ACC-061 | TC-ACC-061, TC-ACC-062 | API, DB | Passing in CI |
| US-ACC-04/AC14 | – | TC-ACC-063 | TC-ACC-063 | UI | Passing in CI |
| US-ACC-04/AC15 | – | TC-ACC-064 | TC-ACC-064 | UI | Passing in CI |
| US-ACC-04/AC16 | – | TC-ACC-049 | TC-ACC-049 | API, UI | Passing in CI |
| US-ACC-04/AC17 | R6 | TC-ACC-052, TC-ACC-081 | TC-ACC-052, TC-ACC-081 | Unit, API, DB | Passing in CI |
| US-ACC-05/AC1 | – | TC-ACC-065 | TC-ACC-065 | UI | Passing in CI |
| US-ACC-05/AC2 | R6 | TC-ACC-065, TC-ACC-066 (online account without bank fields is stored) | TC-ACC-065, TC-ACC-067 | API, UI, DB | Passing in CI |
| US-ACC-05/AC3 | R6 | TC-ACC-066 | TC-ACC-067 (online account with bank fields is not saved) | API, UI, DB | Passing in CI |
| US-ACC-05/AC4 | R2 | TC-ACC-069 | TC-ACC-069 | API | Passing in CI |
| US-ACC-05/AC5 | R6 | TC-ACC-068, TC-ACC-082 | TC-ACC-068, TC-ACC-082 | Unit, API | Passing in CI |
| US-ACC-05/AC6 | R7 | TC-ACC-070 | TC-ACC-070 | API | Passing in CI |
| US-ACC-05/AC7 | R6 | TC-ACC-071 | TC-ACC-071 | API, UI | Passing in CI |
| US-ACC-05/AC8 | R6 | TC-ACC-079 | TC-ACC-079 | Unit, API | Passing in CI |

### Automated tests per test case

The level in front of a name is the test project. All 82 test cases are passing in CI. TC-ACC-060 was added with the reports (ET13). The UI parts that waited for expenses (TC-ACC-046, 047, 048, 051, 053, 055, 057 and 059) were added in ET11, and TC-ACC-053 got its question in the account form (`expenseCount` in the account details). **Automated** means the tests are written and pass locally; they become **Passing in CI** after a green run.

| Test case | Status | Automated tests | Note |
|---|---|---|---|
| TC-ACC-001 | Passing in CI | UI: `AddBankAccountFormTests.Adding_a_bank_account_shows_it_in_the_list_with_its_bank_and_masked_number` |  |
| TC-ACC-002 | Passing in CI | API: `AddBankAccountTests.Adding_an_account_stores_exactly_one_row` |  |
| TC-ACC-003 | Passing in CI | Unit: `AccountNumberRulesTests.Domestic_number_in_the_wrong_format_is_rejected`<br>Unit: `AccountNumberRulesTests.Domestic_number_with_wrong_check_digits_is_rejected`<br>Unit: `AccountNumberRulesTests.Valid_domestic_number_is_stored_as_an_IBAN` |  |
| TC-ACC-004 | Passing in CI | Unit: `AccountNumberRulesTests.IBAN_with_wrong_check_digits_is_rejected`<br>Unit: `AccountNumberRulesTests.Valid_IBAN_is_accepted` |  |
| TC-ACC-005 | Passing in CI | Unit: `AccountNumberRulesTests.BiH_IBAN_with_check_digits_other_than_39_is_rejected` |  |
| TC-ACC-006 | Passing in CI | Unit: `AccountNumberRulesTests.IBAN_of_the_exact_length_is_accepted`<br>Unit: `AccountNumberRulesTests.IBAN_of_the_wrong_length_is_rejected` |  |
| TC-ACC-007 | Passing in CI | Unit: `AccountNumberRulesTests.IBAN_with_an_unknown_country_code_is_rejected` |  |
| TC-ACC-008 | Passing in CI | Unit: `AccountNumberRulesTests.IBAN_that_breaks_the_format_of_its_country_is_rejected` |  |
| TC-ACC-009 | Passing in CI | API: `AddBankAccountTests.Number_is_stored_without_separators_and_in_upper_case`<br>Unit: `AccountNumberRulesTests.Number_is_normalized_before_it_is_checked_and_stored` |  |
| TC-ACC-010 | Passing in CI | API: `AddBankAccountTests.Number_with_a_forbidden_character_is_rejected`<br>Unit: `AccountNumberRulesTests.Number_with_other_characters_is_rejected` |  |
| TC-ACC-011 | Passing in CI | API: `AddBankAccountTests.Validation_rules_are_wired_into_the_API` |  |
| TC-ACC-012 | Passing in CI | UI: `AddBankAccountFormTests.Country_follows_the_IBAN_and_is_locked_while_an_IBAN_is_typed` |  |
| TC-ACC-013 | Passing in CI | API: `AddBankAccountTests.Country_sent_to_the_API_must_match_the_number`<br>Unit: `AccountNumberRulesTests.Country_that_does_not_match_the_IBAN_is_a_country_error`<br>Unit: `AccountNumberRulesTests.Domestic_number_for_another_country_is_rejected` |  |
| TC-ACC-014 | Passing in CI | UI: `AddBankAccountFormTests.A_duplicate_number_in_the_same_currency_is_reported_next_to_the_number`<br>API: `AddBankAccountTests.Same_number_in_the_same_currency_is_rejected_in_every_form`<br>Integration: `AccountStorageTests.Database_rejects_the_same_number_in_the_same_currency` |  |
| TC-ACC-015 | Passing in CI | API: `AddBankAccountTests.Same_number_in_another_currency_is_a_separate_account`<br>Integration: `AccountStorageTests.Same_number_is_allowed_in_another_currency_and_for_another_user` |  |
| TC-ACC-016 | Passing in CI | API: `AddBankAccountTests.Two_users_can_add_the_same_number`<br>Integration: `AccountStorageTests.Same_number_is_allowed_in_another_currency_and_for_another_user` |  |
| TC-ACC-017 | Passing in CI | API: `AddBankAccountTests.Number_of_an_archived_account_is_still_a_duplicate` |  |
| TC-ACC-018 | Passing in CI | Integration: `AccountConcurrencyTests.Same_number_sent_twice_at_the_same_moment_creates_one_account` |  |
| TC-ACC-019 | Passing in CI | API: `AddBankAccountTests.Account_name_is_limited_to_50_characters`<br>API: `AddBankAccountTests.Empty_account_name_is_rejected`<br>Unit: `AccountRulesTests.Account_name_of_51_characters_is_rejected`<br>Unit: `AccountRulesTests.Account_name_within_the_limits_is_accepted`<br>Unit: `AccountRulesTests.Empty_account_name_is_rejected`<br>Unit: `AccountRulesTests.Spaces_around_a_name_of_50_characters_are_not_counted`, `AccountRulesTests.Name_of_51_characters_with_surrounding_spaces_is_rejected` |  |
| TC-ACC-020 | Passing in CI | API: `AddBankAccountTests.Account_name_is_unique_per_user`<br>Integration: `AccountStorageTests.Database_rejects_the_same_name_for_one_user` |  |
| TC-ACC-021 | Passing in CI | Integration: `AccountConcurrencyTests.Same_name_sent_twice_at_the_same_moment_creates_one_account`<br>Integration: `AccountStorageTests.Database_rejects_the_same_name_for_one_user` |  |
| TC-ACC-022 | Passing in CI | API: `AddBankAccountTests.Bank_account_without_a_number_is_rejected`<br>Unit: `AccountNumberRulesTests.Empty_number_is_rejected` |  |
| TC-ACC-023 | Passing in CI | UI: `AddBankAccountFormTests.Currency_list_offers_KM_EUR_USD_and_CAD_with_KM_selected`<br>API: `AddBankAccountTests.Supported_currency_code_is_stored`<br>Unit: `AccountRulesTests.Other_currency_is_rejected`<br>Unit: `AccountRulesTests.Supported_currency_is_accepted` |  |
| TC-ACC-024 | Passing in CI | UI: `AddBankAccountFormTests.Validation_messages_are_shown_next_to_their_fields_and_nothing_is_saved` |  |
| TC-ACC-025 | Passing in CI | UI: `AddBankAccountFormTests.An_account_name_with_HTML_is_shown_as_text` |  |
| TC-ACC-026 | Passing in CI | Unit: `BankCatalogTests.Bank_is_recognized_from_both_forms_of_the_number` |  |
| TC-ACC-027 | Passing in CI | Unit: `BankCatalogTests.Every_bank_code_in_the_catalog_is_recognized` |  |
| TC-ACC-028 | Passing in CI | Unit: `BankCatalogTests.Catalog_contains_exactly_the_sourced_banks`<br>Unit: `BankCatalogTests.Every_bank_code_has_3_digits_and_is_unique` |  |
| TC-ACC-029 | Passing in CI | UI: `AddBankAccountFormTests.A_recognized_bank_is_shown_and_cannot_be_changed`<br>API: `BankRecognitionTests.Bank_name_cannot_be_sent_for_a_recognized_bank` |  |
| TC-ACC-030 | Passing in CI | UI: `AddBankAccountFormTests.An_unknown_bank_code_leaves_the_bank_to_the_user`<br>API: `BankRecognitionTests.Unknown_bank_code_is_saved_with_the_typed_name`<br>Unit: `BankCatalogTests.Unknown_bank_code_is_not_recognized` |  |
| TC-ACC-031 | Passing in CI | API: `BankRecognitionTests.Bank_is_not_recognized_for_a_foreign_number`<br>Unit: `BankCatalogTests.Foreign_number_is_not_recognized` |  |
| TC-ACC-032 | Passing in CI | UI: `AddBankAccountFormTests.A_bank_name_typed_before_is_offered_again`<br>API: `BankRecognitionTests.Own_bank_name_is_offered_once_and_catalog_names_are_not` |  |
| TC-ACC-033 | Passing in CI | API: `BankRecognitionTests.Own_bank_name_is_not_offered_to_another_user` |  |
| TC-ACC-034 | Passing in CI | UI: `CardTests.Cards_are_added_through_the_form_and_shown_under_their_own_account`<br>API: `CardTests.Account_details_list_only_the_cards_of_that_account` |  |
| TC-ACC-035 | Passing in CI | API: `CardTests.Added_card_is_stored_under_the_account_with_default_type` |  |
| TC-ACC-036 | Passing in CI | API: `CardTests.Last_digits_that_are_four_digits_are_stored_as_they_are`<br>API: `CardTests.Last_digits_that_are_not_four_digits_are_rejected`<br>API: `CardTests.Missing_last_digits_are_rejected`<br>Unit: `CardRulesTests.Anything_but_four_digits_is_rejected`<br>Unit: `CardRulesTests.Four_digits_are_accepted` |  |
| TC-ACC-037 | Passing in CI | UI: `CardTests.A_full_card_number_cannot_be_typed_and_a_pasted_one_is_refused_whole`<br>API: `CardTests.Last_digits_that_are_not_four_digits_are_rejected`<br>Unit: `CardRulesTests.Anything_but_four_digits_is_rejected` |  |
| TC-ACC-038 | Passing in CI | API: `CardTests.Card_type_is_stored_and_defaults_to_debit` |  |
| TC-ACC-039 | Passing in CI | UI: `CardTests.A_virtual_card_on_an_online_account_has_the_Virtual_label`<br>API: `CardTests.Virtual_and_physical_cards_can_be_added_to_an_online_account` |  |
| TC-ACC-040 | Passing in CI | API: `CardTests.Card_cannot_be_moved_to_another_account` |  |
| TC-ACC-041 | Passing in CI | UI: `CardTests.Card_validation_messages_are_shown_next_to_their_fields`<br>API: `CardTests.Card_name_within_the_limits_is_accepted_and_trimmed`<br>Unit: `CardRulesTests.Card_name_of_51_characters_is_rejected`<br>Unit: `CardRulesTests.Card_name_within_the_limits_is_accepted`<br>Unit: `CardRulesTests.Empty_card_name_is_rejected`<br>Unit: `CardRulesTests.Spaces_around_a_name_of_50_characters_are_not_counted` |  |
| TC-ACC-042 | Passing in CI | UI: `CardTests.Adding_a_card_with_the_digits_of_another_card_asks_first`<br>UI: `CardTests.The_question_says_so_when_the_card_with_the_same_digits_is_archived` | The API check ("still one card") is a step inside the UI test |
| TC-ACC-043 | Passing in CI | UI: `CardTests.Changing_a_card_to_the_digits_of_another_card_asks_but_renaming_does_not` |  |
| TC-ACC-044 | Passing in CI | API: `CardTests.Card_can_be_edited_and_invalid_values_leave_it_unchanged` |  |
| TC-ACC-045 | Passing in CI | UI: `CardTests.A_card_can_be_archived_restored_and_deleted_from_the_page`<br>API: `CardLifecycleTests.Card_can_be_archived_restored_and_deleted_from_either_state`<br>API: `CardLifecycleTests.Repeated_archive_and_restore_change_nothing_and_a_deleted_card_is_not_found` |  |
| TC-ACC-046 | Passing in CI | Integration: `ExpenseStorageTests.Database_refuses_to_delete_what_an_expense_uses`, `ExpenseStorageTests.Usage_says_whether_a_category_account_or_card_has_expenses`<br>API: `ExpenseRelationsTests.A_card_with_an_expense_cannot_be_deleted`<br>UI: `ExpenseRelationsTests.A_card_with_an_expense_cannot_be_deleted_until_the_expense_is_deleted` |  |
| TC-ACC-047 | Passing in CI | API: `CardLifecycleTests.Archived_card_and_cards_of_an_archived_account_are_not_offered_for_new_expenses`<br>API: `CardLifecycleTests.Cards_offered_for_new_expenses_belong_to_the_user`<br>UI: `ExpensePaymentFormTests.An_archived_card_is_not_offered_for_a_new_expense_until_it_is_restored` |  |
| TC-ACC-048 | Passing in CI | API: `ExpenseRelationsTests.An_archived_card_stays_on_old_expenses`<br>UI: `ExpenseRelationsTests.An_archived_card_stays_on_its_old_expenses` |  |
| TC-ACC-049 | Passing in CI | UI: `AccountListTests.The_list_shows_only_the_last_4_digits_of_a_number`<br>API: `ManageAccountTests.List_masks_the_number_and_details_show_it` |  |
| TC-ACC-050 | Passing in CI | UI: `AccountDetailsTests.The_full_number_is_shown_only_after_Reveal_and_always_in_groups_of_4`<br>UI: `AccountListTests.The_list_shows_only_the_last_4_digits_of_a_number` |  |
| TC-ACC-051 | Passing in CI | Integration: `ExpenseStorageTests.Usage_says_whether_a_category_account_or_card_has_expenses`<br>API: `ManageAccountTests.Renamed_account_shows_the_new_name_and_keeps_its_other_data`, `ExpenseRelationsTests.Renaming_an_account_keeps_the_expenses_on_it`<br>UI: `AccountDetailsTests.Renaming_an_account_shows_the_new_name_on_the_page_and_in_the_list`, `ExpenseRelationsTests.Renaming_an_account_shows_the_new_name_on_its_expenses` |  |
| TC-ACC-052 | Passing in CI | API: `ManageAccountTests.Rename_to_the_name_of_another_account_is_rejected` |  |
| TC-ACC-053 | Passing in CI | API: `ExpenseRelationsTests.The_account_details_say_how_many_expenses_the_account_has`<br>UI: `ExpenseRelationsTests.Changing_the_number_of_an_account_with_expenses_asks_first`, `ExpenseRelationsTests.Changing_the_number_of_an_account_without_expenses_does_not_ask`, `ExpenseRelationsTests.An_invalid_number_is_reported_without_a_question_and_a_new_name_alone_does_not_ask` | The question comes after the number is checked and only when the number changes. The number of expenses comes from the account details (`expenseCount`). |
| TC-ACC-054 | Passing in CI | API: `ManageAccountTests.Changed_number_is_validated_like_a_new_one` |  |
| TC-ACC-055 | Passing in CI | API: `ManageAccountTests.Bank_is_recognized_again_after_the_number_changes`<br>UI: `AccountDetailsTests.The_bank_is_recognized_again_when_the_number_changes`, `ExpenseRelationsTests.The_expenses_stay_on_the_account_when_its_number_changes` | The expense pages show the name of the account, not its bank, so the test checks that the expenses stay on the account. |
| TC-ACC-056 | Passing in CI | API: `CardLifecycleTests.Deleting_an_account_deletes_its_cards`<br>Integration: `AccountStorageTests.Deleting_an_account_deletes_its_cards` |  |
| TC-ACC-057 | Passing in CI | API: `ExpenseRelationsTests.An_account_with_an_expense_cannot_be_deleted`<br>UI: `ExpenseRelationsTests.An_account_with_an_expense_cannot_be_deleted_until_the_expense_is_deleted` |  |
| TC-ACC-058 | Passing in CI | UI: `AccountDetailsTests.An_account_can_be_archived_restored_and_deleted_from_its_page`<br>API: `ManageAccountTests.Account_life_cycle_follows_the_state_transitions` |  |
| TC-ACC-059 | Passing in CI | UI: `AccountListTests.The_filter_shows_active_archived_or_all_accounts`, `ExpensePaymentFormTests.An_archived_account_is_not_offered_for_a_new_expense_until_it_is_restored`<br>API: `ManageAccountTests.Archived_account_is_not_in_the_default_list_until_it_is_restored` |  |
| TC-ACC-060 | Passing in CI | API: `ReportTotalsTests.An_archived_category_and_account_are_counted_and_marked_as_archived`<br>UI: `ReportContentTests.An_archived_category_and_account_are_counted_and_marked_as_archived` | The report shows the archived account with its expenses (US-REP-02/AC6). |
| TC-ACC-061 | Passing in CI | API: `ManageAccountTests.Currency_can_change_while_the_account_has_no_expenses`, `ExpenseRelationsTests.The_currency_of_an_account_with_an_expense_cannot_change` |  |
| TC-ACC-062 | Passing in CI | API: `ManageAccountTests.Currency_change_that_creates_a_duplicate_is_rejected` |  |
| TC-ACC-063 | Passing in CI | UI: `AccountListTests.An_empty_list_says_so_and_offers_to_add_an_account` |  |
| TC-ACC-064 | Passing in CI | UI: `AccountListTests.Online_and_bank_accounts_are_shown_with_what_belongs_to_them` |  |
| TC-ACC-065 | Passing in CI | UI: `OnlineAccountFormTests.The_account_type_switch_changes_the_fields_of_the_form` |  |
| TC-ACC-066 | Passing in CI | UI: `OnlineAccountFormTests.An_online_account_with_a_provider_from_the_list_is_added_without_a_number`<br>API: `OnlineAccountTests.Online_account_with_a_provider_from_the_list_is_stored` |  |
| TC-ACC-067 | Passing in CI | API: `OnlineAccountTests.Online_account_with_bank_fields_is_rejected` |  |
| TC-ACC-068 | Passing in CI | UI: `OnlineAccountFormTests.A_provider_is_required_for_an_online_account`<br>API: `OnlineAccountTests.Online_account_without_a_provider_is_rejected`<br>Unit: `AccountRulesTests.Empty_provider_is_rejected`<br>Unit: `AccountRulesTests.Provider_name_is_accepted` |  |
| TC-ACC-069 | Passing in CI | API: `OnlineAccountTests.Own_provider_is_not_offered_to_another_user` |  |
| TC-ACC-070 | Passing in CI | API: `OnlineAccountTests.Online_account_follows_the_same_rules_as_a_bank_account` |  |
| TC-ACC-071 | Passing in CI | UI: `AccountDetailsTests.The_edit_form_of_a_saved_account_has_no_type_switch`<br>API: `OnlineAccountTests.Account_type_cannot_be_changed` |  |
| TC-ACC-072 | Passing in CI | API: `AccountAccessTests.List_contains_only_the_accounts_of_the_user`<br>API: `CardLifecycleTests.Cards_offered_for_new_expenses_belong_to_the_user` |  |
| TC-ACC-073 | Passing in CI | UI: `AccountDetailsTests.An_account_that_is_not_the_users_is_shown_as_not_found`<br>API: `AccountAccessTests.Another_users_account_cannot_be_read_or_changed`<br>API: `AccountAccessTests.Invalid_change_of_another_users_account_answers_404_without_field_errors` |  |
| TC-ACC-074 | Passing in CI | API: `CardAccessTests.Another_users_accounts_and_cards_cannot_be_used_for_cards`<br>API: `CardAccessTests.Invalid_card_requests_for_another_users_resources_answer_404_without_field_errors` |  |
| TC-ACC-075 | Passing in CI | UI: `AccessibilityTests.Account_pages_have_no_WCAG_2_1_AA_violations` | One test goes through ten states of the pages (list, both new account forms, the form with errors, details with a card, number revealed, the questions for a duplicate card, deleting a card and deleting an account, and the account that cannot be deleted). The last one uses a real expense |
| TC-ACC-076 | Passing in CI | UI: `AddBankAccountFormTests.A_double_click_on_Save_creates_one_bank_account`<br>UI: `OnlineAccountFormTests.A_double_click_on_Save_creates_one_online_account` | The API check (one account) is a step inside the UI tests |
| TC-ACC-077 | Passing in CI | UI: `CardTests.A_double_click_on_Save_creates_one_card` | The API check (one card) is a step inside the UI test |
| TC-ACC-078 | Passing in CI | API: `BankRecognitionTests.Typed_bank_name_is_limited_to_100_characters`<br>Unit: `AccountRulesTests.Bank_name_length_is_limited_to_100_characters`<br>Unit: `AccountRulesTests.Missing_bank_name_is_accepted` |  |
| TC-ACC-079 | Passing in CI | API: `OnlineAccountTests.Provider_is_limited_to_50_characters`<br>Unit: `AccountRulesTests.Provider_length_is_limited_to_50_characters` |  |
| TC-ACC-080 | Passing in CI | UI: `AccountListTests.When_the_list_cannot_be_loaded_the_page_says_so_and_can_try_again` | Added during implementation; no acceptance criterion of its own (US-ACC-04/AC1 negative case) |
| TC-ACC-081 | Passing in CI | Unit: `AccountRulesTests.Names_that_differ_only_in_diacritics_are_equal`<br>API: `ManageAccountTests.Account_names_are_compared_without_diacritics`<br>API: `ManageAccountTests.Names_that_differ_only_in_the_emoji_are_different_names`<br>Integration: `AccountNameMigrationTests.Stored_names_are_normalized_like_new_ones`<br>Integration: `AccountNameMigrationTests.Migration_stops_and_changes_nothing_when_two_names_become_the_same` | Added on 2026-12-13: account names compared without diacritics, implemented with categories |
| TC-ACC-082 | Passing in CI | API: `AddBankAccountTests.Invisible_character_in_a_name_is_rejected`<br>API: `AddBankAccountTests.Line_break_or_tab_in_a_name_or_bank_name_is_rejected`<br>API: `CardTests.Line_break_or_tab_in_a_card_name_is_rejected`<br>API: `OnlineAccountTests.Line_break_or_tab_in_a_provider_is_rejected`<br>Unit: `AccountRulesTests.Bank_name_of_only_invisible_characters_is_rejected`<br>Unit: `AccountRulesTests.Name_provider_and_bank_name_with_a_control_character_inside_are_rejected`<br>Unit: `AccountRulesTests.Name_provider_and_bank_name_with_an_invisible_character_are_rejected`<br>Unit: `CardRulesTests.Card_name_with_a_line_break_or_tab_inside_is_rejected`<br>Unit: `CardRulesTests.Card_name_with_an_invisible_character_is_rejected`<br>Unit: `TextRulesTests.Control_or_invisible_character_is_rejected`<br>Unit: `TextRulesTests.Emoji_and_letters_with_marks_are_accepted`<br>Unit: `TextRulesTests.Line_break_or_tab_inside_is_rejected`<br>Unit: `TextRulesTests.Text_of_only_invisible_characters_is_empty` | Added on 2026-12-14: names are one line of visible text |

## Categories

### Acceptance criteria

| AC | Risks | Positive test cases | Negative test cases | Levels | Status |
|---|---|---|---|---|---|
| US-CAT-01/AC1 | R16 | TC-CAT-001, TC-CAT-004 | TC-CAT-001, TC-CAT-004 | Integration, API, UI, DB | Passing in CI |
| US-CAT-01/AC2 | R2 | TC-CAT-002 | TC-CAT-002 | API | Passing in CI |
| US-CAT-01/AC3 | – | TC-CAT-003 | TC-CAT-003 | Unit, API | Passing in CI |
| US-CAT-02/AC1 | – | TC-CAT-005 | TC-CAT-006 (duplicate name rejected) | Unit, API, UI, DB | Passing in CI |
| US-CAT-02/AC2 | R6, R17 | TC-CAT-006, TC-CAT-012, TC-CAT-015 | TC-CAT-006, TC-CAT-012, TC-CAT-015 | Unit, Integration, API, UI, DB | Passing in CI |
| US-CAT-02/AC3 | R2 | TC-CAT-007 | TC-CAT-006 (same name for the same user rejected) | Unit, API, UI | Passing in CI |
| US-CAT-02/AC4 | R6 | TC-CAT-008, TC-CAT-015 | TC-CAT-008, TC-CAT-015 | Unit, API, UI | Passing in CI |
| US-CAT-02/AC5 | R6 | TC-CAT-008 | TC-CAT-008 | Unit, API, UI | Passing in CI |
| US-CAT-02/AC6 | R6 | TC-CAT-008, TC-CAT-015 | TC-CAT-008, TC-CAT-015 | Unit, API, UI | Passing in CI |
| US-CAT-02/AC7 | R6 | TC-CAT-009 | TC-CAT-008 (name over the limit rejected) | Unit, API, UI, DB | Passing in CI |
| US-CAT-02/AC8 | – | TC-CAT-010 | TC-CAT-010 | Unit, API | Passing in CI |
| US-CAT-02/AC9 | R6 | TC-CAT-011 | TC-CAT-011 | Unit, API | Passing in CI |
| US-CAT-02/AC10 | R17 | TC-CAT-013 | TC-CAT-013 | API, UI | Passing in CI |
| US-CAT-02/AC11 | R6 | TC-CAT-008 | TC-CAT-008 | Unit, API, UI | Passing in CI |
| US-CAT-02/AC12 | R6 | TC-CAT-008 | TC-CAT-008 | Unit, API, UI | Passing in CI |
| US-CAT-03/AC1 | R6, R7 | TC-CAT-014, TC-CAT-015, TC-REP-025 (reports) | TC-CAT-015 | API, UI | Passing in CI |
| US-CAT-03/AC2 | – | TC-CAT-020 | TC-CAT-020 | API, UI | Passing in CI |
| US-CAT-03/AC3 | R7 | TC-CAT-021, TC-REP-022 (reports) | TC-CAT-020 (archived category not offered for new expenses) | API, UI | Passing in CI |
| US-CAT-03/AC4 | R7 | TC-CAT-022 | TC-CAT-022 | API, UI | Passing in CI |
| US-CAT-03/AC5 | R7 | TC-CAT-018, TC-CAT-020 | TC-CAT-018, TC-CAT-020 | API, UI, DB | Passing in CI |
| US-CAT-03/AC6 | R7 | TC-CAT-018, TC-EXP-038 (deleted after its last expense is deleted) | TC-CAT-018 | API, DB | Passing in CI |
| US-CAT-03/AC7 | R6, R7 | TC-CAT-019 | TC-CAT-019, TC-CAT-028, TC-EXP-038 (409 while it still has an expense) | API, UI, DB | Passing in CI |
| US-CAT-03/AC8 | R6 | TC-CAT-023 | TC-CAT-023, TC-CAT-025 | Integration, API, UI, DB | Passing in CI |
| US-CAT-03/AC9 | R6 | TC-CAT-024 | TC-CAT-024, TC-CAT-028 | API, UI | Passing in CI |
| US-CAT-03/AC10 | – | TC-CAT-026 | TC-CAT-027 (archived name still blocks) | API, UI | Passing in CI |
| US-CAT-03/AC11 | R6 | TC-CAT-027 | TC-CAT-027 | API, UI | Passing in CI |
| US-CAT-03/AC12 | R6 | TC-CAT-017 | TC-CAT-017 | API, UI | Passing in CI |
| US-CAT-03/AC13 | R7 | TC-CAT-029 | TC-CAT-029 | UI | Passing in CI |
| US-CAT-03/AC14 | – | TC-CAT-030 | TC-CAT-030 | API, UI | Passing in CI |
| US-CAT-03/AC15 | R6 | TC-CAT-015 (rename to a free name and to its own name) | TC-CAT-016 | API, UI | Passing in CI |
| US-CAT-03/AC16 | R6 | TC-CAT-023, TC-CAT-024 | TC-CAT-023, TC-CAT-024, TC-CAT-028 | API, UI | Passing in CI |

### Automated tests per test case

The level in front of a name is the test project. All 33 test cases are passing in CI. The UI parts that waited for expenses (TC-CAT-005, 014, 017, 019, 020, 021, 022, 028 and 033) were added in ET11.

| Test case | Status | Automated tests | Note |
|---|---|---|---|
| TC-CAT-001 | Passing in CI | Unit: `CategoryCatalogTests.There_are_9_predefined_categories_with_their_colors`<br>Unit: `CategoryOrderTests.Predefined_categories_are_in_the_documented_order`<br>Integration: `CategoryRegistrationTests.No_user_is_created_when_the_categories_cannot_be_saved`<br>API: `PredefinedCategoryTests.New_user_gets_the_predefined_categories_with_their_colors_in_order`<br>UI: `CategoryListTests.New_user_sees_the_predefined_categories_in_order_with_a_color_swatch_each` |  |
| TC-CAT-002 | Passing in CI | API: `PredefinedCategoryTests.A_change_by_one_user_does_not_affect_another_user` |  |
| TC-CAT-003 | Passing in CI | Unit: `CategoryOrderTests.Names_are_sorted_without_regard_to_case_and_diacritics_with_Other_last`<br>Unit: `CategoryOrderTests.Renamed_Other_takes_its_place_in_the_alphabet`<br>Unit: `CategoryOrderTests.Category_named_other_is_last_in_any_case`<br>Unit: `CategoryOrderTests.Dj_is_sorted_as_written`<br>API: `PredefinedCategoryTests.Categories_are_sorted_by_name_with_Other_last` |  |
| TC-CAT-004 | Passing in CI | Integration: `CategoryMigrationTests.Existing_users_get_the_predefined_categories_once` |  |
| TC-CAT-005 | Passing in CI | API: `CreateCategoryTests.Custom_category_is_stored_and_listed_in_its_place`<br>UI: `ExpensePaymentFormTests.A_new_category_is_offered_on_the_expense_form` |  |
| TC-CAT-006 | Passing in CI | Unit: `CategoryRulesTests.Names_that_differ_only_in_case_diacritics_and_spaces_are_duplicates`<br>Unit: `CategoryRulesTests.Different_names_are_not_duplicates`<br>Unit: `TextNormalizerTests.Texts_that_differ_only_in_diacritics_are_equal`<br>Unit: `TextNormalizerTests.Dj_in_a_word_matches_d`<br>API: `CreateCategoryTests.Duplicate_name_is_rejected_regardless_of_case_diacritics_and_spaces`<br>API: `CreateCategoryTests.Different_name_is_accepted`<br>UI: `CategoryFormTests.A_name_that_only_differs_by_case_and_spaces_is_rejected_and_a_different_name_is_saved` |  |
| TC-CAT-007 | Passing in CI | API: `CreateCategoryTests.Same_name_is_allowed_for_another_user`<br>Integration: `CategoryStorageTests.Same_name_is_allowed_for_another_user` |  |
| TC-CAT-008 | Passing in CI | Unit: `CategoryRulesTests.Name_within_the_limits_is_accepted`<br>Unit: `CategoryRulesTests.Empty_name_is_rejected`<br>Unit: `CategoryRulesTests.Name_of_31_characters_is_rejected`<br>Unit: `CategoryRulesTests.Name_that_is_not_one_line_of_visible_text_is_rejected`<br>API: `CreateCategoryTests.Name_of_30_characters_is_accepted_and_spaces_around_it_are_not_stored`<br>API: `CreateCategoryTests.Invalid_name_is_rejected`<br>UI: `CategoryFormTests.Name_is_required_and_the_form_stops_typing_at_30_characters` |  |
| TC-CAT-009 | Passing in CI | API: `CreateCategoryTests.Local_characters_are_kept_exactly`<br>UI: `CategoryFormTests.Local_characters_are_kept_exactly_in_the_list_and_in_the_stored_name` | The stored text is read back through the API |
| TC-CAT-010 | Passing in CI | Unit: `CategoryRulesTests.Default_color_is_the_first_unused_one`<br>Unit: `CategoryRulesTests.Default_color_without_any_category_is_the_first_one`<br>Unit: `CategoryRulesTests.Color_that_no_category_uses_anymore_is_offered_again`<br>Unit: `CategoryRulesTests.Default_colors_fill_the_palette_and_then_start_again`<br>Unit: `CategoryRulesTests.Least_used_color_is_chosen_when_all_are_used`<br>Unit: `CategoryRulesTests.Stored_color_in_lower_case_counts_as_used`<br>API: `CreateCategoryTests.Category_without_a_color_gets_the_first_unused_and_then_the_least_used_one` |  |
| TC-CAT-011 | Passing in CI | Unit: `CategoryRulesTests.Palette_color_or_no_color_is_accepted`<br>Unit: `CategoryRulesTests.Color_outside_the_palette_is_rejected`<br>Unit: `CategoryRulesTests.Color_is_stored_in_upper_case`<br>API: `CreateCategoryTests.Color_in_lower_case_is_stored_in_upper_case`<br>API: `CreateCategoryTests.Color_outside_the_palette_is_rejected` |  |
| TC-CAT-012 | Passing in CI | Integration: `CategoryConcurrencyTests.Same_name_sent_twice_at_the_same_moment_creates_one_category`<br>Integration: `CategoryStorageTests.Database_rejects_the_same_name_for_one_user` |  |
| TC-CAT-013 | Passing in CI | UI: `CategoryFormTests.Double_click_on_Save_creates_one_category` | The API check (one category) is a step inside the UI test |
| TC-CAT-014 | Passing in CI | Integration: `ExpenseStorageTests.Database_refuses_to_delete_what_an_expense_uses`, `ExpenseStorageTests.Usage_says_whether_a_category_account_or_card_has_expenses`<br>API: `ExpenseRelationsTests.Renaming_a_category_keeps_its_expenses`<br>UI: `ExpenseRelationsTests.Renaming_a_category_shows_the_new_name_on_its_expenses` |  |
| TC-CAT-015 | Passing in CI | API: `ManageCategoryTests.Rename_follows_the_create_rules`<br>API: `ManageCategoryTests.Own_name_is_not_a_duplicate` |  |
| TC-CAT-016 | Passing in CI | API: `ManageCategoryTests.Rename_to_the_name_of_an_archived_category_offers_no_restore`<br>UI: `CategoryDetailsTests.Renaming_to_the_name_of_an_archived_category_is_rejected_without_an_offer_to_restore` |  |
| TC-CAT-017 | Passing in CI | API: `ManageCategoryTests.Color_can_be_changed_to_another_palette_color_only`, `ExpenseRelationsTests.Changing_the_color_of_a_category_keeps_its_expenses`<br>UI: `CategoryDetailsTests.Changing_the_color_shows_the_new_color_in_the_list`, `ExpenseRelationsTests.Changing_the_color_of_a_category_keeps_its_expenses_in_it` | `#FFFFFF` cannot be chosen in the form, so it is checked in the API test only. |
| TC-CAT-018 | Passing in CI | API: `ManageCategoryTests.Category_without_expenses_goes_through_its_life_cycle` |  |
| TC-CAT-019 | Passing in CI | API: `ExpenseRelationsTests.A_category_with_an_expense_cannot_be_deleted_active_or_archived`<br>UI: `ExpenseRelationsTests.A_category_with_an_expense_cannot_be_deleted_active_or_archived` |  |
| TC-CAT-020 | Passing in CI | API: `ManageCategoryTests.Archived_category_is_not_in_the_active_list_until_it_is_restored`<br>UI: `ExpensePaymentFormTests.An_archived_category_is_not_offered_for_a_new_expense_until_it_is_restored` |  |
| TC-CAT-021 | Passing in CI | API: `ExpenseRelationsTests.An_archived_category_stays_on_old_expenses_and_in_the_filter`<br>UI: `ExpenseRelationsTests.An_archived_category_stays_on_old_expenses_and_in_the_filter` |  |
| TC-CAT-022 | Passing in CI | API: `ExpenseRelationsTests.Editing_an_expense_keeps_its_archived_category`<br>UI: `ExpensePaymentFormTests.Editing_an_expense_keeps_its_archived_category` |  |
| TC-CAT-023 | Passing in CI | API: `ManageCategoryTests.Last_active_category_cannot_be_archived`<br>UI: `CategoryDetailsTests.The_last_active_category_cannot_be_archived` |  |
| TC-CAT-024 | Passing in CI | API: `ManageCategoryTests.Last_active_category_cannot_be_deleted_but_an_archived_one_can`<br>UI: `CategoryDetailsTests.The_last_active_category_cannot_be_deleted_but_an_archived_one_can` |  |
| TC-CAT-025 | Passing in CI | Integration: `CategoryConcurrencyTests.Last_two_active_categories_archived_at_the_same_moment_leave_one_active` |  |
| TC-CAT-026 | Passing in CI | API: `ManageCategoryTests.Deleted_category_does_not_block_its_name` |  |
| TC-CAT-027 | Passing in CI | API: `ManageCategoryTests.Archived_category_blocks_its_name_and_is_offered_for_restore`<br>UI: `CategoryFormTests.An_archived_name_is_offered_for_restore_and_restore_brings_back_the_original_category` |  |
| TC-CAT-028 | Passing in CI | API: `ExpenseRelationsTests.The_last_active_category_with_expenses_cannot_be_deleted_for_the_last_active_reason`<br>UI: `ExpenseRelationsTests.The_last_active_category_with_expenses_cannot_be_deleted_for_the_last_active_reason` |  |
| TC-CAT-029 | Passing in CI | UI: `CategoryDetailsTests.Delete_asks_for_confirmation_and_cancel_keeps_the_category` |  |
| TC-CAT-030 | Passing in CI | API: `ManageCategoryTests.List_is_filtered_by_status`<br>API: `ManageCategoryTests.Unknown_status_is_rejected`<br>UI: `CategoryListTests.Status_filter_shows_active_archived_or_all_categories_and_marks_the_archived_one` |  |
| TC-CAT-031 | Passing in CI | API: `CategoryAccessTests.List_contains_only_the_users_own_categories` |  |
| TC-CAT-032 | Passing in CI | API: `CategoryAccessTests.Another_users_category_cannot_be_changed` |  |
| TC-CAT-033 | Passing in CI | UI: `AccessibilityTests.Category_pages_have_no_WCAG_2_1_AA_violations` | No acceptance criterion of its own: it checks the accessibility rule of the test plan (R12), as TC-ACC-075. |

## Expenses

### Acceptance criteria

| AC | Risks | Positive test cases | Negative test cases | Levels | Status |
|---|---|---|---|---|---|
| US-EXP-01/AC1 | – | TC-EXP-002 | TC-EXP-011 (the defaults alone are not a valid expense: no category) | API, UI | Passing in CI |
| US-EXP-01/AC2 | R1 | TC-EXP-001 | TC-EXP-011 (no category) | API, UI, DB | Passing in CI |
| US-EXP-01/AC3 | R20 | TC-EXP-003 | TC-EXP-012 (text over the limit) | Unit, API, UI, DB | Passing in CI |
| US-EXP-01/AC4 | R1 | TC-EXP-004 | TC-EXP-004 | Unit, API, UI | Passing in CI |
| US-EXP-01/AC5 | R1 | TC-EXP-004 | TC-EXP-004 | Unit, API, UI | Passing in CI |
| US-EXP-01/AC6 | R1 | TC-EXP-004 | TC-EXP-004 | Unit, API, UI | Passing in CI |
| US-EXP-01/AC7 | R1 | TC-EXP-004 | TC-EXP-004 | Unit, API, UI | Passing in CI |
| US-EXP-01/AC8 | R19 | TC-EXP-005 | TC-EXP-005 | Unit, API, DB | Passing in CI |
| US-EXP-01/AC9 | R3 | TC-EXP-006, TC-EXP-007, TC-EXP-008 | TC-EXP-006, TC-EXP-007, TC-EXP-008 | Unit, Integration | Passing in CI |
| US-EXP-01/AC10 | R3 | TC-EXP-006, TC-EXP-007, TC-EXP-008, TC-EXP-010 | TC-EXP-006, TC-EXP-007, TC-EXP-008, TC-EXP-010 | Unit, Integration, API | Passing in CI |
| US-EXP-01/AC11 | R6 | TC-EXP-011 | TC-EXP-011 | API, UI | Passing in CI |
| US-EXP-01/AC12 | R6 | TC-EXP-012 | TC-EXP-012 | Unit, API, UI | Passing in CI |
| US-EXP-01/AC13 | R17 | TC-EXP-013 | TC-EXP-013 | API, UI | Passing in CI |
| US-EXP-01/AC14 | R13 | TC-EXP-014 | TC-EXP-014 | API, UI, DB | Passing in CI |
| US-EXP-01/AC15 | R19 | TC-EXP-015 | TC-EXP-015 | Unit, UI | Passing in CI |
| US-EXP-01/AC16 | R19 | TC-EXP-015 (two decimals accepted) | TC-EXP-016 | Unit, UI | Passing in CI |
| US-EXP-01/AC17 | R19 | TC-EXP-017 | TC-EXP-017 | API, UI | Passing in CI |
| US-EXP-01/AC18 | R19 | TC-EXP-015 (amounts without a thousands separator accepted) | TC-EXP-018 | Unit, UI | Passing in CI |
| US-EXP-01/AC19 | R3 | TC-EXP-006 | TC-EXP-006 | Unit, Integration | Passing in CI |
| US-EXP-01/AC20 | R3 | TC-EXP-009 | TC-EXP-009 | Unit, API, DB | Passing in CI |
| US-EXP-01/AC21 | R19 | TC-EXP-015 (valid amounts accepted) | TC-EXP-019 | Unit, UI | Passing in CI |
| US-EXP-01/AC22 | R6 | TC-EXP-020 | TC-EXP-020 | API | Passing in CI |
| US-EXP-01/AC23 | R20 | TC-EXP-021 | TC-EXP-021 | API | Passing in CI |
| US-EXP-02/AC1 | R20 | TC-EXP-022, TC-EXP-031 | TC-EXP-022, TC-EXP-031 | Unit, API, UI, DB | Passing in CI |
| US-EXP-02/AC2 | R20 | TC-EXP-023, TC-EXP-031 | TC-EXP-023, TC-EXP-031 | Unit, API, UI | Passing in CI |
| US-EXP-02/AC3 | R20 | TC-EXP-024, TC-EXP-031 | TC-EXP-031 | Unit, API, UI | Passing in CI |
| US-EXP-02/AC4 | R20 | TC-EXP-025, TC-EXP-031 | TC-EXP-031 | Unit, API | Passing in CI |
| US-EXP-02/AC5 | R20 | TC-EXP-022 | TC-EXP-022 | API, UI, DB | Passing in CI |
| US-EXP-02/AC6 | R20 | TC-ACC-059 (archived account not offered for new expenses), TC-ACC-047 (archived card not offered for new expenses) | TC-ACC-059 (archived account not offered for new expenses), TC-ACC-047 (archived card not offered for new expenses) | API, UI | Passing in CI |
| US-EXP-02/AC7 | R20 | TC-EXP-026, TC-EXP-031 | TC-EXP-031 | Unit, API | Passing in CI |
| US-EXP-02/AC8 | R20 | TC-EXP-027, TC-EXP-031 | TC-EXP-027, TC-EXP-031 | Unit, API, UI | Passing in CI |
| US-EXP-02/AC9 | R20 | TC-EXP-028, TC-EXP-031 | TC-EXP-031 | Unit, API | Passing in CI |
| US-EXP-02/AC10 | R20 | TC-EXP-029, TC-EXP-031 | TC-EXP-031 | Unit, API, UI, DB | Passing in CI |
| US-EXP-02/AC11 | R20 | TC-EXP-031 | TC-EXP-030, TC-EXP-031 | Unit, API, DB | Passing in CI |
| US-EXP-02/AC12 | R20 | TC-EXP-024 | TC-EXP-030 (a wrong card is rejected, the account is never changed to fit it) | API, UI, DB | Passing in CI |
| US-EXP-02/AC13 | R20 | TC-EXP-029, TC-EXP-031 | TC-EXP-031 | Unit, API, UI, DB | Passing in CI |
| US-EXP-02/AC14 | R20 | TC-EXP-022, TC-EXP-027, TC-EXP-031 | TC-EXP-022, TC-EXP-027, TC-EXP-031 | Unit, API, UI, DB | Passing in CI |
| US-EXP-03/AC1 | R1 | TC-EXP-032 | TC-EXP-033 (invalid values rejected) | API, UI, DB | Passing in CI |
| US-EXP-03/AC2 | R6 | TC-EXP-032 (valid edit saved) | TC-EXP-033 | API, UI, DB | Passing in CI |
| US-EXP-03/AC3 | R7 | TC-EXP-034, TC-EXP-038 | TC-EXP-034, TC-EXP-038 | API, UI, DB | Passing in CI |
| US-EXP-03/AC4 | – | TC-EXP-034 | TC-EXP-034 | API, UI, DB | Passing in CI |
| US-EXP-03/AC5 | R20 | TC-EXP-035 | TC-EXP-035 | API, UI | Passing in CI |
| US-EXP-03/AC6 | R18 | TC-EXP-036 | TC-EXP-036 | API, UI, DB | Passing in CI |
| US-EXP-03/AC7 | R18 | TC-EXP-037 | TC-EXP-037 | API, UI | Passing in CI |
| US-EXP-03/AC8 | R20 | TC-EXP-035, TC-CAT-022 (keeping its archived category works) | TC-EXP-035, TC-CAT-022 (a change to another archived category is rejected) | API, UI | Passing in CI |
| US-EXP-03/AC9 | R18 | TC-EXP-039 | TC-EXP-036 (an edit with an old version is rejected) | API, UI, DB | Passing in CI |
| US-EXP-04/AC1 | R8 | TC-EXP-040 | TC-EXP-042 (a page size other than 20, 50 or 100 is rejected) | API, UI | Passing in CI |
| US-EXP-04/AC2 | R8 | TC-EXP-041 | TC-EXP-041 | API, UI | Passing in CI |
| US-EXP-04/AC3 | R8 | TC-EXP-041 | TC-EXP-041 | API, UI | Passing in CI |
| US-EXP-04/AC4 | R8 | TC-EXP-042 | TC-EXP-042 | API, UI | Passing in CI |
| US-EXP-04/AC5 | R3 | TC-EXP-043 | TC-EXP-043 | API, UI | Passing in CI |
| US-EXP-04/AC6 | R8 | TC-EXP-044 | TC-EXP-044 | API, UI | Passing in CI |
| US-EXP-04/AC7 | R8 | TC-EXP-045 | TC-EXP-045 | API | Passing in CI |
| US-EXP-04/AC8 | R8 | TC-EXP-046 | TC-EXP-046 | API | Passing in CI |
| US-EXP-04/AC9 | R8 | TC-EXP-047 | TC-EXP-047 | API, UI | Passing in CI |
| US-EXP-04/AC10 | R8 | TC-EXP-048 | TC-EXP-048 | Unit, API | Passing in CI |
| US-EXP-04/AC11 | R8 | TC-EXP-050 | TC-EXP-050 | API | Passing in CI |
| US-EXP-04/AC12 | R8 | TC-EXP-051 | TC-EXP-051 | API | Passing in CI |
| US-EXP-04/AC13 | R8 | TC-EXP-052 | TC-EXP-052 | UI | Passing in CI |
| US-EXP-04/AC14 | R13 | TC-EXP-053 | TC-EXP-053 | API, UI | Passing in CI |
| US-EXP-04/AC15 | R8 | TC-EXP-054 | TC-EXP-054 | API, UI | Passing in CI |
| US-EXP-04/AC16 | R8 | TC-EXP-055 | TC-EXP-055 | API, UI | Passing in CI |
| US-EXP-04/AC17 | R8 | TC-EXP-056 | TC-EXP-056 | UI | Passing in CI |
| US-EXP-04/AC18 | R2 | TC-EXP-057 | TC-EXP-057 | API | Passing in CI |
| US-EXP-04/AC19 | R3, R8 | TC-EXP-042, TC-EXP-043, TC-EXP-046, TC-EXP-047 | TC-EXP-042, TC-EXP-043, TC-EXP-046, TC-EXP-047 | API, UI | Passing in CI |
| US-EXP-04/AC20 | R8 | TC-EXP-049 | TC-EXP-049 | API | Passing in CI |
| US-EXP-04/AC21 | R8 | TC-EXP-059 | TC-EXP-059 | UI | Passing in CI |
| US-EXP-04/AC22 | R8 | TC-EXP-058 | TC-EXP-058 | UI | Passing in CI |
| US-EXP-04/AC23 | R8 | TC-EXP-061 | TC-EXP-061 | UI | Passing in CI |
| US-EXP-04/AC24 | R19 | TC-EXP-062 | TC-EXP-062 | Unit, UI | Passing in CI |
| US-EXP-04/AC25 | R12 | TC-EXP-063 | TC-EXP-063 | UI | Passing in CI |
| US-EXP-04/AC26 | R11 | TC-EXP-064 | TC-EXP-064 | UI | Passing in CI |
| US-EXP-04/AC27 | R12 | TC-EXP-065 | TC-EXP-065 | UI | Passing in CI |
| US-EXP-04/AC28 | R8 | TC-EXP-066 | TC-EXP-066 | Unit, UI | Passing in CI |

### Automated tests per test case

The level in front of a name is the test project. All 66 test cases are passing in CI: the expense endpoints, rules and storage since ET10, and the expense pages (form, details, list) since ET11. TC-EXP-062 to TC-EXP-064 came from the review of the expense list.

| Test case | Status | Automated tests | Note |
|---|---|---|---|
| TC-EXP-001 | Passing in CI | Integration: `ExpenseStorageTests.Amount_is_stored_with_exactly_two_decimals`, `ExpenseStorageTests.All_fields_are_stored_and_enums_are_text`<br>API: `CreateExpenseTests.Added_expense_is_stored_with_exactly_the_amount_sent`, `ExpenseListTests.In_the_default_list_an_expense_added_later_with_the_same_date_is_above_the_earlier_one`<br>UI: `NewExpenseFormTests.A_new_expense_is_saved_and_is_the_first_row_of_the_list` |  |
| TC-EXP-002 | Passing in CI | UI: `NewExpenseFormTests.The_form_starts_with_todays_date_and_time_in_KM_paid_by_card` |  |
| TC-EXP-003 | Passing in CI | Unit: `ExpenseTextRulesTests.Line_breaks_inside_a_note_are_kept`<br>Integration: `ExpenseStorageTests.All_fields_are_stored_and_enums_are_text`<br>API: `CreateExpenseTests.All_fields_are_stored_exactly`<br>UI: `NewExpenseFormTests.All_fields_are_saved_and_shown_in_the_details` |  |
| TC-EXP-004 | Passing in CI | Unit: `AmountRulesTests.Amount_inside_the_limits_is_accepted_and_kept_exactly`, `AmountRulesTests.Amount_outside_the_limits_is_rejected_with_its_message`, `AmountRulesTests.Api_amount_at_the_limits_is_accepted`<br>API: `CreateExpenseTests.Amount_at_the_limits_is_accepted_and_stored_exactly`<br>UI: `NewExpenseFormTests.An_amount_outside_the_limits_is_rejected_and_nothing_is_saved`, `NewExpenseFormTests.An_amount_on_the_limit_is_accepted_and_kept_exactly` |  |
| TC-EXP-005 | Passing in CI | Unit: `AmountRulesTests.A_third_decimal_is_rejected_not_rounded`, `AmountRulesTests.A_trailing_zero_of_an_api_number_is_not_a_third_decimal`<br>Integration: `ExpenseStorageTests.Amount_is_stored_with_exactly_two_decimals`<br>API: `CreateExpenseTests.A_third_decimal_is_rejected_never_rounded`, `CreateExpenseTests.Two_decimals_and_a_trailing_zero_are_accepted` |  |
| TC-EXP-006 | Passing in CI | Unit: `ExpenseDateRulesTests.At_23_59_the_same_local_day_is_accepted_and_the_next_one_is_not`, `ExpenseDateRulesTests.A_later_time_on_the_same_local_day_is_accepted`<br>Integration: `ExpenseDateClockTests.At_the_end_of_a_local_day_the_same_day_is_accepted_and_the_next_one_is_not`, `ExpenseDateClockTests.A_later_time_on_the_same_local_day_is_accepted` | Unit rules and the API with a fake clock (Integration) |
| TC-EXP-007 | Passing in CI | Unit: `ExpenseDateRulesTests.Just_after_local_midnight_the_local_date_decides_not_the_utc_date`<br>Integration: `ExpenseDateClockTests.Just_after_local_midnight_the_local_date_decides` |  |
| TC-EXP-008 | Passing in CI | Unit: `ExpenseDateRulesTests.On_the_days_the_clocks_change_the_same_day_is_accepted_and_the_next_is_not`<br>Integration: `ExpenseDateClockTests.On_the_days_the_clocks_change_the_same_day_is_accepted_and_the_next_is_not` |  |
| TC-EXP-009 | Passing in CI | Unit: `ExpenseDateRulesTests.A_time_that_does_not_exist_is_rejected`, `ExpenseDateRulesTests.A_time_that_happens_twice_is_the_first_one_with_the_summer_offset`, `ExpenseDateRulesTests.The_first_time_after_the_skipped_hour_is_accepted_with_the_summer_offset`, `ExpenseDateRulesTests.The_api_date_is_local_time_without_an_offset`, `ExpenseDateRulesTests.An_api_date_with_an_offset_or_not_a_date_is_not_valid`<br>Integration: `ExpenseStorageTests.Date_is_stored_with_its_local_time_and_offset`<br>API: `CreateExpenseTests.A_local_time_that_does_not_exist_is_rejected`, `CreateExpenseTests.A_date_with_an_offset_or_not_a_date_is_not_valid` |  |
| TC-EXP-010 | Passing in CI | API: `CreateExpenseTests.A_date_two_days_ahead_is_rejected_and_yesterday_is_accepted` |  |
| TC-EXP-011 | Passing in CI | API: `CreateExpenseTests.Category_is_required`<br>UI: `NewExpenseFormTests.Category_is_required_and_the_form_is_saved_when_one_is_chosen` |  |
| TC-EXP-012 | Passing in CI | Unit: `ExpenseTextRulesTests.Merchant_and_description_accept_100_characters_and_reject_101`, `ExpenseTextRulesTests.A_blank_text_is_empty`, `ExpenseTextRulesTests.Merchant_and_description_may_contain_line_breaks_and_tabs`<br>API: `CreateExpenseTests.Texts_at_the_limit_are_accepted_and_longer_ones_are_rejected`, `CreateExpenseTests.A_merchant_of_spaces_is_stored_empty_and_line_breaks_are_allowed`<br>UI: `NewExpenseFormTests.Texts_stop_at_their_limits_and_the_text_at_the_limit_is_saved`, `NewExpenseFormTests.A_merchant_of_spaces_only_is_saved_as_no_merchant` |  |
| TC-EXP-013 | Passing in CI | UI: `NewExpenseFormTests.A_double_click_on_Save_creates_one_expense` | The API check (one expense) is a step inside the UI test |
| TC-EXP-014 | Passing in CI | API: `CreateExpenseTests.Every_supported_currency_is_stored_as_sent`, `CreateExpenseTests.A_currency_that_is_not_exactly_a_supported_code_is_rejected`<br>UI: `NewExpenseFormTests.An_expense_in_EUR_is_saved_and_shown_in_EUR_also_from_a_KM_account` |  |
| TC-EXP-015 | Passing in CI | Unit: `AmountRulesTests.Decimal_comma_and_point_are_both_accepted`<br>UI: `NewExpenseFormTests.A_decimal_comma_and_a_decimal_point_are_both_accepted` |  |
| TC-EXP-016 | Passing in CI | UI: `NewExpenseFormTests.A_third_decimal_cannot_be_typed` |  |
| TC-EXP-017 | Passing in CI | UI: `NewExpenseFormTests.A_pasted_third_decimal_is_reported_and_not_cut` | The API check (no expense, then one of 10.55) is a step inside the UI test |
| TC-EXP-018 | Passing in CI | Unit: `AmountRulesTests.A_thousands_separator_is_rejected_and_never_misread`<br>UI: `NewExpenseFormTests.A_thousands_separator_is_rejected_and_never_misread`, `NewExpenseFormTests.A_thousand_written_without_a_separator_is_accepted` |  |
| TC-EXP-019 | Passing in CI | Unit: `AmountRulesTests.Text_that_is_not_an_amount_is_rejected`<br>UI: `NewExpenseFormTests.Text_that_is_not_an_amount_is_rejected` |  |
| TC-EXP-020 | Passing in CI | Unit: `ExpenseTextRulesTests.Required_message_names_the_field`, `PaymentRulesTests.An_unknown_payment_method_is_not_parsed`<br>API: `CreateExpenseTests.A_missing_required_field_is_rejected` |  |
| TC-EXP-021 | Passing in CI | API: `CreateExpenseTests.An_archived_category_account_or_card_is_rejected_and_the_active_ones_are_accepted` |  |
| TC-EXP-022 | Passing in CI | API: `PaymentTests.A_cash_expense_with_an_account_is_rejected_and_without_one_is_accepted`<br>UI: `ExpensePaymentFormTests.A_cash_expense_has_no_account_and_no_card` |  |
| TC-EXP-023 | Passing in CI | UI: `ExpensePaymentFormTests.The_cards_offered_are_the_active_cards_of_the_chosen_account` | The API check (the saved account and card) is a step inside the UI test |
| TC-EXP-024 | Passing in CI | API: `ChangeExpenseTests.Changing_only_the_amount_of_an_expense_without_account_keeps_it_without_account`, `PaymentTests.A_card_payment_without_account_and_card_is_stored_without_them`<br>UI: `ExpensePaymentFormTests.A_card_expense_without_account_and_card_stays_without_them_when_the_amount_is_edited` |  |
| TC-EXP-025 | Passing in CI | API: `PaymentTests.Payment_method_account_and_card_follow_the_decision_table` | Covered by the decision table test (one row for an online account paid from its balance) |
| TC-EXP-026 | Passing in CI | API: `PaymentTests.Payment_method_account_and_card_follow_the_decision_table` | Covered by the decision table test (a PayPal payment passed to a bank card) |
| TC-EXP-027 | Passing in CI | API: `PaymentTests.Payment_method_account_and_card_follow_the_decision_table`<br>UI: `ExpensePaymentFormTests.A_bank_transfer_offers_only_bank_accounts_and_no_card` |  |
| TC-EXP-028 | Passing in CI | API: `PaymentTests.Payment_method_account_and_card_follow_the_decision_table` | Covered by the decision table test (Other with and without an account and card) |
| TC-EXP-029 | Passing in CI | Unit: `PaymentRulesTests.The_account_is_taken_from_the_card_only_when_none_is_chosen`<br>API: `PaymentTests.A_card_without_an_account_is_stored_with_the_account_of_the_card`<br>UI: `ExpensePaymentFormTests.Choosing_a_card_sets_its_account_and_changing_the_account_drops_the_card` |  |
| TC-EXP-030 | Passing in CI | API: `ChangeExpenseTests.A_card_of_another_account_is_rejected_when_changing_an_expense`, `PaymentTests.A_card_of_another_account_is_rejected_with_the_message_and_nothing_is_created` |  |
| TC-EXP-031 | Passing in CI | Unit: `PaymentRulesTests.Decision_table_of_payment_method_account_and_card`<br>API: `PaymentTests.Payment_method_account_and_card_follow_the_decision_table` |  |
| TC-EXP-032 | Passing in CI | API: `ChangeExpenseTests.Changing_the_amount_stores_it_and_gives_a_new_version`, `ChangeExpenseTests.Changing_the_texts_changes_what_the_search_finds`<br>UI: `ChangeExpenseTests.Changing_the_amount_shows_the_new_amount_in_the_list_and_in_the_API` |  |
| TC-EXP-033 | Passing in CI | API: `ChangeExpenseTests.Editing_follows_the_create_rules_and_leaves_the_expense_unchanged`, `ChangeExpenseTests.An_invalid_change_with_an_old_version_is_rejected_as_invalid_not_as_a_conflict`<br>UI: `ChangeExpenseTests.An_edit_that_breaks_a_rule_is_rejected_and_the_expense_is_unchanged` |  |
| TC-EXP-034 | Passing in CI | API: `ChangeExpenseTests.A_deleted_expense_is_gone_from_the_list_and_the_database`<br>UI: `ChangeExpenseTests.Delete_asks_first_cancel_keeps_the_expense_and_confirm_removes_it` |  |
| TC-EXP-035 | Passing in CI | API: `ChangeExpenseTests.Editing_keeps_an_archived_account_and_card_and_rejects_a_change_to_another_archived_one`<br>UI: `ExpensePaymentFormTests.Editing_an_expense_keeps_its_archived_account_and_card` |  |
| TC-EXP-036 | Passing in CI | Integration: `ExpenseConcurrencyTests.Two_changes_with_the_same_version_at_the_same_moment_save_one_and_refuse_the_other`, `ExpenseStorageTests.Version_changes_with_every_save`, `ExpenseStorageTests.Save_with_an_old_version_is_refused_and_the_first_change_is_kept`, `ExpenseStorageTests.Save_with_the_current_version_works`<br>API: `ChangeExpenseTests.A_save_with_an_old_version_is_refused_and_the_first_change_is_kept`, `ChangeExpenseTests.An_invalid_change_with_an_old_version_is_rejected_as_invalid_not_as_a_conflict`, `ChangeExpenseTests.An_empty_or_unreadable_version_is_rejected_and_nothing_changes`, `ChangeExpenseTests.A_change_without_a_version_is_rejected`<br>UI: `ChangeExpenseTests.The_second_of_two_saves_from_two_tabs_is_rejected_and_nothing_is_overwritten` |  |
| TC-EXP-037 | Passing in CI | Integration: `ExpenseConcurrencyTests.A_change_and_a_delete_at_the_same_moment_never_give_a_server_error`<br>API: `ChangeExpenseTests.Deleting_an_expense_twice_gives_204_and_then_404`, `ChangeExpenseTests.Changing_a_deleted_expense_is_404`<br>UI: `ChangeExpenseTests.Deleting_an_expense_that_is_already_deleted_says_so_and_the_list_has_no_trace_of_it` |  |
| TC-EXP-038 | Passing in CI | API: `ChangeExpenseTests.After_the_last_expense_is_deleted_its_category_and_account_can_be_deleted` |  |
| TC-EXP-039 | Passing in CI | API: `ChangeExpenseTests.An_expense_is_deleted_even_if_it_was_changed_in_the_meantime` |  |
| TC-EXP-040 | Passing in CI | Integration: `ExpenseStorageTests.Sorting_by_date_orders_moments_around_the_clock_change`<br>API: `ExpenseListTests.List_is_sorted_by_date_newest_first_with_20_per_page_by_default`<br>UI: `ExpenseListTests.The_newest_expense_is_first_and_a_page_has_20_rows` |  |
| TC-EXP-041 | Passing in CI | API: `ExpenseListTests.Twenty_expenses_are_one_page_and_a_21st_goes_to_page_two`<br>UI: `ExpenseListTests.Twenty_expenses_are_one_page_and_a_21st_goes_to_page_two` |  |
| TC-EXP-042 | Passing in CI | Unit: `ExpenseListRulesTests.Page_size_is_20_50_or_100`<br>API: `ExpenseListTests.Page_sizes_50_and_100_give_that_many_and_a_page_after_the_last_is_empty`, `ExpenseListTests.The_biggest_page_number_gives_an_empty_page_with_the_right_total`, `ExpenseListTests.A_page_size_or_page_that_is_not_allowed_is_rejected`<br>UI: `ExpenseListTests.A_page_size_of_50_or_100_shows_that_many_rows` |  |
| TC-EXP-043 | Passing in CI | Unit: `ExpenseListRulesTests.Period_with_the_same_start_and_end_is_valid_and_a_reversed_one_is_not`<br>Integration: `ExpenseStorageTests.Cast_to_date_gives_the_local_date_not_the_utc_date`<br>API: `ExpenseListTests.Period_includes_the_first_and_the_last_local_day`<br>UI: `ExpenseListTests.The_period_filter_includes_the_first_and_the_last_day_and_reports_a_reversed_period` |  |
| TC-EXP-044 | Passing in CI | API: `ExpenseFilterTests.Category_filter_returns_the_chosen_categories_also_when_one_is_archived`<br>UI: `ExpenseListTests.The_category_filter_finds_the_chosen_categories_also_an_archived_one` |  |
| TC-EXP-045 | Passing in CI | API: `ExpenseFilterTests.Payment_method_filter_returns_only_the_chosen_methods` |  |
| TC-EXP-046 | Passing in CI | Unit: `ExpenseListRulesTests.Amount_range_minimum_cannot_be_greater_than_maximum`<br>API: `ExpenseListTests.Amount_range_includes_both_ends` |  |
| TC-EXP-047 | Passing in CI | Unit: `ExpenseListRulesTests.Search_accepts_100_characters_and_rejects_101`<br>API: `ExpenseFilterTests.Search_finds_the_text_in_merchant_description_and_note`, `ExpenseFilterTests.A_search_of_100_characters_works_and_101_is_rejected`<br>UI: `ExpenseListTests.Search_finds_merchant_description_and_note_and_a_too_long_search_is_reported` |  |
| TC-EXP-048 | Passing in CI | Unit: `SearchPatternTests.The_term_is_normalized`, `TextNormalizerTests.Search_term_matches_without_case_and_diacritics`, `TextNormalizerTests.Search_term_does_not_match_an_unrelated_text`, `TextNormalizerTests.Dj_in_a_word_matches_d`<br>API: `ExpenseFilterTests.Search_ignores_diacritics_and_letter_case` |  |
| TC-EXP-049 | Passing in CI | Unit: `SearchPatternTests.Special_characters_are_escaped`<br>API: `ExpenseFilterTests.Search_treats_special_characters_as_text` |  |
| TC-EXP-050 | Passing in CI | Integration: `ExpenseStorageTests.Sequence_follows_the_creation_order`, `ExpenseStorageTests.Sorting_by_date_orders_moments_around_the_clock_change`<br>API: `ExpenseListTests.Equal_values_are_ordered_by_creation_and_no_expense_repeats_between_pages`, `ExpenseListTests.In_the_default_list_an_expense_added_later_with_the_same_date_is_above_the_earlier_one`, `ExpenseListTests.Sorting_by_amount_and_by_date_orders_correctly_in_both_directions` | Equal values are ordered by creation, in the direction of the sort (US-EXP-04/AC11 notes) |
| TC-EXP-051 | Passing in CI | API: `ExpenseFilterTests.Combined_filters_return_only_the_expenses_that_match_all_of_them` |  |
| TC-EXP-052 | Passing in CI | UI: `ExpenseListTests.A_filter_without_results_says_so_and_clear_filters_shows_everything_again` |  |
| TC-EXP-053 | Passing in CI | API: `ExpenseListTests.Totals_are_per_currency_over_all_filtered_expenses`<br>UI: `ExpenseListTests.Totals_are_per_currency_over_all_filtered_expenses` |  |
| TC-EXP-054 | Passing in CI | API: `ExpenseFilterTests.No_account_filter_returns_expenses_without_an_account`<br>UI: `ExpenseListTests.The_No_account_filter_shows_the_expenses_without_an_account` |  |
| TC-EXP-055 | Passing in CI | API: `ExpenseFilterTests.Account_filter_returns_the_chosen_accounts_also_when_one_is_archived`<br>UI: `ExpenseListTests.The_account_filter_finds_the_chosen_accounts_also_an_archived_one` |  |
| TC-EXP-056 | Passing in CI | UI: `ExpenseListTests.A_changed_filter_search_or_sorting_goes_back_to_page_1` |  |
| TC-EXP-057 | Passing in CI | API: `ExpenseListTests.List_and_totals_contain_only_the_users_own_expenses`, `ExpenseListTests.A_filter_by_another_users_account_or_category_returns_nothing_and_is_not_an_error` |  |
| TC-EXP-058 | Passing in CI | UI: `ExpenseListTests.When_the_list_cannot_be_loaded_the_page_says_so_and_can_try_again` |  |
| TC-EXP-059 | Passing in CI | UI: `ExpenseListTests.Deleting_the_only_expense_on_the_last_page_shows_page_1_not_an_empty_page`, `ExpenseListTests.Deleting_one_of_two_expenses_on_page_2_keeps_page_2_open` |  |
| TC-EXP-060 | Passing in CI | UI: `AccessibilityTests.Expense_pages_have_no_WCAG_2_1_AA_violations` | No acceptance criterion of its own: it checks the accessibility rule of the test plan (R12), as TC-ACC-075 |
| TC-EXP-061 | Passing in CI | UI: `ExpenseListTests.A_user_without_expenses_sees_an_invitation_and_not_no_results` |  |
| TC-EXP-062 | Passing in CI | Unit: `ExpenseListRulesTests.A_filter_amount_accepts_a_decimal_comma_or_point`, `ExpenseListRulesTests.An_empty_filter_amount_means_no_limit`, `ExpenseListRulesTests.A_filter_amount_that_could_be_misread_is_rejected`. UI: `ExpenseListStateTests.A_filter_amount_that_could_be_misread_is_reported`, `ExpenseListStateTests.A_filter_amount_with_a_decimal_comma_filters_the_list` |  |
| TC-EXP-063 | Passing in CI | UI: `ExpenseListStateTests.The_focus_stays_on_the_Next_button_when_the_next_page_loads`, `ExpenseListStateTests.A_double_click_on_Next_moves_one_page_only` |  |
| TC-EXP-064 | Passing in CI | UI: `ExpenseListStateTests.A_user_who_signs_in_after_the_session_ended_does_not_inherit_the_previous_filters` |  |
| TC-EXP-065 | Passing in CI | UI: `ExpenseFiltersTests.The_filters_are_closed_until_the_button_opens_them_and_stay_open_after_Apply`, `ExpenseFiltersTests.A_user_without_expenses_has_no_Filters_button` |  |
| TC-EXP-066 | Passing in CI | Unit: `ExpenseListQueryTests.Kinds_of_filters_are_counted_and_not_their_values`<br>UI: `ExpenseFiltersTests.The_button_says_how_many_kinds_of_filters_are_applied` |  |

## Reports

### Acceptance criteria

| AC | Risks | Positive test cases | Negative test cases | Levels | Status |
|---|---|---|---|---|---|
| US-REP-01/AC1 | R3 | TC-REP-001 | TC-REP-001 | UI | Passing in CI |
| US-REP-01/AC2 | R3 | TC-REP-002, TC-REP-003 | TC-REP-002, TC-REP-003 | Unit, API | Passing in CI |
| US-REP-01/AC3 | R3 | TC-REP-003, TC-REP-004 | TC-REP-003, TC-REP-004 | Unit, API | Passing in CI |
| US-REP-01/AC4 | R3 | TC-REP-003, TC-REP-005 | TC-REP-003, TC-REP-005 | Unit, API | Passing in CI |
| US-REP-01/AC5 | R3 | TC-REP-003, TC-REP-004 | TC-REP-003, TC-REP-004 | Unit, API | Passing in CI |
| US-REP-01/AC6 | R3 | TC-REP-007 | TC-REP-007 | Unit, UI | Passing in CI |
| US-REP-01/AC7 | R3 | TC-REP-008 | TC-REP-008 | UI | Passing in CI |
| US-REP-01/AC8 | R1, R13 | TC-REP-009, TC-REP-010 | TC-REP-009 | API, UI | Passing in CI |
| US-REP-01/AC9 | R3 | TC-REP-006 | TC-REP-006 | API | Passing in CI |
| US-REP-01/AC10 | R8 | TC-REP-011 | TC-REP-011 | API, UI | Passing in CI |
| US-REP-01/AC11 | R2 | TC-REP-012 | TC-REP-012 | API | Passing in CI |
| US-REP-01/AC12 | R1 | TC-REP-010, TC-REP-013 | TC-REP-013 | API | Passing in CI |
| US-REP-01/AC13 | R8 | TC-REP-014 | TC-REP-014 | UI | Passing in CI |
| US-REP-01/AC14 | R3, R6 | TC-REP-015, TC-REP-017 | TC-REP-015, TC-REP-017 | Unit, API | Passing in CI |
| US-REP-01/AC15 | R3 | TC-REP-016 | TC-REP-016 | Unit, UI | Passing in CI |
| US-REP-01/AC16 | R3 | TC-REP-001 | TC-REP-001 | UI | Passing in CI |
| US-REP-01/AC17 | R6 | TC-REP-031 | TC-REP-031 | UI | Passing in CI |
| US-REP-01/AC18 | R3 | TC-REP-006 | TC-REP-006 | API | Passing in CI |
| US-REP-01/AC19 | R8 | TC-REP-032 | TC-REP-032 | UI | Passing in CI |
| US-REP-01/AC20 | R3 | TC-REP-033 | TC-REP-033 | Unit, UI | Passing in CI |
| US-REP-01/AC21 | R1 | TC-REP-024 | TC-REP-024 | Unit, UI | Passing in CI |
| US-REP-02/AC1 | R13 | TC-REP-018 | TC-REP-018 | API, UI | Passing in CI |
| US-REP-02/AC2 | R13 | TC-REP-018 | TC-REP-018 | API, UI | Passing in CI |
| US-REP-02/AC3 | R1 | TC-REP-019 | TC-REP-021 (expenses outside the period are in neither sum) | API | Passing in CI |
| US-REP-02/AC4 | R13 | TC-REP-018, TC-REP-020 | TC-REP-018, TC-REP-020 | Unit, API, UI | Passing in CI |
| US-REP-02/AC5 | R8 | TC-REP-021 | TC-REP-021 | API | Passing in CI |
| US-REP-02/AC6 | R7 | TC-REP-022 | TC-REP-022 | API, UI | Passing in CI |
| US-REP-02/AC7 | R8 | TC-REP-023 | TC-REP-023 | API, UI | Passing in CI |
| US-REP-02/AC8 | R1 | TC-REP-024 | TC-REP-024 | Unit, UI | Passing in CI |
| US-REP-02/AC9 | R1 | TC-REP-024 | TC-REP-024 | Unit, UI | Passing in CI |
| US-REP-02/AC10 | R7 | TC-REP-025 | TC-REP-025 | API, UI | Passing in CI |
| US-REP-02/AC11 | R8 | TC-REP-030 | TC-REP-030 | API, UI | Passing in CI |
| US-REP-03/AC1 | R1 | TC-REP-026 | TC-REP-026 | Unit, UI | Passing in CI |
| US-REP-03/AC2 | R1 | TC-REP-026 | TC-REP-026 | Unit, UI | Passing in CI |
| US-REP-03/AC3 | R12 | TC-REP-027 | TC-REP-027 | UI | Passing in CI |
| US-REP-03/AC4 | R12 | TC-REP-028 | TC-REP-028 | UI | Passing in CI |
| US-REP-03/AC5 | R1 | TC-REP-026 | TC-REP-026 | Unit, UI | Passing in CI |

### Automated tests per test case

The level in front of a name is the test project. All 33 test cases are passing in CI. TC-REP-020 got its API test in step E. **Automated** means the tests are written and pass locally; they become **Passing in CI** after a green run.

| Test case | Status | Automated tests | Note |
|---|---|---|---|
| TC-REP-001 | Passing in CI | Unit: `ReportPeriodTextTests.The_period_is_written_in_full`<br>UI: `ReportPeriodTests.The_page_opens_with_the_current_month`, `ReportTimeZoneTests.Today_is_decided_in_the_time_zone_of_the_user_and_not_of_the_device` | The page text of the period is checked by a unit test; part (b) runs with the browser time zone set to UTC. |
| TC-REP-002 | Passing in CI | API: `ReportPeriodTests.A_day_runs_from_00_00_to_23_59` |  |
| TC-REP-003 | Passing in CI | Unit: `ReportPeriodTests.The_period_has_the_expected_first_and_last_day` |  |
| TC-REP-004 | Passing in CI | API: `ReportPeriodTests.A_week_is_Monday_to_Sunday_for_every_day_of_the_week` |  |
| TC-REP-005 | Passing in CI | API: `ReportPeriodTests.A_month_runs_from_the_first_to_the_last_day_also_in_a_leap_year` |  |
| TC-REP-006 | Passing in CI | API: `ReportPeriodTests.A_day_of_23_or_25_hours_counts_both_of_its_expenses`, `ReportPeriodTests.An_expense_after_local_midnight_belongs_to_its_local_date_not_the_utc_date` |  |
| TC-REP-007 | Passing in CI | Unit: `ReportPeriodTests.Previous_and_Next_move_by_exactly_one_period`, `ReportPeriodTextTests.The_period_is_written_in_full`<br>UI: `ReportPeriodTests.Previous_and_Next_move_by_one_month_and_February_is_not_skipped` |  |
| TC-REP-008 | Passing in CI | UI: `ReportPeriodTests.Next_is_disabled_in_the_period_of_today_and_enabled_after_Previous` |  |
| TC-REP-009 | Passing in CI | API: `ReportTotalsTests.Every_currency_has_its_own_total_and_none_are_added_together`<br>UI: `ReportContentTests.Every_currency_has_its_own_total_and_there_is_no_mixed_total` |  |
| TC-REP-010 | Passing in CI | API: `ReportTotalsTests.The_report_equals_the_list_filtered_by_the_same_period_and_the_sums_of_the_test` |  |
| TC-REP-011 | Passing in CI | API: `ReportPeriodTests.A_period_without_expenses_is_an_empty_report_and_not_an_error`<br>UI: `ReportPeriodTests.A_period_without_expenses_shows_the_message_and_no_chart` |  |
| TC-REP-012 | Passing in CI | API: `ReportTotalsTests.Only_the_expenses_of_the_user_are_counted` |  |
| TC-REP-013 | Passing in CI | API: `ReportTotalsTests.The_report_follows_a_changed_or_deleted_expense` |  |
| TC-REP-014 | Passing in CI | Unit: `ReportsApiTests.A_report_is_read_from_the_answer`, `ReportsApiTests.A_server_that_does_not_answer_in_time_gives_a_message`, `ReportsApiTests.An_answer_that_is_not_a_report_gives_a_message`, `ReportsApiTests.An_answer_with_an_unknown_encoding_gives_a_message`, `ReportsApiTests.An_error_status_gives_a_message_and_no_report`, `ReportsApiTests.An_unreachable_server_gives_a_message`, `ReportsApiTests.The_request_names_the_period_and_the_date`<br>UI: `ReportPeriodTests.A_report_that_cannot_be_loaded_says_so_and_Try_again_shows_it`, `ReportPeriodTests.A_report_that_cannot_be_read_says_so_and_Previous_still_moves_by_one_month` | The unit tests use a fake HTTP handler; the UI tests change the answer through `Page.RouteAsync`: one answers 500, the other gives the real answer an encoding that does not exist. |
| TC-REP-015 | Passing in CI | Unit: `ReportRequestRulesTests.A_period_other_than_day_week_or_month_is_rejected`<br>API: `ReportPeriodTests.An_invalid_request_is_rejected_and_the_valid_one_is_not` |  |
| TC-REP-016 | Passing in CI | Unit: `ReportPeriodTests.Switching_the_kind_keeps_today_or_the_first_day_of_the_shown_period`<br>UI: `ReportPeriodTests.Switching_the_kind_gives_the_period_of_today_or_of_the_first_day` |  |
| TC-REP-017 | Passing in CI | Unit: `ReportPeriodTests.The_first_week_and_the_last_month_of_the_calendar_exist`, `ReportRequestRulesTests.A_week_at_the_end_of_the_calendar_is_not_valid`<br>API: `ReportPeriodTests.The_limits_of_the_calendar_give_an_empty_report_or_400_and_never_500` |  |
| TC-REP-018 | Passing in CI | Unit: `ShareRulesTests.The_share_is_written_with_one_decimal`<br>API: `ReportTotalsTests.Categories_have_amount_number_and_share_and_each_currency_has_its_own_list`<br>UI: `ReportContentTests.Categories_have_amount_number_and_share_in_each_currency` |  |
| TC-REP-019 | Passing in CI | API: `ReportTotalsTests.Categories_and_accounts_both_add_up_to_the_total` |  |
| TC-REP-020 | Passing in CI | Unit: `ReportOrderTests.Equal_category_amounts_are_ordered_by_name_with_Other_last`<br>API: `ReportTotalsTests.Equal_amounts_follow_the_order_of_the_category_list` |  |
| TC-REP-021 | Passing in CI | API: `ReportTotalsTests.Categories_and_accounts_without_expenses_in_the_period_are_not_listed` |  |
| TC-REP-022 | Passing in CI | API: `ReportTotalsTests.An_archived_category_and_account_are_counted_and_marked_as_archived`<br>UI: `ReportContentTests.An_archived_category_and_account_are_counted_and_marked_as_archived` |  |
| TC-REP-023 | Passing in CI | Unit: `ReportOrderTests.No_account_is_last_even_when_it_has_the_largest_amount`<br>API: `ReportTotalsTests.Expenses_without_an_account_are_a_group_that_is_always_last`<br>UI: `ReportContentTests.Expenses_without_an_account_are_listed_last_as_No_account` |  |
| TC-REP-024 | Passing in CI | Unit: `MoneyTextTests.An_amount_is_written_with_two_decimals_and_a_comma_between_thousands`<br>UI: `ReportContentTests.A_small_share_is_below_a_tenth_and_thousands_have_a_separator` |  |
| TC-REP-025 | Passing in CI | API: `ReportTotalsTests.A_renamed_category_or_account_shows_its_new_name_for_an_earlier_period`<br>UI: `ReportContentTests.A_renamed_category_and_account_show_their_new_names_for_an_earlier_period` |  |
| TC-REP-026 | Passing in CI | Unit: `BarRulesTests.The_largest_bar_is_full_and_the_others_are_in_proportion`<br>UI: `ReportChartTests.Bars_have_the_right_length_color_and_order_in_every_currency` |  |
| TC-REP-027 | Passing in CI | UI: `ReportChartTests.Categories_of_the_same_color_are_told_apart_by_their_names_and_amounts` |  |
| TC-REP-028 | Passing in CI | UI: `ReportChartTests.The_data_of_the_chart_is_available_as_a_table_and_the_chart_is_not_read` |  |
| TC-REP-029 | Passing in CI | UI: `ReportAccessibilityTests.The_report_page_has_no_WCAG_2_1_AA_violations` | One test goes through three states of the page (two currencies with an archived category, an empty period, a load error). |
| TC-REP-030 | Passing in CI | Unit: `ReportOrderTests.Accounts_follow_the_amount_then_the_name_and_No_account_is_last`, `ShareRulesTests.The_share_is_written_with_one_decimal`<br>API: `ReportTotalsTests.Accounts_have_amount_number_and_share_and_the_largest_is_first`<br>UI: `ReportContentTests.Accounts_have_amount_number_and_share_and_the_largest_is_first` |  |
| TC-REP-031 | Passing in CI | UI: `ReportPeriodTests.An_empty_date_field_keeps_the_period_and_sends_no_request` |  |
| TC-REP-032 | Passing in CI | UI: `ReportPeriodTests.A_second_click_on_Next_before_the_answer_moves_one_period_only`, `ReportPeriodTests.A_slow_answer_for_an_earlier_date_does_not_replace_the_period_shown` | The UI tests hold back answers with `Page.RouteAsync`. Checked by mutation: without ignoring the second click, or without dropping the stale answer, one of the two tests fails. |
| TC-REP-033 | Passing in CI | Unit: `ReportPeriodTests.Next_is_offered_only_before_the_period_that_contains_today`<br>UI: `ReportPeriodTests.A_date_after_today_shows_an_empty_period_and_Next_is_disabled` |  |

## Budget

### Acceptance criteria

| AC | Risks | Positive test cases | Negative test cases | Levels | Status |
|---|---|---|---|---|---|
| US-BUD-01/AC1 | R14 | TC-BUD-001, TC-BUD-002 | TC-BUD-001, TC-BUD-002 | Unit, Integration, API, UI, DB | Passing in CI |
| US-BUD-01/AC2 | R14 | TC-BUD-002, TC-BUD-003 | TC-BUD-002, TC-BUD-003 | Unit, API | Passing in CI |
| US-BUD-01/AC3 | R6, R14 | TC-BUD-002, TC-BUD-008 | TC-BUD-002, TC-BUD-008 | Unit, API | Passing in CI |
| US-BUD-01/AC4 | R14 | TC-BUD-002, TC-BUD-004 | TC-BUD-002, TC-BUD-004 | Unit, API, UI | Passing in CI |
| US-BUD-01/AC5 | R14 | TC-BUD-005 | TC-BUD-005 | Unit, UI | Passing in CI |
| US-BUD-01/AC6 | R14 | TC-BUD-002, TC-BUD-006 | TC-BUD-002, TC-BUD-006 | Unit, API, UI | Passing in CI |
| US-BUD-01/AC7 | R19 | TC-BUD-007 | TC-BUD-007 | API, UI | Passing in CI |
| US-BUD-01/AC8 | R6 | TC-BUD-008 | TC-BUD-008 | API | Passing in CI |
| US-BUD-01/AC9 | R7 | TC-BUD-009 | TC-BUD-009 | API, UI | Passing in CI |
| US-BUD-01/AC10 | R7 | TC-BUD-010 | TC-BUD-010 | Integration, API, DB | Passing in CI |
| US-BUD-01/AC11 | R2 | TC-BUD-011 | TC-BUD-011 | API, DB | Passing in CI |
| US-BUD-01/AC12 | R17 | TC-BUD-012 | TC-BUD-012 | Integration, UI, DB | Passing in CI |
| US-BUD-01/AC13 | R6 | TC-BUD-013 | TC-BUD-013 | Unit, API | Passing in CI |
| US-BUD-01/AC14 | R14 | TC-BUD-005 | TC-BUD-005 | Unit, UI | Passing in CI |
| US-BUD-01/AC15 | R14 | TC-BUD-005, TC-BUD-006 | TC-BUD-005, TC-BUD-006 | Unit, API, UI | Passing in CI |
| US-BUD-01/AC16 | R14 | TC-BUD-005 | TC-BUD-005 | Unit, UI | Passing in CI |
| US-BUD-01/AC17 | R14 | TC-BUD-005 | TC-BUD-005 | Unit, UI | Passing in CI |
| US-BUD-01/AC18 | R14 | TC-BUD-005, TC-BUD-029 | TC-BUD-005, TC-BUD-029 | Unit, API, UI | Passing in CI |
| US-BUD-01/AC19 | R14 | TC-BUD-002, TC-BUD-030 | TC-BUD-002, TC-BUD-030 | Unit, API, UI | Passing in CI |
| US-BUD-01/AC20 | R6 | TC-BUD-031 | TC-BUD-031 | Unit, API | Passing in CI |
| US-BUD-01/AC21 | R14 | TC-BUD-037 | TC-BUD-037 | UI | Passing in CI |
| US-BUD-01/AC22 | R14 | TC-BUD-039 | TC-BUD-039 | UI | Passing in CI |
| US-BUD-01/AC23 | R14 | TC-BUD-040 | TC-BUD-040 | UI | Passing in CI |
| US-BUD-01/AC24 | R14 | TC-BUD-041 | TC-BUD-041 | UI | Passing in CI |
| US-BUD-02/AC1 | R1 | TC-BUD-014 | TC-BUD-014 | Unit, API, UI | Passing in CI |
| US-BUD-02/AC2 | R1 | TC-BUD-014 | TC-BUD-014 | Unit, API, UI | Passing in CI |
| US-BUD-02/AC3 | R1 | TC-BUD-015 | TC-BUD-015 | API, UI | Passing in CI |
| US-BUD-02/AC4 | R1 | TC-BUD-015 | TC-BUD-015 | API, UI | Passing in CI |
| US-BUD-02/AC5 | R13 | TC-BUD-016 | TC-BUD-016 | API, UI | Passing in CI |
| US-BUD-02/AC6 | R8 | TC-BUD-017 | TC-BUD-017 | API, UI | Passing in CI |
| US-BUD-02/AC7 | R1 | TC-BUD-018 | TC-BUD-018 | API | Passing in CI |
| US-BUD-02/AC8 | R3 | TC-BUD-019 | TC-BUD-019 | API, UI | Passing in CI |
| US-BUD-02/AC9 | R10 | TC-BUD-020 | TC-BUD-020 | Unit, UI | Passing in CI |
| US-BUD-02/AC10 | R8 | TC-BUD-021 | TC-BUD-021 | Unit, UI | Passing in CI |
| US-BUD-02/AC11 | R2 | TC-BUD-028 | TC-BUD-028 | API | Passing in CI |
| US-BUD-02/AC12 | R1 | TC-BUD-015 | TC-BUD-015 | API, UI | Passing in CI |
| US-BUD-02/AC13 | R1 | TC-BUD-015 | TC-BUD-015 | API, UI | Passing in CI |
| US-BUD-02/AC14 | R1 | TC-BUD-014 | TC-BUD-014 | Unit, API, UI | Passing in CI |
| US-BUD-02/AC15 | R1 | TC-BUD-014 | TC-BUD-014 | Unit, API, UI | Passing in CI |
| US-BUD-02/AC16 | R3 | TC-BUD-032 | TC-BUD-032 | Unit, UI | Passing in CI |
| US-BUD-02/AC17 | R7 | TC-BUD-033 | TC-BUD-033 | API, UI | Passing in CI |
| US-BUD-02/AC18 | R1 | TC-BUD-034 | TC-BUD-034 | Unit, UI | Passing in CI |
| US-BUD-02/AC19 | R8 | TC-BUD-035 | TC-BUD-035 | UI | Passing in CI |
| US-BUD-02/AC20 | R8 | TC-BUD-036 | TC-BUD-036 | API, UI | Passing in CI |
| US-BUD-02/AC21 | R3 | TC-BUD-038 | TC-BUD-038 | UI | Passing in CI |
| US-BUD-03/AC1 | R10 | TC-BUD-022, TC-BUD-024 | TC-BUD-022, TC-BUD-024 | Unit, API, UI | Passing in CI |
| US-BUD-03/AC2 | R10 | TC-BUD-022, TC-BUD-024 | TC-BUD-022, TC-BUD-024 | Unit, API, UI | Passing in CI |
| US-BUD-03/AC3 | R10 | TC-BUD-022 | TC-BUD-022 | Unit, API | Passing in CI |
| US-BUD-03/AC4 | R10 | TC-BUD-022, TC-BUD-024 | TC-BUD-022, TC-BUD-024 | Unit, API, UI | Passing in CI |
| US-BUD-03/AC5 | R10 | TC-BUD-022, TC-BUD-024 | TC-BUD-022, TC-BUD-024 | Unit, API, UI | Passing in CI |
| US-BUD-03/AC6 | R10 | TC-BUD-023 | TC-BUD-023 | Unit | Passing in CI |
| US-BUD-03/AC7 | R10 | TC-BUD-025 | TC-BUD-025 | API, UI | Passing in CI |
| US-BUD-03/AC8 | R10 | TC-BUD-026 | TC-BUD-026 | API | Passing in CI |
| US-BUD-03/AC9 | R10 | TC-BUD-024 | TC-BUD-024 | UI | Passing in CI |

### Automated tests per test case

The level in front of a name is the test project. All 41 test cases are passing in CI. TC-BUD-038 to TC-BUD-041 came with the dashboard (ET19).

| Test case | Status | Automated tests | Note |
|---|---|---|---|
| TC-BUD-001 | Passing in CI | Integration: `BudgetStorageTests.Amount_and_month_are_stored_exactly`<br>API: `BudgetChangeTests.A_budget_is_valid_from_its_month_on_and_not_before`<br>UI: `BudgetChangeTests.A_budget_set_in_the_form_is_not_valid_in_the_month_before` | The database part (DB level) is the integration test. |
| TC-BUD-002 | Passing in CI | Unit: `BudgetTimelineTests.The_amount_of_a_month_is_the_last_change_up_to_it`, `BudgetTimelineTests.A_category_budget_does_not_change_the_overall_budget` |  |
| TC-BUD-003 | Passing in CI | API: `BudgetChangeTests.A_changed_budget_does_not_change_earlier_months` |  |
| TC-BUD-004 | Passing in CI | Unit: `BudgetTimelineTests.An_amount_is_valid_until_the_month_before_the_next_change`<br>API: `BudgetChangeTests.A_change_entered_for_a_later_month_stays`<br>UI: `BudgetChangeTests.The_form_says_until_when_the_budget_is_valid` |  |
| TC-BUD-005 | Passing in CI | Unit: `BudgetTimelineTests.A_change_of_past_months_asks_first_and_names_them`<br>UI: `BudgetChangeTests.A_change_or_removal_in_past_months_asks_first` |  |
| TC-BUD-006 | Passing in CI | Unit: `BudgetTimelineTests.Only_a_month_with_a_budget_can_be_removed`<br>API: `BudgetChangeTests.Removing_a_budget_ends_it_from_that_month_on`, `BudgetChangeTests.Removing_a_month_without_a_budget_stores_nothing`<br>UI: `BudgetChangeTests.A_removed_budget_stays_in_the_earlier_month` |  |
| TC-BUD-007 | Passing in CI | API: `BudgetValidationTests.An_invalid_amount_is_rejected_and_the_old_budget_stays`, `BudgetValidationTests.A_valid_amount_is_saved_exactly`<br>UI: `BudgetFormTests.An_amount_with_a_decimal_comma_or_point_is_saved_exactly`, `BudgetFormTests.A_rejected_amount_keeps_the_old_budget` |  |
| TC-BUD-008 | Passing in CI | API: `BudgetChangeTests.Overall_and_category_budgets_are_independent` |  |
| TC-BUD-009 | Passing in CI | API: `BudgetValidationTests.An_archived_category_gets_no_new_budget_but_its_budget_can_be_removed`<br>UI: `BudgetFormTests.An_archived_category_is_not_offered_but_its_budget_can_be_removed` |  |
| TC-BUD-010 | Passing in CI | Integration: `BudgetStorageTests.Deleting_a_category_deletes_its_budgets_only`, `BudgetStorageTests.A_category_with_expenses_is_not_deleted_and_keeps_its_budget`<br>API: `BudgetValidationTests.Deleting_a_category_deletes_its_budgets` |  |
| TC-BUD-011 | Passing in CI | API: `BudgetChangeTests.A_user_sees_only_their_own_budgets_and_changes`, `BudgetValidationTests.A_category_that_is_not_the_users_own_is_not_valid` |  |
| TC-BUD-012 | Passing in CI | Integration: `BudgetConcurrencyTests.Two_saves_of_the_same_month_at_the_same_moment_make_one_budget`, `BudgetConcurrencyTests.Many_saves_of_an_empty_month_at_the_same_moment_all_succeed`, `BudgetStorageTests.Database_rejects_a_second_overall_budget_of_the_same_month`, `BudgetStorageTests.Database_rejects_a_second_category_budget_of_the_same_month`, `BudgetStorageTests.Another_month_category_or_user_is_allowed`<br>UI: `BudgetFormTests.A_double_click_on_Save_makes_one_budget` | The integration tests send the saves at the same moment and check the unique index; the UI test holds the first save back and double-clicks. |
| TC-BUD-013 | Passing in CI | Unit: `MonthRulesTests.Only_a_month_from_2000_01_to_2100_12_is_accepted`<br>API: `BudgetValidationTests.A_missing_or_invalid_month_is_rejected` |  |
| TC-BUD-014 | Passing in CI | Unit: `BudgetRulesTests.Spending_gives_the_remaining_amount_and_the_used_part`<br>API: `BudgetComparisonTests.Spending_gives_the_remaining_amount_the_used_part_and_the_state`<br>UI: `BudgetComparisonTests.Remaining_amount_and_percentage_follow_the_spending` |  |
| TC-BUD-015 | Passing in CI | API: `BudgetComparisonTests.A_category_budget_counts_its_category_and_the_overall_budget_counts_all`<br>UI: `BudgetComparisonTests.A_category_budget_counts_only_its_category` |  |
| TC-BUD-016 | Passing in CI | API: `BudgetComparisonTests.Other_currencies_are_not_included_and_are_listed`<br>UI: `BudgetComparisonTests.Other_currencies_are_listed_and_not_counted` |  |
| TC-BUD-017 | Passing in CI | API: `BudgetComparisonTests.A_month_without_an_overall_budget_shows_what_was_spent_and_the_category_budgets`<br>UI: `BudgetComparisonTests.A_month_without_a_budget_shows_the_spending_without_a_percentage` |  |
| TC-BUD-018 | Passing in CI | API: `BudgetComparisonTests.The_comparison_follows_every_change_of_an_expense` |  |
| TC-BUD-019 | Passing in CI | API: `BudgetComparisonTests.A_month_counts_its_local_days_and_has_its_own_budget`<br>UI: `BudgetComparisonTests.Each_month_has_its_expenses_and_its_budget` |  |
| TC-BUD-020 | Passing in CI | Unit: `BudgetRulesTests.The_used_part_is_cut_and_never_rounded_up`<br>UI: `BudgetComparisonTests.The_percentage_is_cut_and_not_rounded_up` |  |
| TC-BUD-021 | Passing in CI | Unit: `BudgetsApiTests.A_budget_is_read_from_the_answer`, `BudgetsApiTests.An_error_status_gives_a_message_and_no_budget`, `BudgetsApiTests.An_unreachable_server_gives_a_message`, `BudgetsApiTests.The_requests_name_the_month_and_the_category`<br>UI: `BudgetLoadingTests.A_budget_that_cannot_be_loaded_says_so_and_Try_again_shows_it`, `BudgetLoadingTests.When_the_next_month_cannot_be_loaded_its_name_and_no_figures_are_shown` | The unit tests use a fake HTTP handler; the UI tests answer 500 through `Page.RouteAsync`. |
| TC-BUD-022 | Passing in CI | Unit: `BudgetRulesTests.The_warning_is_decided_with_the_exact_amounts`<br>API: `BudgetComparisonTests.Spending_gives_the_remaining_amount_the_used_part_and_the_state` |  |
| TC-BUD-023 | Passing in CI | Unit: `BudgetRulesTests.The_warning_is_decided_with_the_exact_amounts` |  |
| TC-BUD-024 | Passing in CI | UI: `BudgetWarningTests.Each_state_has_its_text` |  |
| TC-BUD-025 | Passing in CI | API: `BudgetComparisonTests.Every_budget_has_its_own_state`<br>UI: `BudgetWarningTests.Every_budget_has_its_own_warning` |  |
| TC-BUD-026 | Passing in CI | API: `BudgetComparisonTests.A_warning_disappears_when_its_reason_is_gone` |  |
| TC-BUD-027 | Passing in CI | UI: `BudgetAccessibilityTests.The_budget_page_has_no_WCAG_2_1_AA_violations` | axe on every state of the page, including the open question and the load error. |
| TC-BUD-028 | Passing in CI | API: `BudgetComparisonTests.Spending_of_another_user_is_not_counted` |  |
| TC-BUD-029 | Passing in CI | Unit: `BudgetTimelineTests.A_change_of_past_months_asks_first_and_names_them`<br>API: `BudgetChangeTests.The_amount_that_is_already_valid_can_be_set_again`<br>UI: `BudgetChangeTests.The_amount_already_valid_is_saved_without_a_question` |  |
| TC-BUD-030 | Passing in CI | API: `BudgetChangeTests.Removing_a_budget_keeps_a_later_change`<br>UI: `BudgetChangeTests.Removing_a_budget_keeps_a_later_change` |  |
| TC-BUD-031 | Passing in CI | Unit: `MonthRulesTests.Only_a_month_from_2000_01_to_2100_12_is_accepted`<br>API: `BudgetValidationTests.A_missing_or_invalid_month_is_rejected`, `BudgetValidationTests.The_first_and_the_last_month_are_accepted` |  |
| TC-BUD-032 | Passing in CI | Unit: `MonthRulesTests.Previous_and_Next_stop_at_the_first_and_the_last_month`<br>UI: `BudgetLoadingTests.Previous_and_Next_stop_at_the_first_and_the_last_month` |  |
| TC-BUD-033 | Passing in CI | API: `BudgetComparisonTests.An_archived_category_with_a_budget_is_listed_and_marked`<br>UI: `BudgetComparisonTests.An_archived_category_with_a_budget_is_shown_and_marked` |  |
| TC-BUD-034 | Passing in CI | Unit: `BudgetRulesTests.A_large_used_part_has_a_comma_between_thousands`<br>UI: `BudgetComparisonTests.A_large_percentage_is_written_in_full` |  |
| TC-BUD-035 | Passing in CI | UI: `BudgetLoadingTests.A_slow_month_answer_moves_one_month_only`, `BudgetLoadingTests.A_late_answer_does_not_replace_the_month_the_user_went_back_to` | The answer is held back with `Page.RouteAsync`. |
| TC-BUD-036 | Passing in CI | API: `BudgetComparisonTests.A_category_budget_counts_its_category_and_the_overall_budget_counts_all`<br>UI: `BudgetComparisonTests.Only_categories_with_a_budget_or_expenses_are_listed` |  |
| TC-BUD-037 | Passing in CI | UI: `BudgetChangeTests.A_budget_is_set_from_the_month_shown` |  |
| TC-BUD-038 | Passing in CI | UI: `BudgetMonthTests.The_month_of_the_budget_is_in_the_address`, `BudgetMonthTests.An_address_with_a_month_that_is_not_valid_opens_the_current_one` |  |
| TC-BUD-039 | Passing in CI | UI: `BudgetMonthTests.Back_closes_the_question_about_past_months` |  |
| TC-BUD-040 | Passing in CI | UI: `BudgetMonthTests.A_save_that_fails_after_Back_names_its_month_and_empties_the_amount`, `BudgetMonthTests.A_removal_that_fails_after_Back_names_its_month` |  |
| TC-BUD-041 | Passing in CI | UI: `BudgetMonthTests.The_message_of_a_failed_save_does_not_follow_to_another_month` |  |

### Checks without a test case

Tests of cases found while the budget was built. They count in no column of the summary.

| Related to | What is checked | Automated tests |
|---|---|---|
| US-BUD-01 (API note) | An empty `categoryId`, also one of spaces only, means the overall budget in `PUT` and `DELETE` | API: `BudgetValidationTests.An_empty_category_is_the_overall_budget` |
| US-BUD-01/AC11, AC13 | A bad month and a bad category in one request are both reported | API: `BudgetValidationTests.A_bad_month_and_a_bad_category_are_both_reported` |
| US-BUD-01/AC10, AC12 | A save while the category is being deleted never fails the server | Integration: `BudgetConcurrencyTests.A_save_while_the_category_is_deleted_never_fails_the_server` |
| – | Deleting a user deletes their budgets | Integration: `BudgetStorageTests.Deleting_a_user_deletes_their_budgets` |

## Planned Expenses

### Acceptance criteria

| AC | Risks | Positive test cases | Negative test cases | Levels | Status |
|---|---|---|---|---|---|
| US-PLN-01/AC1 | R15 | TC-PLN-001 | TC-PLN-001 | API, UI, DB | Passing in CI |
| US-PLN-01/AC2 | R6 | TC-PLN-002 | TC-PLN-002 | API, UI | Passing in CI |
| US-PLN-01/AC3 | R6 | TC-PLN-002 | TC-PLN-002 | API, UI | Passing in CI |
| US-PLN-01/AC4 | R3 | TC-PLN-003 | TC-PLN-003 | Unit, API, UI | Passing in CI |
| US-PLN-01/AC5 | R6, R7, R15, R19, R20 | TC-PLN-001, TC-PLN-002, TC-PLN-004, TC-PLN-005, TC-PLN-006, TC-PLN-007 | TC-PLN-001, TC-PLN-002, TC-PLN-004, TC-PLN-005, TC-PLN-006, TC-PLN-007 | API, UI, DB | Passing in CI |
| US-PLN-01/AC6 | R13 | TC-PLN-008 | TC-PLN-008 | API, DB | Passing in CI |
| US-PLN-01/AC7 | R17 | TC-PLN-009 | TC-PLN-009 | API, UI | Passing in CI |
| US-PLN-01/AC8 | R2 | TC-PLN-010 | TC-PLN-010 | API, DB | Passing in CI |
| US-PLN-01/AC9 | R7 | TC-PLN-011, TC-PLN-012 | TC-PLN-011, TC-PLN-012 | Integration, API, UI, DB | Passing in CI |
| US-PLN-01/AC10 | R7 | TC-PLN-011 | TC-PLN-011 | API, UI | Passing in CI |
| US-PLN-01/AC11 | R20 | TC-PLN-006 | TC-PLN-006 | API, UI | Passing in CI |
| US-PLN-01/AC12 | R6 | TC-PLN-013 | TC-PLN-013 | Unit, API | Passing in CI |
| US-PLN-01/AC13 | R6 | TC-PLN-013 | TC-PLN-013 | Unit, API | Passing in CI |
| US-PLN-01/AC14 | R15 | TC-PLN-001 | TC-PLN-001 | API, UI, DB | Passing in CI |
| US-PLN-02/AC1 | R15, R20 | TC-PLN-014, TC-PLN-022 | TC-PLN-014, TC-PLN-022 | API, UI, DB | Passing in CI |
| US-PLN-02/AC2 | R15 | TC-PLN-014 | TC-PLN-014 | API, UI, DB | Passing in CI |
| US-PLN-02/AC3 | R15 | TC-PLN-015 | TC-PLN-015 | API, UI, DB | Passing in CI |
| US-PLN-02/AC4 | R15 | TC-PLN-016 | TC-PLN-016 | API, UI, DB | Passing in CI |
| US-PLN-02/AC5 | R15 | TC-PLN-016 | TC-PLN-016 | API, UI, DB | Passing in CI |
| US-PLN-02/AC6 | R15 | TC-PLN-016 | TC-PLN-016 | API, UI, DB | Passing in CI |
| US-PLN-02/AC7 | R15 | TC-PLN-016 | TC-PLN-016 | API, UI, DB | Passing in CI |
| US-PLN-02/AC8 | R14 | TC-PLN-017 | TC-PLN-017 | Integration, API | Passing in CI |
| US-PLN-02/AC9 | R14 | TC-PLN-017 | TC-PLN-017 | Integration, API | Passing in CI |
| US-PLN-02/AC10 | R15 | TC-PLN-018 | TC-PLN-018 | API, UI, DB | Passing in CI |
| US-PLN-02/AC11 | R15 | TC-PLN-019 | TC-PLN-019 | API | Passing in CI |
| US-PLN-02/AC12 | R17 | TC-PLN-020 | TC-PLN-020 | Integration, UI, DB | Passing in CI |
| US-PLN-02/AC13 | R20 | TC-PLN-021 | TC-PLN-021 | API, UI | Passing in CI |
| US-PLN-02/AC14 | R20 | TC-PLN-021 | TC-PLN-021 | API, UI | Passing in CI |
| US-PLN-02/AC15 | R20 | TC-PLN-022 | TC-PLN-022 | UI | Passing in CI |
| US-PLN-02/AC16 | R15 | TC-PLN-016 | TC-PLN-016 | API, UI, DB | Passing in CI |
| US-PLN-02/AC17 | R17 | TC-PLN-020 | TC-PLN-020 | Integration, UI, DB | Passing in CI |
| US-PLN-02/AC18 | R18 | TC-PLN-023 | TC-PLN-023 | API, UI | Passing in CI |
| US-PLN-02/AC19 | R15 | TC-PLN-024 | TC-PLN-024 | API, UI | Passing in CI |
| US-PLN-02/AC20 | R15 | TC-PLN-015 | TC-PLN-015 | API, UI, DB | Passing in CI |
| US-PLN-02/AC21 | R15 | TC-PLN-014 | TC-PLN-014 | API, UI, DB | Passing in CI |
| US-PLN-02/AC22 | R15 | TC-PLN-014, TC-PLN-015 | TC-PLN-014, TC-PLN-015 | API, UI, DB | Passing in CI |
| US-PLN-02/AC23 | R18 | TC-PLN-062 | TC-PLN-062 | UI | Passing in CI |
| US-PLN-02/AC24 | R14 | TC-PLN-064 | TC-PLN-064 | UI | Passing in CI |
| US-PLN-03/AC1 | R1 | TC-PLN-025 | TC-PLN-025 | Unit, UI | Passing in CI |
| US-PLN-03/AC2 | R1 | TC-PLN-026 | TC-PLN-026 | Unit, API, UI | Passing in CI |
| US-PLN-03/AC3 | R13 | TC-PLN-027 | TC-PLN-027 | Unit, API, UI | Passing in CI |
| US-PLN-03/AC4 | R13 | TC-PLN-027 | TC-PLN-027 | Unit, API, UI | Passing in CI |
| US-PLN-03/AC5 | R15 | TC-PLN-028 | TC-PLN-028 | API | Passing in CI |
| US-PLN-03/AC6 | R10 | TC-PLN-029, TC-PLN-030 | TC-PLN-029, TC-PLN-030 | Unit, API, UI | Passing in CI |
| US-PLN-03/AC7 | R10 | TC-PLN-029 | TC-PLN-029 | Unit, API, UI | Passing in CI |
| US-PLN-03/AC8 | R8 | TC-PLN-032 | TC-PLN-032 | Unit, UI | Passing in CI |
| US-PLN-03/AC9 | R8 | TC-PLN-032 | TC-PLN-032 | Unit, UI | Passing in CI |
| US-PLN-03/AC10 | R1 | TC-PLN-025 | TC-PLN-025 | Unit, UI | Passing in CI |
| US-PLN-03/AC11 | R10 | TC-PLN-030 | TC-PLN-030 | API, UI | Passing in CI |
| US-PLN-03/AC12 | R13 | TC-PLN-031 | TC-PLN-031 | API, UI | Passing in CI |
| US-PLN-03/AC13 | R3 | TC-PLN-033 | TC-PLN-033 | UI | Passing in CI |
| US-PLN-03/AC14 | R3 | TC-PLN-034 | TC-PLN-034 | UI | Passing in CI |
| US-PLN-03/AC15 | R8 | TC-PLN-035 | TC-PLN-035 | UI | Passing in CI |
| US-PLN-03/AC16 | R8 | TC-PLN-036 | TC-PLN-036 | API, UI | Passing in CI |
| US-PLN-03/AC17 | R12 | TC-PLN-037 | TC-PLN-037 | UI | Passing in CI |
| US-PLN-03/AC18 | R6 | TC-PLN-063 | TC-PLN-063 | UI | Passing in CI |
| US-PLN-04/AC1 | R14 | TC-PLN-038 | TC-PLN-038 | API, UI, DB | Passing in CI |
| US-PLN-04/AC2 | R14 | TC-PLN-040 | TC-PLN-040 | API, UI | Passing in CI |
| US-PLN-04/AC3 | R14 | TC-PLN-038 | TC-PLN-038 | API, UI, DB | Passing in CI |
| US-PLN-04/AC4 | R14 | TC-PLN-039 | TC-PLN-039 | Unit, API | Passing in CI |
| US-PLN-04/AC5 | R14 | TC-PLN-039 | TC-PLN-039 | Unit, API | Passing in CI |
| US-PLN-04/AC6 | R14 | TC-PLN-038 | TC-PLN-038 | API, UI, DB | Passing in CI |
| US-PLN-04/AC7 | R14 | TC-PLN-041 | TC-PLN-041 | API, UI | Passing in CI |
| US-PLN-04/AC8 | R14 | TC-PLN-042 | TC-PLN-042 | API, UI | Passing in CI |
| US-PLN-04/AC9 | R14 | TC-PLN-043 | TC-PLN-043 | API, UI | Passing in CI |
| US-PLN-04/AC10 | R14 | TC-PLN-044 | TC-PLN-044 | Integration, UI | Passing in CI |
| US-PLN-04/AC11 | R14 | TC-PLN-044 | TC-PLN-044 | Integration, UI | Passing in CI |
| US-PLN-04/AC12 | R14 | TC-PLN-044 | TC-PLN-044 | Integration, UI | Passing in CI |
| US-PLN-04/AC13 | R14 | TC-PLN-045 | TC-PLN-045 | Integration, UI, DB | Passing in CI |
| US-PLN-04/AC14 | R14 | TC-PLN-040 | TC-PLN-040 | API, UI | Passing in CI |
| US-PLN-04/AC15 | R2 | TC-PLN-046 | TC-PLN-046 | API | Passing in CI |
| US-PLN-04/AC16 | R6 | TC-PLN-047 | TC-PLN-047 | API, UI | Passing in CI |
| US-PLN-04/AC17 | R14 | TC-PLN-041 | TC-PLN-041 | API, UI | Passing in CI |
| US-PLN-04/AC18 | R7 | TC-PLN-048 | TC-PLN-048 | API, UI | Passing in CI |
| US-PLN-04/AC19 | R18 | TC-PLN-061 | TC-PLN-061 | Unit, UI | Passing in CI |
| US-PLN-04/AC20 | R14, R18 | TC-PLN-038, TC-PLN-061 | TC-PLN-038, TC-PLN-061 | Unit, API, UI, DB | Passing in CI |
| US-PLN-04/AC21 | R14 | TC-PLN-065 | TC-PLN-065 | UI | Passing in CI |
| US-PLN-04/AC22 | R14 | TC-PLN-066 | TC-PLN-066 | UI | Passing in CI |
| US-PLN-04/AC23 | R18 | TC-PLN-068 | TC-PLN-068 | Unit, API, UI | Passing in CI |
| US-PLN-05/AC1 | R14 | TC-PLN-049 | TC-PLN-049 | Integration, API, DB | Passing in CI |
| US-PLN-05/AC2 | R14 | TC-PLN-049, TC-PLN-051 | TC-PLN-049, TC-PLN-051 | Integration, API, UI, DB | Passing in CI |
| US-PLN-05/AC3 | R14 | TC-PLN-049, TC-PLN-050, TC-PLN-051 | TC-PLN-049, TC-PLN-050, TC-PLN-051 | Integration, API, UI, DB | Passing in CI |
| US-PLN-05/AC4 | R14 | TC-PLN-049, TC-PLN-053 | TC-PLN-049, TC-PLN-053 | Integration, API, UI, DB | Passing in CI |
| US-PLN-05/AC5 | R14 | TC-PLN-049, TC-PLN-053 | TC-PLN-049, TC-PLN-053 | Integration, API, UI, DB | Passing in CI |
| US-PLN-05/AC6 | R14 | TC-PLN-049, TC-PLN-050 | TC-PLN-049, TC-PLN-050 | Integration, API, UI, DB | Passing in CI |
| US-PLN-05/AC7 | R14 | TC-PLN-049, TC-PLN-053 | TC-PLN-049, TC-PLN-053 | Integration, API, UI, DB | Passing in CI |
| US-PLN-05/AC8 | R2, R14 | TC-PLN-049, TC-PLN-053, TC-PLN-054 | TC-PLN-049, TC-PLN-053, TC-PLN-054 | Integration, API, UI, DB | Passing in CI |
| US-PLN-05/AC9 | R14 | TC-PLN-049, TC-PLN-050 | TC-PLN-049, TC-PLN-050 | Integration, API, UI, DB | Passing in CI |
| US-PLN-05/AC10 | R3 | TC-PLN-052 | TC-PLN-052 | Integration | Passing in CI |
| US-PLN-05/AC11 | R18 | TC-PLN-055 | TC-PLN-055 | API, UI, DB | Passing in CI |
| US-PLN-05/AC12 | R18 | TC-PLN-056 | TC-PLN-056 | API, UI | Passing in CI |
| US-PLN-05/AC13 | R7 | TC-PLN-057 | TC-PLN-057 | API, UI | Passing in CI |
| US-PLN-05/AC14 | R3 | TC-PLN-052 | TC-PLN-052 | Integration | Passing in CI |
| US-PLN-05/AC15 | R14 | TC-PLN-053 | TC-PLN-053 | UI | Passing in CI |
| US-PLN-05/AC16 | R6 | TC-PLN-058 | TC-PLN-058 | API, UI | Passing in CI |
| US-PLN-05/AC17 | R6 | TC-PLN-058 | TC-PLN-058 | API, UI | Passing in CI |
| US-PLN-05/AC18 | R15 | TC-PLN-059 | TC-PLN-059 | API, UI, DB | Passing in CI |
| US-PLN-05/AC19 | R18 | TC-PLN-067 | TC-PLN-067 | Unit, API, UI | Passing in CI |

### Automated tests per test case

| Test case | Status | Automated tests | Note |
|---|---|---|---|
| TC-PLN-001 | Passing in CI | Integration: `PlannedExpenseStorageTests.All_fields_are_stored_exactly`<br>API: `AddPlannedTests.A_planned_item_is_saved_in_the_month_shown_and_only_there`<br>UI: `PlannedAddTests.An_item_is_added_to_the_month_shown_and_the_page_stays_there` |  |
| TC-PLN-002 | Passing in CI | Unit: `PlannedItemRulesTests.The_description_is_required_and_at_most_100_characters`, `PlannedItemRulesTests.No_date_is_allowed`<br>API: `AddPlannedTests.Required_and_optional_fields`<br>UI: `PlannedAddTests.An_empty_form_names_what_is_missing` |  |
| TC-PLN-003 | Passing in CI | Unit: `PlannedItemRulesTests.The_expected_date_is_in_the_planned_month`<br>API: `AddPlannedTests.The_first_and_the_last_month_and_the_dates_of_the_month_are_accepted`<br>UI: `PlannedAddTests.A_date_outside_the_planned_month_is_refused` |  |
| TC-PLN-004 | Passing in CI | API: `AddPlannedTests.The_amount_follows_the_rules_of_an_expense`<br>UI: `PlannedAddTests.An_amount_with_a_decimal_comma_or_point_is_saved_exactly`, `PlannedAddTests.A_rejected_amount_is_explained` |  |
| TC-PLN-005 | Passing in CI | Unit: `PlannedItemRulesTests.The_description_is_required_and_at_most_100_characters`<br>API: `AddPlannedTests.Maximum_lengths` |  |
| TC-PLN-006 | Passing in CI | Unit: `PlannedItemRulesTests.Account_and_card_follow_the_payment_method`<br>Integration: `PlannedExpenseStorageTests.Database_rejects_a_card_without_an_account`<br>API: `AddPlannedTests.Payment_method_account_and_card`<br>UI: `PlannedAddTests.Account_and_card_need_a_payment_method` |  |
| TC-PLN-007 | Passing in CI | API: `AddPlannedTests.A_new_item_cannot_use_an_archived_category_account_or_card`<br>UI: `PlannedAddTests.Archived_values_are_not_offered_for_a_new_item` |  |
| TC-PLN-008 | Passing in CI | API: `AddPlannedTests.Items_in_different_currencies_and_from_different_accounts` |  |
| TC-PLN-009 | Passing in CI | UI: `PlannedAddTests.A_double_click_on_Save_plans_one_item` | The API check (one item) is a step inside the UI test |
| TC-PLN-010 | Passing in CI | API: `AddPlannedTests.Items_of_another_user` |  |
| TC-PLN-011 | Passing in CI | Integration: `PlannedExpenseStorageTests.What_only_the_plan_uses_cannot_be_deleted`, `PlannedExpenseStorageTests.The_message_about_expenses_comes_first`, `PlannedExpenseStorageTests.What_the_plan_no_longer_uses_can_be_deleted`<br>API: `AddPlannedTests.A_category_account_or_card_used_by_the_plan_cannot_be_deleted`<br>UI: `PlannedChangeTests.A_category_used_by_the_plan_cannot_be_deleted` |  |
| TC-PLN-012 | Passing in CI | Integration: `PlannedExpenseRuleTests.Deleting_what_an_item_starts_to_use` |  |
| TC-PLN-013 | Passing in CI | Unit: `MonthRulesTests.Only_a_month_from_2000_01_to_2100_12_is_accepted`, `PlannedItemRulesTests.A_value_that_is_not_a_date_is_not_valid`<br>API: `AddPlannedTests.A_month_that_is_not_valid`, `AddPlannedTests.A_date_that_is_not_valid`, `AddPlannedTests.The_first_and_the_last_month_and_the_dates_of_the_month_are_accepted` |  |
| TC-PLN-014 | Passing in CI | API: `PayPlannedTests.Paying_makes_one_linked_expense`<br>UI: `PlannedPayTests.Paying_makes_one_linked_expense`, `PlannedPayTests.After_paying_an_item_of_another_month_its_plan_opens` |  |
| TC-PLN-015 | Passing in CI | API: `PayPlannedTests.A_payment_that_is_not_finished_changes_nothing`<br>UI: `PlannedPayTests.Cancel_pays_nothing_and_returns_to_the_plan`, `PlannedPayTests.A_date_in_the_future_is_refused_and_the_form_stays_open` |  |
| TC-PLN-016 | Passing in CI | Unit: `PlanOperationRulesTests.Pay`, `PlanOperationRulesTests.Skip`, `PlanOperationRulesTests.Undo_skip`<br>Integration: `PlannedExpenseStorageTests.Database_rejects_a_state_that_does_not_match_the_expense`<br>API: `PayPlannedTests.State_transitions`<br>UI: `PlannedActionTests.Skip_and_Undo_skip_follow_the_state_of_the_item`, `PlannedPayTests.The_pay_address_of_an_item_that_cannot_be_paid_says_why` |  |
| TC-PLN-017 | Passing in CI | Integration: `PlannedExpenseRuleTests.Paying_an_item_of_another_month`<br>API: `PayPlannedTests.Paying_an_item_of_another_month_makes_an_expense_of_today` |  |
| TC-PLN-018 | Passing in CI | API: `PayPlannedTests.Deleting_the_expense_returns_the_item_to_planned`<br>UI: `PlannedPayTests.Deleting_the_expense_of_an_item_asks_and_returns_it_to_planned`, `PlannedPayTests.Deleting_an_expense_without_a_plan_asks_the_usual_question` |  |
| TC-PLN-019 | Passing in CI | API: `PayPlannedTests.A_change_of_the_expense_keeps_the_link` |  |
| TC-PLN-020 | Passing in CI | Integration: `PlannedExpenseRuleTests.An_item_is_paid_once_and_never_skipped_with_an_expense`, `PlannedExpenseStorageTests.One_expense_cannot_pay_two_items`, `PlannedExpenseStorageTests.Database_rejects_a_state_that_does_not_match_the_expense`<br>UI: `PlannedPayTests.Paying_in_two_tabs_makes_one_expense` |  |
| TC-PLN-021 | Passing in CI | API: `PayPlannedTests.Paying_with_an_archived_category_account_or_card`<br>UI: `PlannedPayTests.An_archived_value_is_left_empty_with_a_message`, `PlannedPayTests.Choosing_another_account_removes_the_message` |  |
| TC-PLN-022 | Passing in CI | UI: `PlannedPayTests.The_pay_form_takes_the_payment_method_of_the_item_or_Card` |  |
| TC-PLN-023 | Passing in CI | API: `PayPlannedTests.A_deleted_item_cannot_be_paid_or_skipped`<br>Unit: `PlannedApiTests.An_action_on_a_deleted_item_says_that_it_no_longer_exists`<br>UI: `PlannedActionTests.Skipping_an_item_that_was_deleted_says_so_and_removes_it`, `PlannedPayTests.Paying_an_item_that_was_deleted_says_so_and_links_to_the_plan`, `PlannedPayTests.The_pay_address_of_an_item_that_is_not_there_says_so` |  |
| TC-PLN-024 | Passing in CI | API: `PayPlannedTests.Paying_makes_one_linked_expense`, `PayPlannedTests.An_expense_without_a_plan_has_no_planned_item`<br>UI: `PlannedPayTests.The_expense_shows_the_planned_item_it_paid` |  |
| TC-PLN-025 | Passing in CI | Unit: `PlanSumsTests.The_difference_is_paid_minus_planned_with_a_sign`, `PlanSumsTests.There_is_no_difference_without_a_payment_or_between_currencies`<br>UI: `PlannedOverviewTests.A_paid_item_shows_what_was_paid_and_the_difference` |  |
| TC-PLN-026 | Passing in CI | Unit: `PlanSumsTests.Still_to_pay_is_the_sum_of_the_planned_items_and_not_planned_minus_paid`<br>API: `PlanOverviewTests.Planned_paid_and_still_to_pay`<br>UI: `PlannedOverviewTests.The_sums_follow_the_states_of_the_items` |  |
| TC-PLN-027 | Passing in CI | Unit: `PlanSumsTests.Sums_are_per_currency_and_the_paid_amount_is_in_the_currency_of_the_expense`<br>API: `PlanOverviewTests.Sums_are_per_currency`<br>UI: `PlannedOverviewTests.Sums_are_per_currency` |  |
| TC-PLN-028 | Passing in CI | API: `PlanOverviewTests.Planned_money_is_not_counted_as_spent` |  |
| TC-PLN-029 | Passing in CI | Unit: `PlanBudgetCheckTests.The_plan_is_compared_with_the_overall_budget`, `PlanBudgetCheckTests.Planned_and_paid_items_count_with_their_planned_amount`<br>API: `PlanOverviewTests.A_warning_when_the_plan_is_over_the_budget`, `PlanOverviewTests.Paid_items_count_with_the_planned_amount_and_no_budget_means_no_warning`<br>UI: `PlannedOverviewTests.A_plan_over_the_budget_is_warned_about` |  |
| TC-PLN-030 | Passing in CI | Unit: `PlanBudgetCheckTests.Each_budget_is_checked_on_its_own`<br>API: `PlanOverviewTests.Each_budget_is_compared_on_its_own`<br>UI: `PlannedOverviewTests.Each_budget_is_compared_on_its_own` |  |
| TC-PLN-031 | Passing in CI | Unit: `PlanBudgetCheckTests.Other_currencies_are_not_compared_with_the_overall_budget`<br>API: `PlanOverviewTests.Other_currencies_are_not_compared_with_the_budget`<br>UI: `PlannedOverviewTests.Other_currencies_are_not_compared_with_the_budget` |  |
| TC-PLN-032 | Passing in CI | Unit: `PlannedApiTests.A_plan_is_read_from_the_answer`, `PlannedApiTests.An_error_status_gives_a_message_and_no_plan`, `PlannedApiTests.An_unreachable_server_gives_a_message`<br>UI: `PlannedMonthTests.A_plan_that_cannot_be_loaded_says_so_and_Try_again_shows_it`, `PlannedMonthTests.A_plan_without_its_names_is_not_shown` |  |
| TC-PLN-033 | Passing in CI | UI: `PlannedTimeZoneTests.The_page_opens_the_current_month_and_moves_by_one` |  |
| TC-PLN-034 | Passing in CI | UI: `PlannedMonthTests.Previous_and_Next_stop_at_the_first_and_the_last_month` |  |
| TC-PLN-035 | Passing in CI | UI: `PlannedMonthTests.A_slow_month_answer_moves_one_month_only` |  |
| TC-PLN-036 | Passing in CI | API: `PlanOverviewTests.Order_of_the_items`<br>UI: `PlannedOverviewTests.Items_are_ordered_by_date_and_then_as_added` |  |
| TC-PLN-037 | Passing in CI | UI: `PlannedActionTests.The_state_of_an_item_is_written_as_text` |  |
| TC-PLN-038 | Passing in CI | API: `CopyPlannedTests.Only_the_chosen_items_are_copied_as_they_were_planned`<br>UI: `PlannedCopyTests.Only_the_chosen_items_are_copied_as_they_were_planned` |  |
| TC-PLN-039 | Passing in CI | Unit: `CopyDateRulesTests.The_date_moves_by_one_month`<br>API: `CopyPlannedTests.The_expected_date_moves_by_one_month` |  |
| TC-PLN-040 | Passing in CI | Unit: `CopySelectionTests.Nothing_is_chosen_until_the_user_chooses`<br>API: `CopyPlannedTests.Without_a_chosen_item_nothing_is_copied`<br>UI: `PlannedCopyTests.Nothing_is_chosen_in_advance` |  |
| TC-PLN-041 | Passing in CI | API: `CopyPlannedTests.A_month_that_has_a_plan_is_not_changed`<br>UI: `PlannedCopyTests.A_month_that_has_a_plan_is_not_changed` |  |
| TC-PLN-042 | Passing in CI | API: `CopyPlannedTests.Delete_all_and_copy_replaces_the_plan`<br>UI: `PlannedCopyTests.Delete_all_and_copy_replaces_the_plan_of_the_month`, `PlannedCopyTests.Replacing_one_item_asks_in_the_singular`, `PlannedCopyTests.A_next_month_emptied_in_the_meantime_is_copied_to_without_a_question` |  |
| TC-PLN-043 | Passing in CI | API: `CopyPlannedTests.A_replacement_that_fails_keeps_the_old_plan`<br>UI: `PlannedCopyTests.Cancel_at_the_second_question_keeps_the_old_plan`, `PlannedCopyTests.When_the_next_month_cannot_be_read_nothing_is_asked_or_replaced` |  |
| TC-PLN-044 | Passing in CI | Unit: `PlanOperationRulesTests.Which_month_can_be_copied_into`<br>Integration: `PlannedExpenseRuleTests.Which_month_can_be_copied_into`, `PlannedExpenseRuleTests.The_plan_says_what_the_next_month_is`<br>UI: `PlannedCopyTests.A_past_target_gets_no_copy_and_the_current_month_no_replacement`, `PlannedCopyTests.The_current_month_without_a_plan_takes_a_copy` |  |
| TC-PLN-045 | Passing in CI | Integration: `PlannedExpenseRuleTests.Two_copies_at_the_same_moment_copy_once`, `PlannedExpenseRuleTests.A_copy_and_a_new_item_at_the_same_moment`<br>UI: `PlannedCopyTests.A_double_click_on_Copy_copies_once` |  |
| TC-PLN-046 | Passing in CI | API: `CopyPlannedTests.Items_that_cannot_be_copied` |  |
| TC-PLN-047 | Passing in CI | API: `CopyPlannedTests.The_last_month_has_no_month_to_copy_to`<br>UI: `PlannedCopyTests.Copy_is_not_offered_without_items_or_after_the_last_month` |  |
| TC-PLN-048 | Passing in CI | API: `CopyPlannedTests.An_item_with_archived_records_is_copied_and_marked`<br>UI: `PlannedCopyTests.An_item_with_archived_records_is_copied_and_marked` |  |
| TC-PLN-049 | Passing in CI | Unit: `PlanOperationRulesTests.Items_can_be_added_only_to_an_open_month`, `PlanOperationRulesTests.In_a_past_month_only_the_note_can_be_changed`, `PlanOperationRulesTests.One_item_can_be_deleted_in_an_open_month`, `PlanOperationRulesTests.All_items_can_be_deleted_only_in_a_future_month`<br>Integration: `PlannedExpenseRuleTests.The_operation_table`<br>API: `ChangePlannedTests.One_cell_for_each_answer_of_the_operation_table` | The API test checks the refusals; the successful cells are also run by the other API tests. |
| TC-PLN-050 | Passing in CI | UI: `PlannedActionTests.The_page_offers_only_what_the_month_allows` |  |
| TC-PLN-051 | Passing in CI | API: `ChangePlannedTests.In_a_past_month_only_the_note_can_be_changed`<br>UI: `PlannedChangeTests.In_a_past_month_only_the_note_can_be_changed` |  |
| TC-PLN-052 | Passing in CI | Unit: `MonthKindTests.The_month_is_compared_with_the_local_month_of_the_clock`<br>Integration: `PlannedExpenseRuleTests.The_month_closes_at_local_midnight` |  |
| TC-PLN-053 | Passing in CI | UI: `PlannedActionTests.Each_delete_asks_first_and_Cancel_changes_nothing`, `PlannedActionTests.Delete_all_of_one_item_asks_in_the_singular`, `PlannedActionTests.A_planned_item_of_the_current_month_is_deleted_after_the_question` |  |
| TC-PLN-054 | Passing in CI | API: `ChangePlannedTests.Delete_all_touches_one_month_of_one_user` |  |
| TC-PLN-055 | Passing in CI | Integration: `PlannedExpenseStorageTests.Version_changes_with_every_save`<br>API: `ChangePlannedTests.A_change_with_an_old_version_is_rejected`<br>UI: `PlannedChangeTests.The_second_save_from_two_tabs_is_rejected` |  |
| TC-PLN-056 | Passing in CI | Unit: `PlannedApiTests.A_deleted_item_is_not_an_error_of_the_server`<br>API: `ChangePlannedTests.Changing_or_deleting_a_deleted_item`<br>UI: `PlannedChangeTests.Saving_an_item_that_was_deleted_says_so_and_shows_the_plan`, `PlannedActionTests.Deleting_an_item_that_was_deleted_says_so_and_refreshes_the_plan` |  |
| TC-PLN-057 | Passing in CI | API: `ChangePlannedTests.An_archived_record_stays_on_the_item_but_another_one_cannot_be_chosen`<br>UI: `PlannedChangeTests.Archived_values_stay_on_the_item_when_it_is_changed` |  |
| TC-PLN-058 | Passing in CI | API: `ChangePlannedTests.A_change_follows_the_rules_of_a_new_item`<br>UI: `PlannedChangeTests.A_refused_change_keeps_the_old_values` |  |
| TC-PLN-059 | Passing in CI | API: `ChangePlannedTests.A_change_of_a_paid_item_does_not_change_its_expense`<br>UI: `PlannedChangeTests.A_change_of_a_paid_item_does_not_change_its_expense` |  |
| TC-PLN-060 | Passing in CI | UI: `PlannedAccessibilityTests.The_plan_pages_have_no_WCAG_2_1_AA_violations` |  |
| TC-PLN-061 | Passing in CI | Unit: `PlannedApiTests.A_copy_of_an_item_that_is_gone_says_that_the_item_is_not_valid`, `CopySelectionTests.An_item_that_is_gone_is_no_longer_chosen`<br>UI: `PlannedCopyTests.A_chosen_item_that_was_deleted_stops_the_copy`, `PlannedCopyTests.When_no_chosen_item_is_left_Copy_is_disabled`, `PlannedCopyTests.A_replacement_with_a_deleted_item_deletes_nothing` |  |
| TC-PLN-062 | Passing in CI | Unit: `PlannedApiTests.A_refused_action_gives_the_message_of_the_answer`<br>UI: `PlannedActionTests.An_action_on_an_out_of_date_list_is_refused_and_explained`, `PlannedActionTests.A_refused_Delete_all_is_explained` |  |
| TC-PLN-063 | Passing in CI | UI: `PlannedMonthTests.The_month_of_the_plan_is_in_the_address`, `PlannedMonthTests.An_address_with_a_month_that_is_not_valid_opens_the_current_one` |  |
| TC-PLN-064 | Passing in CI | UI: `PlannedActionTests.An_action_that_fails_after_Back_names_its_month` |  |
| TC-PLN-065 | Passing in CI | UI: `PlannedCopyTests.A_copy_that_fails_after_Back_says_that_nothing_was_copied` |  |
| TC-PLN-066 | Passing in CI | UI: `PlannedCopyTests.A_copy_that_succeeds_after_Next_appears_in_the_open_month`, `PlannedCopyTests.A_copy_that_succeeds_changes_nothing_in_a_third_month` |  |
| TC-PLN-067 | Passing in CI | Unit: `PlanOperationRulesTests.Only_items_from_the_question_are_deleted_together`<br>API: `ChangePlannedTests.Delete_all_deletes_nothing_when_an_item_was_added_in_the_meantime`<br>UI: `PlannedActionTests.Delete_all_deletes_nothing_when_an_item_was_added_while_the_question_was_open` |  |
| TC-PLN-068 | Passing in CI | Unit: `PlanOperationRulesTests.Only_items_from_the_question_are_deleted_together`<br>API: `CopyPlannedTests.A_replacement_changes_nothing_when_an_item_was_added_in_the_meantime`<br>UI: `PlannedCopyTests.A_replacement_changes_nothing_when_an_item_was_added_while_the_question_was_open` |  |

### Checks without a test case

Tests of cases found while the planned expenses were built. They count in no column of the summary.

| Related to | What is checked | Automated tests |
|---|---|---|
| US-CAT-04, US-ACC-05 | An expense added while its category or account is deleted never fails the server | Integration: `ExpenseConcurrencyTests.A_new_expense_and_the_delete_of_what_it_uses_never_give_a_server_error` |
| US-REP-01, US-REP-02 | An expense and then its category or account, deleted while a report is read, never fail the server | Integration: `ReportConcurrencyTests.What_an_expense_uses_cannot_be_deleted_in_the_middle_of_a_report` |
| – | Deleting a user deletes their plan | Integration: `PlannedExpenseStorageTests.Deleting_a_user_deletes_their_plan` |
| – | The database refuses to delete what the plan uses | Integration: `PlannedExpenseStorageTests.Database_refuses_to_delete_what_the_plan_uses` |
| – (test plan) | The Test environment refuses a database without `E2E` in its name | Integration: `TestEndpointsTests.The_Test_environment_refuses_a_database_without_E2E_in_its_name` |
| US-PLN-02, US-PLN-05 | One item is read with the kind of its month, for the pages that change or pay it | Integration: `PlannedExpenseRuleTests.One_item_is_read_with_the_kind_of_its_month` |
| US-PLN-02, US-PLN-05 | The plan and one item are read while an expense or a card they use is deleted (R18): the answer shows the state before the delete or after it, never a server error | Integration: `PlannedExpenseRuleTests.Reading_the_plan_while_an_expense_of_it_is_deleted`, `PlannedExpenseRuleTests.An_expense_cannot_be_deleted_in_the_middle_of_a_read`, `PlannedExpenseRuleTests.A_card_cannot_be_deleted_in_the_middle_of_a_read` |
| – | On a phone screen (390×844) every link of the menu and Sign out are on the screen | UI: `NavigationTests.The_whole_menu_fits_a_phone_screen` |
| – | On a wide screen, pages with lists use up to 1200 px, the chart of the reports keeps its own size, and pages with a form stay narrow | UI: `WideScreenTests.Pages_with_lists_are_wide_and_the_chart_of_the_reports_keeps_its_size`, `WideScreenTests.Pages_with_a_form_are_narrow`, `WideScreenTests.Sign_in_and_registration_are_narrow` |
| – | On a phone screen (390×844) the expense list, its open filters and the budget are not wider than the screen with the longest names and amounts, and the amount, the status and Remove are seen without scrolling sideways (R12) | UI: `AccessibilityTests.The_expense_list_fits_the_width_of_a_phone`, `BudgetAccessibilityTests.The_budget_page_fits_the_width_of_a_phone`, `GroupAccessibilityTests.The_group_pages_and_the_expense_list_fit_the_width_of_a_phone` |
| – | Accounts, categories, reports, groups, the links of an expense, the forms of expenses and of the plan, and "Not Found" (with the header and its own title) fit a phone screen (390×844) with the longest names, and axe finds nothing there (R12) | UI: `PhoneScreenTests` (all tests) |
| – | Sign-in and registration pass the automatic accessibility check, with and without errors, on a wide screen and on a phone (R12) | UI: `AuthAccessibilityTests.Sign_in_and_registration_have_no_WCAG_2_1_AA_violations_and_fit_the_screen` |
| – | A user can sign in with the keyboard only (R12) | UI: `AuthAccessibilityTests.A_user_can_sign_in_with_the_keyboard_only` |
| – | The focus is on the title of an expense, an account and a category when its page opens. Checked on the category page only, because the code is the same on all three: the focus goes to the title after "Try again" too, and reading the data again after a change does not move it (R12) | UI: `DetailsPageFocusTests` (all tests) |
| – | The focus is not lost after an action on the pages of a category, an account, a card and an expense, in the expense list, on the budget and group pages, in the forms, in the copy of a plan, and when signing in or registering is refused or signing out fails; it is not taken from a field the user is in (R12) | UI: `CategoryFocusTests`, `AccountFocusTests`, `ExpenseFocusTests`, `BudgetFocusTests`, `GroupFocusTests`, `PlannedFormFocusTests`, `PlannedCopyFocusTests`, `AuthFocusTests` (all tests), `DetailsPageFocusTests.Reading_the_data_again_does_not_move_the_focus_to_the_title` |
| – | The data of a page or a form cannot be loaded: the focus stays on "Try again" when it fails again and goes to the title when it works, on every page that has it; it goes to "Try again" when the place that was used went away with the data (sorting, filters, pages, search, and an action after which the data cannot be read); it is not taken from a link the user is on (R12) | UI: `LoadErrorFocusTests` (all tests) |
| – | An address of an expense, an account, a category, a group or a planned item that does not exist: the message is the title of the page and has the focus (R12) | UI: `NotFoundFocusTests` (all tests) |
| – | When Previous or Next becomes disabled on Reports, Budget and Planned, the focus goes to the other button (R12, the rule of US-DSH-01/AC21); it is not taken back when the user has left the button while the answer was on its way, also on the dashboard | UI: `ReportPeriodTests.The_focus_stays_on_Next_or_moves_to_Previous_in_the_period_of_today`, `ReportPeriodTests.The_focus_moves_to_Next_on_the_first_day_there_is`, `ReportPeriodTests.The_focus_is_not_taken_from_the_date_typed_while_the_report_loads`, `ReportPeriodTests.The_focus_is_not_taken_from_the_date_field_while_the_report_loads`, `BudgetMonthTests.The_focus_stays_on_the_button_of_the_month_or_moves_to_the_other_one`, `PlannedMonthTests.The_focus_stays_on_the_button_of_the_month_or_moves_to_the_other_one`, `The_focus_is_not_taken_from_a_link_while_the_last_month_loads` in `BudgetMonthTests`, `PlannedMonthTests` and `DashboardMonthTests` |
| – | An answer that cannot be read (an encoding that does not exist) is a failure with a message, not a page that loads forever: the account list, the API status, who is signed in; and a group that was saved is still reported as saved | Unit: `AuthApiTests.Broken_answer_for_the_current_user_means_nobody_is_signed_in`, `GroupsApiTests.A_save_whose_answer_has_an_unknown_encoding_is_still_a_success`<br>UI: `AccountListTests.A_list_that_cannot_be_read_says_so_and_Try_again_shows_it`, `LoginPageTests.An_API_status_that_cannot_be_read_is_shown_as_unavailable` |
| US-PLN-01, US-PLN-05 | A partly typed expected date is refused with a message, also when a part of a saved date is deleted (R6) | UI: `PlannedAddTests.A_half_typed_date_is_not_saved_as_no_date`, `PlannedChangeTests.A_date_with_a_deleted_part_is_not_saved_as_no_date` |
| US-PLN-05 | Adding to a past month by typing its address is refused with "This month is closed." | UI: `PlannedAddTests.Adding_to_a_past_month_by_its_address_is_refused` |
| US-PLN-05 | Reload after a conflict, when the item was deleted in the meantime: the plan is shown with the message | UI: `PlannedChangeTests.Reload_of_an_item_that_was_deleted_says_so_and_shows_the_plan` |
| US-PLN-02 | A double click on an action of the list sends one request (R17) | UI: `PlannedActionTests.A_double_click_on_Skip_sends_one_request` |
| US-PLN-02, US-PLN-03, US-PLN-04, US-PLN-05 | The focus is not lost: after an action of the list, after Cancel of the copy, and on the page that opens (R12) | UI: `PlannedActionTests.The_focus_stays_in_the_plan_after_an_action`, `PlannedActionTests.The_focus_goes_to_the_title_after_Delete_all_and_back_to_Copy_after_Cancel`, `PlannedActionTests.The_focus_is_on_the_title_of_the_page_that_opens` |
| US-PLN-03, US-PLN-04 | The plan and the copy fit the width of a phone (R12) | UI: `PlannedAccessibilityTests.The_plan_and_the_copy_fit_the_width_of_a_phone` |
| US-PLN-05 | Delete all asks the API for the month on the screen | Unit: `PlannedApiTests.Delete_all_asks_for_the_month_on_the_screen` |
| US-PLN-01, US-PLN-05 | A form of an item that cannot load its lists says so, and Try again shows it | UI: `PlannedAddTests.A_form_that_cannot_be_loaded_says_so_and_Try_again_shows_it` |

## Groups

### Acceptance criteria

| AC | Risks | Positive test cases | Negative test cases | Levels | Status |
|---|---|---|---|---|---|
| US-GRP-01/AC1 | R6 | TC-GRP-001 | TC-GRP-001 | API, UI, DB | Passing in CI |
| US-GRP-01/AC2 | R6 | TC-GRP-001 | TC-GRP-001 | API, UI, DB | Passing in CI |
| US-GRP-01/AC3 | R6 | TC-GRP-002 | TC-GRP-002 | Unit, API, UI | Passing in CI |
| US-GRP-01/AC4 | R6 | TC-GRP-003 | TC-GRP-003 | API, UI, DB | Passing in CI |
| US-GRP-01/AC5 | R6 | TC-GRP-004 | TC-GRP-004 | Unit, API, UI | Passing in CI |
| US-GRP-01/AC6 | R7 | TC-GRP-006 | TC-GRP-006 | API, UI, DB | Passing in CI |
| US-GRP-01/AC7 | R2 | TC-GRP-007 | TC-GRP-007 | API, DB | Passing in CI |
| US-GRP-01/AC8 | R17 | TC-GRP-008 | TC-GRP-008 | Integration, UI | Passing in CI |
| US-GRP-01/AC9 | R6 | TC-GRP-002 | TC-GRP-002 | Unit, API, UI | Passing in CI |
| US-GRP-01/AC10 | R6 | TC-GRP-004 | TC-GRP-004 | Unit, API, UI | Passing in CI |
| US-GRP-01/AC11 | R6 | TC-GRP-004 | TC-GRP-004 | Unit, API, UI | Passing in CI |
| US-GRP-01/AC12 | R15 | TC-GRP-005 | TC-GRP-005 | API, UI, DB | Passing in CI |
| US-GRP-01/AC13 | R8 | TC-GRP-009 | TC-GRP-009 | API, UI | Passing in CI |
| US-GRP-01/AC14 | R8 | TC-GRP-010 | TC-GRP-010 | Unit, UI | Passing in CI |
| US-GRP-01/AC15 | R8 | TC-GRP-010 | TC-GRP-010 | Unit, UI | Passing in CI |
| US-GRP-01/AC16 | R7 | TC-GRP-006 | TC-GRP-006 | API, UI, DB | Passing in CI |
| US-GRP-01/AC17 | R18 | TC-GRP-011 | TC-GRP-011 | API, UI | Passing in CI |
| US-GRP-01/AC18 | R6 | TC-GRP-004 | TC-GRP-004 | Unit, API, UI | Passing in CI |
| US-GRP-01/AC19 | R6, R15 | TC-GRP-001, TC-GRP-005 | TC-GRP-001, TC-GRP-005 | API, UI, DB | Passing in CI |
| US-GRP-01/AC20 | R2 | TC-GRP-027 | TC-GRP-027 | UI | Passing in CI |
| US-GRP-01/AC21 | R6, R7, R15 | TC-GRP-001, TC-GRP-005, TC-GRP-006 | TC-GRP-001, TC-GRP-005, TC-GRP-006 | API, UI, DB | Passing in CI |
| US-GRP-01/AC22 | R6 | TC-GRP-004 | TC-GRP-004 | Unit, API, UI | Passing in CI |
| US-GRP-02/AC1 | R15 | TC-GRP-012 | TC-GRP-012 | API, UI, DB | Passing in CI |
| US-GRP-02/AC2 | R15 | TC-GRP-012, TC-GRP-013 | TC-GRP-012, TC-GRP-013 | API, UI, DB | Passing in CI |
| US-GRP-02/AC3 | R15 | TC-GRP-013 | TC-GRP-013 | API | Passing in CI |
| US-GRP-02/AC4 | R13 | TC-GRP-014 | TC-GRP-014 | API, UI | Passing in CI |
| US-GRP-02/AC5 | R15 | TC-GRP-015 | TC-GRP-015 | API, UI, DB | Passing in CI |
| US-GRP-02/AC6 | R15 | TC-GRP-013, TC-GRP-016 | TC-GRP-013, TC-GRP-016 | API, UI, DB | Passing in CI |
| US-GRP-02/AC7 | R15 | TC-GRP-017 | TC-GRP-017 | API | Passing in CI |
| US-GRP-02/AC8 | R2 | TC-GRP-018 | TC-GRP-018 | API, DB | Passing in CI |
| US-GRP-02/AC9 | R8 | TC-GRP-023 | TC-GRP-023 | API, UI | Passing in CI |
| US-GRP-02/AC10 | R8 | TC-GRP-020 | TC-GRP-020 | API, UI | Passing in CI |
| US-GRP-02/AC11 | R8 | TC-GRP-020 | TC-GRP-020 | API, UI | Passing in CI |
| US-GRP-02/AC12 | R2 | TC-GRP-018 | TC-GRP-018 | API, DB | Passing in CI |
| US-GRP-02/AC13 | R17 | TC-GRP-019 | TC-GRP-019 | Integration, UI, DB | Passing in CI |
| US-GRP-02/AC14 | R17 | TC-GRP-019 | TC-GRP-019 | Integration, UI, DB | Passing in CI |
| US-GRP-02/AC15 | R15 | TC-GRP-021 | TC-GRP-021 | API, UI | Passing in CI |
| US-GRP-02/AC16 | R18 | TC-GRP-022 | TC-GRP-022 | API, UI | Passing in CI |
| US-GRP-02/AC17 | R8 | TC-GRP-023 | TC-GRP-023 | API, UI | Passing in CI |
| US-GRP-02/AC18 | R15 | TC-GRP-024 | TC-GRP-024 | API, UI | Passing in CI |
| US-GRP-02/AC19 | R8 | TC-GRP-020 | TC-GRP-020 | API, UI | Passing in CI |
| US-GRP-02/AC20 | R15 | TC-GRP-016 | TC-GRP-016 | API, UI, DB | Passing in CI |
| US-GRP-02/AC21 | R8 | TC-GRP-020 | TC-GRP-020 | API, UI | Passing in CI |
| US-GRP-02/AC22 | R8 | TC-GRP-025 | TC-GRP-025 | UI | Passing in CI |
| US-GRP-02/AC23 | R2, R18 | TC-GRP-018, TC-GRP-028 | TC-GRP-018, TC-GRP-028 | API, UI, DB | Passing in CI |
| US-GRP-02/AC24 | R8 | TC-GRP-020 | TC-GRP-020 | API, UI | Passing in CI |

### Automated tests per test case

| Test case | Status | Automated tests | Note |
|---|---|---|---|
| TC-GRP-001 | Passing in CI | Integration: `GroupStorageTests.All_fields_are_stored_exactly`<br>API: `ManageGroupTests.A_group_is_created_without_expenses_with_or_without_note_and_period`<br>UI: `GroupFormTests.A_saved_group_is_shown_with_its_note_and_period_and_without_expenses` |  |
| TC-GRP-002 | Passing in CI | Unit: `GroupRulesTests.Name_within_the_limits_is_accepted`, `GroupRulesTests.Name_that_breaks_a_rule_is_rejected`<br>API: `ManageGroupTests.A_name_that_breaks_a_rule_is_rejected_and_nothing_is_saved`, `ManageGroupTests.A_name_of_50_characters_is_saved_without_the_spaces_around_it`<br>UI: `GroupFormTests.The_form_rejects_an_empty_name_and_a_pasted_name_of_51_characters` |  |
| TC-GRP-003 | Passing in CI | Unit: `GroupRulesTests.Names_that_differ_only_in_case_diacritics_and_spaces_are_duplicates`, `GroupRulesTests.Different_names_are_not_duplicates`<br>Integration: `GroupStorageTests.Database_rejects_the_same_name_for_one_user`, `GroupStorageTests.Same_name_for_another_user_and_names_with_different_emoji_are_allowed`<br>API: `ManageGroupTests.Names_of_groups_are_unique_for_a_user`<br>UI: `GroupFormTests.A_name_that_another_group_has_is_rejected_on_the_form` |  |
| TC-GRP-004 | Passing in CI | Unit: `GroupRulesTests.Note_can_have_1000_characters`, `GroupRulesTests.Period_cannot_end_before_it_starts`, `GroupRulesTests.Text_that_is_not_a_date_is_rejected`, `GroupRulesTests.Date_is_read_as_written`<br>API: `ManageGroupTests.A_note_of_1000_characters_and_a_period_within_the_rules_are_saved`, `ManageGroupTests.A_period_that_breaks_a_rule_is_rejected`, `ManageGroupTests.A_note_of_1001_characters_is_rejected`<br>UI: `GroupFormTests.The_form_reports_a_note_and_a_period_that_break_a_rule`, `GroupFormTests.A_period_open_on_one_side_is_saved_and_shown`, `GroupFormTests.A_part_of_a_date_is_not_saved_as_no_date` |  |
| TC-GRP-005 | Passing in CI | API: `ManageGroupTests.A_changed_group_keeps_its_expenses_and_the_period_decides_nothing`<br>UI: `GroupFormTests.A_changed_group_is_shown_with_the_new_values_and_the_same_expenses` |  |
| TC-GRP-006 | Passing in CI | Integration: `GroupStorageTests.Deleting_a_group_keeps_its_expenses_and_the_other_groups`<br>API: `ManageGroupTests.Deleting_a_group_keeps_its_expenses_which_can_join_another_group`<br>UI: `GroupPageTests.A_group_is_deleted_only_after_a_confirmation_and_its_expenses_stay` |  |
| TC-GRP-007 | Passing in CI | API: `ManageGroupTests.A_group_of_another_user_cannot_be_read_or_changed` |  |
| TC-GRP-008 | Passing in CI | Integration: `GroupConcurrencyTests.Two_groups_with_one_name_at_the_same_moment_make_one_group`<br>UI: `GroupFormTests.A_double_click_on_Save_creates_one_group` |  |
| TC-GRP-009 | Passing in CI | API: `ManageGroupTests.Groups_are_sorted_by_name_with_their_number_of_expenses_and_totals`<br>UI: `GroupPageTests.The_list_shows_groups_by_name_with_period_number_and_totals` |  |
| TC-GRP-010 | Passing in CI | Unit: `GroupsApiTests.A_user_without_groups_gets_an_empty_list_and_no_error`, `GroupsApiTests.A_failed_answer_is_a_message_and_not_an_empty_result`, `GroupsApiTests.A_group_that_does_not_exist_is_not_a_failed_load`<br>UI: `GroupPageTests.A_new_user_has_no_groups_and_can_add_one`, `GroupPageTests.A_list_that_cannot_be_loaded_is_not_shown_as_empty`, `GroupPageTests.A_group_that_cannot_be_loaded_is_not_shown_as_empty` |  |
| TC-GRP-011 | Passing in CI | API: `ManageGroupTests.A_deleted_group_answers_404_to_every_change`<br>UI: `GroupPageTests.A_group_deleted_in_another_tab_is_reported_on_the_list`, `GroupExpensesTests.Adding_to_a_group_deleted_in_another_tab_is_reported_on_the_list`, `GroupExpensesTests.Removing_from_a_group_deleted_in_another_tab_is_reported_on_the_list` |  |
| TC-GRP-012 | Passing in CI | API: `GroupExpenseTests.The_group_lists_the_added_expenses_and_their_total`<br>UI: `GroupExpensesTests.Chosen_expenses_are_added_to_the_group_with_their_total` |  |
| TC-GRP-013 | Passing in CI | Integration: `GroupConcurrencyTests.An_expense_deleted_while_it_is_added_never_fails_the_server`, `GroupStorageTests.Database_rejects_deleting_an_expense_that_is_still_in_a_group`<br>API: `GroupExpenseTests.The_total_follows_every_change_of_the_expenses` |  |
| TC-GRP-014 | Passing in CI | API: `GroupExpenseTests.Each_currency_has_its_own_total`<br>UI: `GroupPageTests.Each_currency_has_its_own_total_on_the_page` |  |
| TC-GRP-015 | Passing in CI | Integration: `GroupStorageTests.Database_rejects_an_expense_in_a_second_group`<br>API: `GroupExpenseTests.An_expense_is_in_one_group_only`<br>UI: `GroupExpensesTests.An_expense_of_another_group_is_not_offered` |  |
| TC-GRP-016 | Passing in CI | API: `GroupExpenseTests.A_removed_expense_is_unchanged_and_can_join_another_group`<br>UI: `GroupExpensesTests.A_removed_expense_leaves_the_group_and_can_join_another_one`, `GroupExpensesTests.The_focus_stays_in_the_list_after_a_removal`, `GroupExpensesTests.A_double_click_on_Remove_shows_no_error`, `GroupExpensesTests.Removing_an_expense_that_another_tab_removed_says_so` |  |
| TC-GRP-017 | Passing in CI | API: `GroupExpenseTests.A_group_changes_nothing_in_reports_and_the_budget` |  |
| TC-GRP-018 | Passing in CI | API: `GroupExpenseTests.An_expense_that_cannot_be_added_stops_the_whole_request`, `GroupExpenseTests.A_very_long_list_of_unknown_expenses_is_rejected_and_not_a_server_error` |  |
| TC-GRP-019 | Passing in CI | Integration: `GroupConcurrencyTests.An_expense_added_to_two_groups_at_the_same_moment_is_in_one`, `GroupConcurrencyTests.An_expense_deleted_while_it_is_added_never_fails_the_server`<br>UI: `GroupExpensesTests.A_double_click_on_Add_adds_each_expense_once` |  |
| TC-GRP-020 | Passing in CI | API: `GroupExpenseTests.A_request_without_expenses_is_rejected`, `GroupExpenseTests.The_expense_list_can_show_only_expenses_without_a_group`<br>UI: `GroupExpensesTests.Expenses_without_a_group_are_offered_on_pages_newest_first`, `GroupExpensesTests.The_choice_stays_through_pages_and_searches`, `GroupExpensesTests.A_search_that_is_too_long_is_rejected`, `GroupExpensesTests.A_user_whose_expenses_are_all_grouped_has_nothing_to_add`, `GroupExpensesTests.The_number_of_chosen_stays_while_something_is_chosen`, `GroupExpensesTests.A_category_added_in_another_tab_is_named_after_a_search` |  |
| TC-GRP-021 | Passing in CI | API: `GroupExpenseTests.An_edited_expense_stays_in_its_group`<br>UI: `GroupExpensesTests.An_expense_edited_on_its_form_stays_in_its_group` |  |
| TC-GRP-022 | Passing in CI | API: `GroupExpenseTests.Adding_and_removing_do_not_change_the_version_of_the_expense`<br>UI: `GroupExpensesTests.Adding_to_a_group_does_not_block_an_open_expense_form` |  |
| TC-GRP-023 | Passing in CI | API: `GroupExpenseTests.All_expenses_are_listed_newest_first_and_the_later_entered_one_on_top`<br>UI: `GroupPageTests.All_expenses_of_a_group_are_on_one_page_newest_first`, `GroupPageTests.Each_expense_has_its_own_date_merchant_category_and_amount` |  |
| TC-GRP-024 | Passing in CI | API: `GroupExpenseTests.An_expense_shows_its_group`<br>UI: `GroupExpensesTests.The_page_of_an_expense_shows_its_group_with_a_link` |  |
| TC-GRP-025 | Passing in CI | UI: `GroupExpensesTests.Expenses_that_cannot_be_loaded_are_not_shown_as_nothing_to_add` |  |
| TC-GRP-026 | Passing in CI | UI: `GroupAccessibilityTests.The_group_pages_have_no_WCAG_2_1_AA_violations` |  |
| TC-GRP-027 | Passing in CI | UI: `GroupPageTests.The_address_of_a_group_that_cannot_be_shown_says_not_found` |  |
| TC-GRP-028 | Passing in CI | Unit: `GroupsApiTests.A_refused_add_names_the_expenses_that_cannot_be_added`<br>API: `GroupExpenseTests.The_answer_names_the_chosen_expenses_that_can_no_longer_be_added`<br>UI: `GroupExpensesTests.Expenses_that_can_no_longer_be_added_leave_the_choice` |  |

## Export

### Acceptance criteria

| AC | Risks | Positive test cases | Negative test cases | Levels | Status |
|---|---|---|---|---|---|
| US-CSV-01/AC1 | R9 | TC-CSV-001 | TC-CSV-001 | API, UI | Passing in CI |
| US-CSV-01/AC2 | R8 | TC-CSV-002 | TC-CSV-002 | API, UI | Passing in CI |
| US-CSV-01/AC3 | R9 | TC-CSV-001 | TC-CSV-001 | API, UI | Passing in CI |
| US-CSV-01/AC4 | R9 | TC-CSV-003, TC-CSV-016 | TC-CSV-003, TC-CSV-016 | Unit, API, Manual | Passing in CI |
| US-CSV-01/AC5 | R9 | TC-CSV-005, TC-CSV-016 | TC-CSV-005, TC-CSV-016 | API, Manual | Passing in CI |
| US-CSV-01/AC6 | R9 | TC-CSV-006, TC-CSV-016 | TC-CSV-006, TC-CSV-016 | Unit, API, Manual | Passing in CI |
| US-CSV-01/AC7 | R9 | TC-CSV-007, TC-CSV-016 | TC-CSV-007, TC-CSV-016 | Unit, API, Manual | Passing in CI |
| US-CSV-01/AC8 | R8 | TC-CSV-008 | TC-CSV-008 | API, UI | Passing in CI |
| US-CSV-01/AC9 | R2 | TC-CSV-009 | TC-CSV-009 | API | Passing in CI |
| US-CSV-01/AC10 | R8 | TC-CSV-010 | TC-CSV-010 | Unit, UI | Passing in CI |
| US-CSV-01/AC11 | R9 | TC-CSV-003 | TC-CSV-003 | Unit, API | Passing in CI |
| US-CSV-01/AC12 | R9 | TC-CSV-011 | TC-CSV-011 | Unit, API | Passing in CI |
| US-CSV-01/AC13 | R9 | TC-CSV-004, TC-CSV-016 | TC-CSV-004, TC-CSV-016 | Unit, API, Manual | Passing in CI |
| US-CSV-01/AC14 | R8 | TC-CSV-012 | TC-CSV-012 | UI | Passing in CI |
| US-CSV-01/AC15 | R17 | TC-CSV-013 | TC-CSV-013 | UI | Passing in CI |
| US-CSV-01/AC16 | R9 | TC-CSV-014 | TC-CSV-014 | Integration | Passing in CI |
| US-CSV-01/AC17 | R6 | TC-CSV-015 | TC-CSV-015 | API | Passing in CI |
| US-CSV-01/AC18 | R9 | TC-CSV-003 | TC-CSV-003 | Unit, API | Passing in CI |
| US-CSV-01/AC19 | R8 | TC-CSV-017 | TC-CSV-017 | UI | Passing in CI |

### Automated tests per test case

| Test case | Status | Automated tests | Note |
|---|---|---|---|
| TC-CSV-001 | Passing in CI | API: `ExportApiTests.The_export_is_a_file_named_by_today_with_a_header_and_a_row_per_expense`<br>UI: `ExportTests.Export_downloads_a_file_named_by_today_with_all_columns` |  |
| TC-CSV-002 | Passing in CI | API: `ExportApiTests.The_file_has_all_matching_expenses_of_all_pages_in_the_order_of_the_list`<br>Integration: `ExportTests.More_than_2100_expenses_are_all_exported`<br>UI: `ExportTests.The_file_has_all_filtered_expenses_of_all_pages_in_the_order_of_the_list` | The integration test shows only that the number of rows has no limit. |
| TC-CSV-003 | Passing in CI | Unit: `ExpenseCsvTests.A_row_has_every_value_in_its_column`, `ExpenseCsvTests.A_payment_method_is_written_as_on_the_page`, `ExpenseCsvTests.The_local_time_is_written_whatever_the_offset`<br>API: `ExportApiTests.A_row_is_written_with_the_texts_of_the_page`, `ExportApiTests.A_date_in_summer_time_is_written_as_the_local_time` |  |
| TC-CSV-004 | Passing in CI | Unit: `ExpenseCsvTests.An_amount_has_two_decimals_and_no_thousands_separator`<br>API: `ExportApiTests.Amounts_have_two_decimals_and_no_thousands_separator` |  |
| TC-CSV-005 | Passing in CI | Unit: `ExpenseCsvTests.The_file_is_utf8_with_one_bom`<br>API: `ExportApiTests.Local_letters_are_written_in_utf8_after_one_bom` |  |
| TC-CSV-006 | Passing in CI | Unit: `ExpenseCsvTests.A_text_is_quoted_only_when_it_has_to_be`<br>API: `ExportApiTests.Texts_with_separators_quotes_and_line_breaks_are_read_back_as_entered` |  |
| TC-CSV-007 | Passing in CI | Unit: `ExpenseCsvTests.A_text_that_would_run_as_a_formula_starts_with_an_apostrophe`, `ExpenseCsvTests.Every_text_column_is_protected_and_the_amount_is_not_changed`<br>API: `ExportApiTests.A_text_of_any_column_never_runs_as_a_formula` |  |
| TC-CSV-008 | Passing in CI | Unit: `ExpenseCsvTests.Without_expenses_the_file_is_the_header_row`<br>API: `ExportApiTests.Without_matching_expenses_the_file_has_only_the_header_row`<br>UI: `ExportTests.Without_matching_expenses_the_file_has_only_the_header_row` |  |
| TC-CSV-009 | Passing in CI | API: `ExportApiTests.Expenses_of_another_user_are_not_exported` |  |
| TC-CSV-010 | Passing in CI | Unit: `ExpenseExportApiTests.An_error_answer_is_a_message_and_no_file`, `ExpenseExportApiTests.A_lost_connection_or_no_answer_in_time_gives_the_same_message`, `ExpenseExportApiTests.An_answer_without_a_file_name_is_a_failure`, `ExpenseExportApiTests.The_file_has_the_name_the_server_gave_it`<br>UI: `ExportTests.A_failed_export_shows_a_message_downloads_nothing_and_keeps_the_list`, `ExportTests.A_file_the_browser_cannot_save_shows_the_message_and_export_can_be_clicked_again` |  |
| TC-CSV-011 | Passing in CI | Unit: `ExpenseCsvTests.Empty_values_leave_their_columns_empty`<br>API: `ExportApiTests.An_expense_with_only_the_required_fields_has_empty_columns` |  |
| TC-CSV-012 | Passing in CI | UI: `ExportTests.A_filter_that_is_not_applied_is_not_used` |  |
| TC-CSV-013 | Passing in CI | UI: `ExportTests.A_double_click_while_the_file_is_being_made_sends_one_request`, `ExportTests.A_double_click_makes_one_file_also_when_the_answer_is_quick` |  |
| TC-CSV-014 | Passing in CI | Integration: `ExportTests.The_file_is_named_by_the_local_date`<br>Unit: `ExpenseCsvTests.The_file_name_has_the_given_date` |  |
| TC-CSV-015 | Passing in CI | API: `ExportApiTests.A_filter_that_is_not_valid_gives_the_message_of_the_list_and_no_file`, `ExportApiTests.A_search_of_101_characters_gives_no_file`, `ExportApiTests.The_page_and_noGroup_are_not_filters_of_the_export` |  |
| TC-CSV-016 | Manual | – | Passed by hand on 2026-12-26, with the regional settings for Bosnia and Herzegovina. Repeated after every change of the format. |
| TC-CSV-017 | Passing in CI | UI: `ExportTests.Export_waits_for_the_list`, `ExportTests.Export_is_offered_to_a_user_without_expenses` |  |

## Dashboard

### Acceptance criteria

| AC | Risks | Positive test cases | Negative test cases | Levels | Status |
|---|---|---|---|---|---|
| US-DSH-01/AC1 | R11 | TC-DSH-001 | TC-DSH-001 | UI | Passing in CI |
| US-DSH-01/AC2 | R1, R3 | TC-DSH-027, TC-DSH-003 | TC-DSH-027, TC-DSH-003 | Unit, UI | Passing in CI |
| US-DSH-01/AC3 | R1 | TC-DSH-002, TC-DSH-003 | TC-DSH-002, TC-DSH-003 | Unit, UI | Passing in CI |
| US-DSH-01/AC4 | R1, R15 | TC-DSH-002, TC-DSH-004 | TC-DSH-002, TC-DSH-004 | Unit, UI | Passing in CI |
| US-DSH-01/AC5 | R1 | TC-DSH-002, TC-DSH-003 | TC-DSH-002, TC-DSH-003 | Unit, UI | Passing in CI |
| US-DSH-01/AC6 | R1, R10, R15 | TC-DSH-002, TC-DSH-004, TC-DSH-015 | TC-DSH-002, TC-DSH-004, TC-DSH-015 | Unit, UI | Passing in CI |
| US-DSH-01/AC7 | R1, R3 | TC-DSH-002, TC-DSH-027, TC-DSH-005 | TC-DSH-002, TC-DSH-027, TC-DSH-005 | Unit, UI | Passing in CI |
| US-DSH-01/AC8 | R1, R3 | TC-DSH-002, TC-DSH-027, TC-DSH-005 | TC-DSH-002, TC-DSH-027, TC-DSH-005 | Unit, UI | Passing in CI |
| US-DSH-01/AC9 | R1 | TC-DSH-002, TC-DSH-006 | TC-DSH-002, TC-DSH-006 | Unit, UI | Passing in CI |
| US-DSH-01/AC10 | R13 | TC-DSH-007 | TC-DSH-007 | UI | Passing in CI |
| US-DSH-01/AC11 | R3 | TC-DSH-027, TC-DSH-008 | TC-DSH-027, TC-DSH-008 | Unit, UI | Passing in CI |
| US-DSH-01/AC12 | R3 | TC-DSH-008 | TC-DSH-008 | UI | Passing in CI |
| US-DSH-01/AC13 | R3 | TC-DSH-009 | TC-DSH-009 | UI | Passing in CI |
| US-DSH-01/AC14 | R8 | TC-DSH-010 | TC-DSH-010 | UI | Passing in CI |
| US-DSH-01/AC15 | R8 | TC-DSH-011 | TC-DSH-011 | UI | Passing in CI |
| US-DSH-01/AC16 | R1 | TC-DSH-012 | TC-DSH-012 | UI | Passing in CI |
| US-DSH-01/AC17 | R2 | TC-DSH-013 | TC-DSH-013 | UI | Passing in CI |
| US-DSH-01/AC18 | R14 | TC-DSH-014 | TC-DSH-014 | UI | Passing in CI |
| US-DSH-01/AC19 | R10 | TC-DSH-015 | TC-DSH-015 | UI | Passing in CI |
| US-DSH-01/AC20 | R8 | TC-DSH-016 | TC-DSH-016 | UI | Passing in CI |
| US-DSH-01/AC21 | R12 | TC-DSH-025 | TC-DSH-025 | UI | Passing in CI |
| US-DSH-01/AC22 | R1, R8 | TC-DSH-002, TC-DSH-016 | TC-DSH-002, TC-DSH-016 | Unit, UI | Passing in CI |
| US-DSH-01/AC23 | R10 | TC-DSH-015 | TC-DSH-015 | UI | Passing in CI |
| US-DSH-01/AC24 | R15 | TC-DSH-004 | TC-DSH-004 | UI | Passing in CI |
| US-DSH-01/AC25 | R11 | TC-DSH-001 | TC-DSH-001 | UI | Passing in CI |
| US-DSH-02/AC1 | R10 | TC-DSH-017 | TC-DSH-017 | UI | Passing in CI |
| US-DSH-02/AC2 | R10 | TC-DSH-017 | TC-DSH-017 | UI | Passing in CI |
| US-DSH-02/AC3 | R10 | TC-DSH-017 | TC-DSH-017 | UI | Passing in CI |
| US-DSH-02/AC4 | R7 | TC-DSH-018 | TC-DSH-018 | UI | Passing in CI |
| US-DSH-02/AC5 | R7 | TC-DSH-018 | TC-DSH-018 | UI | Passing in CI |
| US-DSH-02/AC6 | R1 | TC-DSH-019, TC-DSH-020 | TC-DSH-019, TC-DSH-020 | Unit, UI | Passing in CI |
| US-DSH-02/AC7 | R1 | TC-DSH-019, TC-DSH-020 | TC-DSH-019, TC-DSH-020 | Unit, UI | Passing in CI |
| US-DSH-02/AC8 | R1 | TC-DSH-019 | TC-DSH-019 | Unit | Passing in CI |
| US-DSH-02/AC9 | R1 | TC-DSH-019, TC-DSH-020 | TC-DSH-019, TC-DSH-020 | Unit, UI | Passing in CI |
| US-DSH-02/AC10 | R1 | TC-DSH-019 | TC-DSH-019 | Unit | Passing in CI |
| US-DSH-02/AC11 | R1 | TC-DSH-020 | TC-DSH-020 | UI | Passing in CI |
| US-DSH-02/AC12 | R13 | TC-DSH-026 | TC-DSH-026 | UI | Passing in CI |
| US-DSH-02/AC13 | R7 | TC-DSH-018 | TC-DSH-018 | UI | Passing in CI |
| US-DSH-02/AC14 | R13 | TC-DSH-026 | TC-DSH-026 | UI | Passing in CI |
| US-DSH-02/AC15 | R1 | TC-DSH-012 | TC-DSH-012 | UI | Passing in CI |
| US-DSH-02/AC16 | R13 | TC-DSH-026 | TC-DSH-026 | UI | Passing in CI |
| US-DSH-02/AC17 | R3 | TC-DSH-028 | TC-DSH-028 | UI | Passing in CI |
| US-DSH-03/AC1 | R15 | TC-DSH-021 | TC-DSH-021 | UI | Passing in CI |
| US-DSH-03/AC2 | R15 | TC-DSH-021 | TC-DSH-021 | UI | Passing in CI |
| US-DSH-03/AC3 | R15 | TC-DSH-022 | TC-DSH-022 | UI | Passing in CI |
| US-DSH-03/AC4 | R15 | TC-DSH-021 | TC-DSH-021 | UI | Passing in CI |
| US-DSH-03/AC5 | R15 | TC-DSH-022 | TC-DSH-022 | UI | Passing in CI |
| US-DSH-03/AC6 | R7, R8 | TC-DSH-018, TC-DSH-023 | TC-DSH-018, TC-DSH-023 | UI | Passing in CI |
| US-DSH-03/AC7 | R8 | TC-DSH-023 | TC-DSH-023 | UI | Passing in CI |
| US-DSH-03/AC8 | R8 | TC-DSH-023 | TC-DSH-023 | UI | Passing in CI |
| US-DSH-03/AC9 | R15 | TC-DSH-022 | TC-DSH-022 | UI | Passing in CI |

### Automated tests per test case

The level in front of a name is the test project. All 28 test cases are passing in CI.

| Test case | Status | Automated tests | Note |
|---|---|---|---|
| TC-DSH-001 | Passing in CI | UI: `DashboardMonthTests.The_start_page_and_the_app_name_open_the_dashboard_of_the_current_month`, `DashboardSignedOutTests.Signed_out_the_start_page_leads_to_sign_in_and_then_to_the_month_of_the_address` |  |
| TC-DSH-002 | Passing in CI | Unit: `DailyFiguresTests.Daily_average_and_what_is_left_per_day` |  |
| TC-DSH-003 | Passing in CI | UI: `DashboardCardTests.The_four_cards_show_how_the_current_month_is_going` | Smoke test |
| TC-DSH-004 | Passing in CI | UI: `DashboardCardTests.Only_unpaid_items_in_KM_lower_the_amount_per_day_and_never_what_remains` |  |
| TC-DSH-005 | Passing in CI | UI: `DashboardCardTests.A_past_and_a_future_month_have_no_amount_per_day` |  |
| TC-DSH-006 | Passing in CI | UI: `DashboardCardTests.A_month_without_an_overall_budget_says_so_and_leads_to_the_budget`, `DashboardCardTests.A_budget_that_starts_next_month_is_not_the_budget_of_this_one` |  |
| TC-DSH-007 | Passing in CI | UI: `DashboardCardTests.Other_currencies_change_no_amount_and_are_listed` |  |
| TC-DSH-008 | Passing in CI | UI: `DashboardTimeZoneTests.Today_is_decided_in_the_time_zone_of_the_user` |  |
| TC-DSH-009 | Passing in CI | UI: `DashboardMonthTests.The_month_is_in_the_address`, `DashboardMonthTests.An_address_with_a_month_that_is_not_valid_opens_the_current_one` |  |
| TC-DSH-010 | Passing in CI | UI: `DashboardMonthTests.A_slow_month_never_mixes_figures`, `DashboardMonthTests.A_late_answer_does_not_replace_the_month_the_user_went_back_to` |  |
| TC-DSH-011 | Passing in CI | UI: `DashboardMonthTests.A_dashboard_that_cannot_be_loaded_shows_no_figures_and_Try_again_shows_it`, `DashboardMonthTests.When_the_next_month_cannot_be_loaded_its_name_and_no_figures_are_shown` |  |
| TC-DSH-012 | Passing in CI | UI: `DashboardCardTests.The_figures_follow_every_change_and_are_the_same_as_on_the_budget_page` |  |
| TC-DSH-013 | Passing in CI | UI: `DashboardCardTests.Only_the_data_of_the_signed_in_user_is_shown` |  |
| TC-DSH-014 | Passing in CI | UI: `DashboardCardTests.The_links_open_a_new_expense_and_the_budget_of_the_same_month`, `DashboardCardTests.Set_budget_of_an_empty_month_opens_the_budget_of_that_month` |  |
| TC-DSH-015 | Passing in CI | UI: `DashboardCardTests.The_remaining_card_warns_at_80_and_100_percent`, `DashboardCardTests.Over_the_budget_nothing_is_left_per_day` |  |
| TC-DSH-016 | Passing in CI | UI: `DashboardMonthTests.An_empty_month_says_so_and_offers_the_first_steps`, `DashboardMonthTests.A_month_with_anything_in_it_is_not_empty` |  |
| TC-DSH-017 | Passing in CI | UI: `DashboardCategoryTests.Every_budget_of_a_category_has_a_bar_and_its_state_in_words` |  |
| TC-DSH-018 | Passing in CI | UI: `DashboardCategoryTests.Only_categories_with_a_budget_are_listed_also_an_archived_one`, `DashboardCategoryTests.Without_a_budget_of_a_category_the_page_says_so` |  |
| TC-DSH-019 | Passing in CI | Unit: `SpendingSplitTests.The_five_largest_are_shown_one_by_one_and_the_rest_together`, `SpendingSplitTests.The_share_of_the_rest_is_calculated_from_its_sum`, `SpendingSplitTests.A_category_without_spending_is_not_in_the_split` |  |
| TC-DSH-020 | Passing in CI | UI: `DashboardCategoryTests.The_spending_is_one_bar_with_the_five_largest_categories_and_the_rest`, `DashboardCategoryTests.A_very_small_part_of_the_spending_can_be_seen`, `DashboardCategoryTests.A_spending_below_one_mark_fills_the_whole_bar` |  |
| TC-DSH-021 | Passing in CI | UI: `DashboardListTests.The_first_five_unpaid_items_are_listed_in_the_order_of_the_plan`, `DashboardListTests.All_planned_expenses_opens_the_plan_of_the_same_month` |  |
| TC-DSH-022 | Passing in CI | UI: `DashboardListTests.Paying_from_the_dashboard_counts_in_the_month_of_the_payment` |  |
| TC-DSH-023 | Passing in CI | UI: `DashboardListTests.The_six_newest_expenses_of_the_month_are_listed`, `DashboardListTests.A_month_without_expenses_says_so` |  |
| TC-DSH-024 | Passing in CI | UI: `DashboardAccessibilityTests.The_dashboard_has_no_WCAG_2_1_AA_violations` | No acceptance criterion of its own: it checks the accessibility rule of the test plan (R12) |
| TC-DSH-025 | Passing in CI | UI: `DashboardAccessibilityTests.The_dashboard_fits_the_width_of_a_phone`, `DashboardAccessibilityTests.An_item_of_the_next_month_can_be_paid_with_the_keyboard_only`, `DashboardMonthTests.The_focus_stays_on_the_button_of_the_month_or_moves_to_the_other_one` |  |
| TC-DSH-026 | Passing in CI | UI: `DashboardCategoryTests.An_expense_in_another_currency_is_not_in_the_bar_and_not_in_the_split`, `DashboardCategoryTests.Without_spending_in_KM_there_is_no_split` |  |
| TC-DSH-027 | Passing in CI | Unit: `DailyFiguresTests.Only_the_current_month_has_a_passed_part_and_days_left` |  |
| TC-DSH-028 | Passing in CI | UI: `DashboardCategoryTests.The_bars_and_the_split_count_only_the_expenses_of_their_month` |  |
