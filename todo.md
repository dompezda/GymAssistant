# GymAssistant TODO — 1.X

Updated: 12 December 2026 (implementation reconciled through `b0afefb`; CI and both Azure deployments succeeded; CreatedAt migration and registration timestamp verified on production by owner). Owner reports 141/141 local integration tests on 11 December. P0-17 accepted by owner on 12 December; P0-18 and remaining auth acceptance stay open. Scope: 1.X only; no commitment to later major features or minor release dates. This file is the authoritative task-status register; see [ROADMAP.md](ROADMAP.md) for release gates. P0 blocks broader public launch/promotion; P1 improves readiness and reliability; P2/P3 are flexible and not release prerequisites. Tests specific to a feature are part of its completion. Conditional/evaluation tasks do not imply a commitment to implement. Stable task IDs should be retained when closing or moving tasks.

| Priority | Open tasks |
| --- | ---: |
| P0 | 14 |
| P1 | 28 |
| P2 | 54 |
| P3 | 30 |
| Total | 126 |

Completed: 7 of 133 tracked tasks (P0-01, P0-02, P0-03, P0-12, P0-17, P1-11, P1-15). The table counts open tasks only.

## Near-term order

Finish acceptance of P0-18 (template edit after failed GET); monitor P1-12 (promoted to P0; stable ID retained) and investigate slow refresh; next P0-05 → P0-04 → P0-06 → P0-07; finish P0-08 with provider-compatible redeploy verification. Investigate P1-31 early; promote to P0 if application-induced data corruption/loss is confirmed. Resolve P1-29/30 as appropriate before beta; then remaining P0 and closed beta (P1-28). The live application already has real early-access users (owner and family member, owner report); resolve critical findings before expanding access or promotion. Prioritize P2-16 model design and migration safety before expanding the user base; implementation scope remains to be agreed.

## P0 — Critical / release blockers

- [x] **P0-01** [Auth] Production SMTP configured on 1 December (OVHcloud; owner reported successful real password reset after deployment). Authenticated TLS transport implemented in `9ef4e5f`; credentials supplied through production configuration according to owner report. This closes SMTP setup, not failure handling, broader secret audit or confirmation-email production smoke tests (P0-04/07/10).
- [x] **P0-02** [Auth] Production same-site cookie fix and session recovery/logout verified 24 November. On 9 December natural JWT expiry produced workout-sessions GET 401 (807 ms), refresh 200 (8.16 s), retried GET 200 (2.36 s); owner confirmed request and replacement cookie values differed. No raw tokens recorded. Old-token rejection/revocation remains covered by the outstanding P1-03 test work; latency tracked in P1-12.
- [x] **P0-03** [Auth] Production real email delivery/reset verified on 1, 8 and 9 December (owner report); manual invalid token, weak password, successful reset, reused token and old/new password scenarios passed. Expired token HTTP integration test added in `7fffdc5` (400, InvalidToken, unchanged password); CI and both deployments succeeded. Generic frontend failure message is accepted for now; more actionable password-policy/token error UX tracked in P1-20/21. SMTP failures and abuse remain P0-06/07.
- [ ] **P0-04** [Auth] Partial: confirmation/resend, login/refresh gating and concurrent activation handling implemented 7 December; production happy path passed 7–8 December. On 9 December `4d5f442` added a dedicated email-confirmation Data Protection token provider with explicit 24-hour lifetime and separate options; default reset provider retained. Added 12 tests covering valid/invalid/expired/repeated/concurrent confirmation, resend delivery/non-delivery and equal responses, login/refresh denial and provider lifetime independence. Concurrent request test does not guarantee a database concurrency conflict. Owner reports 141/141 total tests locally; CI and both deployments succeeded for `b0afefb` on 12 December. Account creation timestamp implemented in `b0afefb`: nullable UTC CreatedAt initialized in ApplicationUser; production migration applied before deployment and new registration timestamp verified (owner report); legacy accounts remain NULL. Remaining: handle non-string error bodies in ConfirmEmailPage, add targeted timestamp regression coverage and complete production acceptance including resend of old links (new provider name intentionally invalidates pre-change confirmation links). Existing-account transition P0-05; abuse/failures P0-06/07.
- [ ] **P0-05** [Auth] Confirmation gating has now been deployed; existing unconfirmed accounts cannot obtain new tokens via login/refresh. Inventory existing accounts, confirm which test accounts may safely be removed, verify dependent data and revoke affected sessions; account for already-issued JWT lifetime. Do not delete user data without verifying ownership and intended disposition.
- [ ] **P0-06** [Auth] Rate-limit authentication endpoints, including registration, login, password recovery and confirmation resend. Verify Identity lockout behavior in the CheckPasswordAsync login flow; choose explicit abuse protection.
- [ ] **P0-07** [Auth] Partial: resend returns the same normal response for missing, confirmed and unconfirmed accounts; login reveals confirmation status only after password verification. Remaining: handle SMTP failure after successful account creation and during resend/password recovery, avoid externally distinguishable responses/timing where feasible, review registration/confirmation disclosure and add tests. Validate required SMTP options at startup. 13 December: owner reproduced registration failure on local/demo by stopping the SMTP Docker container: the account is persisted but the registration screen does not show the activation-email success message or an actionable error. Reproduce with HTTP status/body and logs to establish the exact failure path. Acceptance: bounded SMTP failure handling; clear user-facing recovery instructions without claiming email delivery; safe resend after recovery without duplicate account creation; integration test with a throwing email sender verifying account state and API contract, plus frontend/manual failure and recovery verification. Handle non-array/ProblemDetails error responses in registration (related P1-20/21).
- [ ] **P0-08** [Auth] Partial (8 December, `9452720`): four integration scenarios pass for confirmation/reset tokens across two hosts with preserved or deleted keys; Azure default persistent `/home/ASP.NET/DataProtection-Keys` verified by owner. Both pre-restart links succeeded after the old container was removed. No custom production key-store override added. On 9 December the email confirmation token provider changed its Data Protection purpose/name; old confirmation links are intentionally incompatible. Remaining: verify pre-deployment reset links and confirmation links generated with the new provider across a subsequent compatible deployment; do not treat old-provider confirmation failure as key loss; document/accept residual key protection risk (default key XML is not separately encrypted by Data Protection; restrict access, evaluate stronger protection as needed). See DEPLOYMENT.md.
- [ ] **P0-09** [Security] Review resource ownership and isolation; verify PATCH rejects a set ID belonging to another exercise or user.
- [ ] **P0-10** [Security] Partial: `/backend/publish/` and `/backend/migration.sql` added to .gitignore on 7 December; neither was included in the feature commit. Remaining: review secrets, actual deployed artifacts (exclude appsettings.Development.json), CORS, HTTPS and production configuration. Validate required SQL connection configuration at startup; review Origin/CSRF protection for cookie-authenticated operations (P1-04).
- [ ] **P0-11** [Azure] Review SQL firewall rules and remove temporary access if still present.
- [x] **P0-12** [Azure] Configure cost budgets and alerts (24 November): subscription-wide EUR 20 monthly budget; actual 50/80/100%, forecast 100%, email recipient confirmed; SQL overage disabled and default payment method present. Alerts are not a spending cap.
- [ ] **P0-13** [Azure] 13 December owner portal verification: SQL Basic, 7-day PITR, earliest restore point 6 December 15:12 UTC, differential backups every 12 hours, LRS, no configured LTR. No configuration change or restore performed. Coordinate practical restore verification with P1-16 and reapply erasure requests after restore before public launch.
- [ ] **P0-14** [QA] Complete production smoke tests: register/login/logout, exercise/template creation, start/resume/discard/finish/history; test lost connectivity, partial writes, API failure and blocking UI defects. Partial: first owner workout on production, 8 December (77 min, six exercises, 17 sets); core flow passed, muscle-group loading and set-value discrepancy remain under investigation. On 12 December new registration persisted CreatedAt after the production migration (owner report); full smoke suite remains open. See [production workout report](PRODUCTION-WORKOUT-2026-12-08.md).
- [ ] **P0-15** [Privacy] Prepare privacy policy and terms, make them available at registration, assess GDPR obligations, lawful bases, processors, health-data implications and retention.
- [ ] **P0-16** [Privacy/Product] 13 December: contact alias kontakt@gymassistant.pl created and owner verified inbound/outbound mail. Remaining: document and test identity verification, manual export/deletion, requests and complaints handling, retention cleanup and mailbox MFA (required by Zimbra terms; verify SMTP compatibility).
- [x] **P0-17** [Workout/Frontend] Implemented 10 December (`4f7e359`): reproduced decimal comma yielding NaN and decimal dot being lost during controlled input conversion. Extracted WorkoutSessionSetRow with string drafts, blur-time comma normalization, finite/non-negative validation, integer reps and null for empty input; only changed values update the parent. Owner reports local decimal entry/history works; CI and both deployments succeeded. Accepted by owner on 12 December based on successful demo testing and no observed issues during the 11 December production workout; targeted decimal entry was not explicitly retested during that workout. Broader mobile/desktop comma/dot, invalid/empty input, blur-to-navigation/save, PATCH/reload/history regression coverage and external prop synchronization/permissive Number formats remain follow-ups under P2-40 and related P1-08/31, P2-30. Reopen if the blocking defect recurs.
- [ ] **P0-18** [Templates/Frontend] Implemented 10 December (`282ed4c`): explicit loading/success/error states, HTTP/network failure handling, retry via effect dependency, stale-response cleanup, loaded template ID guard in rendering and submit. CI and both deployments succeeded. On 12 December owner demonstrated on demo that blocking the template GET displays an error/retry screen without the editable form or save action, and retry after unblocking restores title, notes and exercise list with planned sets. Remaining: verify no PATCH/persisted change on failed GET (including HTTP failure), slow load and route ID change, stale-response fix below, production smoke test and regression coverage. 11 December `e9d6dcc` adds error text/status on failed GET inside fetchTemplate; move state updates behind the effect's ignore guard to prevent stale failures overriding current state, and remove debug console.log. Minor UX: error status may briefly persist across route changes; missing ID retry cannot recover. Related P1-21/22 and P2-40. No production data loss confirmed.

- [ ] **P1-12** [Azure; promoted to P0 on 24 November] Resolve production SQL connection timeouts after idle periods. On 25 November reproduced error -2 (12,010 ms post-login); Activity Log confirmed recurring pause/resume. Switched to Azure SQL Basic (5 DTU, 2 GB, USD 4.90/month); first login succeeded in 776 ms. Existing EnableRetryOnFailure retained; no timeout change. 8 December: login took 23.06 s after morning idle; next attempt 477.74 ms (browser). Per-step diagnostic logs added in `75cfb51`. During a restart, CheckPasswordAsync consumed 6296 of 7081 ms; after full container replacement it took 333 of 685 ms. SQL command timings were low in those samples; startup resource contention is a hypothesis, not proof of the morning latency cause or evidence of a new SQL timeout. 9 December: owner reported immediate first login (no measured duration); natural expiry refresh took 8.16 s and retried workout GET 2.36 s. Cause not established; password hashing cannot directly explain refresh latency. Remaining: monitor/reproduce cold/warm login and refresh with browser timing, trace and per-step logs; monitor SQL and App Service metrics, investigate duplicate logout requests and distinguish connection-open, middleware and handler timing. Retain secure hashing settings. See DEPLOYMENT.md.

## P1 — High / production stability

- [ ] **P1-01** [Auth] Implement self-service account deletion.
- [ ] **P1-02** [Auth] Implement password change for authenticated users.
- [ ] **P1-03** [Auth] Extend integration tests for refresh, logout, expired/revoked tokens and outstanding password-reset cases. Verify successful rotation, rejection of the old token and concurrent use of the same refresh token; ensure logout revocation.
- [ ] **P1-04** [Auth] Review access-token storage in localStorage and XSS/CSRF tradeoffs.
- [ ] **P1-05** [Auth] Verify and improve logout behavior when the backend is unreachable. Handle rejected logout Promise in UI while preserving local cleanup; distinguish local logout from server revocation.
- [ ] **P1-06** [Auth] Password reset already revokes all non-revoked refresh tokens and has local integration coverage. Remaining: verify production behavior and remaining JWT lifetime; implement/verify revocation for authenticated password change (P1-02).
- [ ] **P1-07** [Security] Enforce one active workout per user against concurrent requests (filtered unique SQL Server index on UserId where FinishedAt and DiscardedAt are NULL; handle uniqueness conflict as 409). On 10 December multiple historical active sessions were observed in the local database; October dates precede the sequential POST guard, GET /active and discard flow introduced 3 November (`fe58897`). Historical origin is strongly supported, not proven per row; no current finish regression established. Existing sequential conflict test asserts one persisted session; GET test verifies filtering finished sessions. Before migration inventory duplicates locally and in production read-only, agree safe reconciliation without deleting user data, add concurrent SQL Server integration coverage and adjust test setup to avoid creating two active rows. Do not rely on GET ordering to enforce integrity.
- [ ] **P1-08** [Security] Review input validation: negative weights/reps already rejected in session POST/PATCH; verify boundaries, text lengths and collection limits.
- [ ] **P1-09** [Security] Verify deletion and cascade behavior across related entities.
- [ ] **P1-10** [Security] Verify production logs do not expose credentials, tokens or sensitive data.
- [x] **P1-11** [Azure] Upgrade F1 to B1 (one Linux instance, Poland Central), enable Always On, bind custom API domain with managed TLS (24 November).
- [ ] **P1-13** [Azure] Configure API monitoring and alerts for errors and downtime. Trace scopes enabled locally; 13 December owner portal verification: App Service filesystem application logs, 35 MB quota, 30 days retention, no diagnostic settings, portal Application Insights integration off. Verify trace lookup and any code-based telemetry; alerts remain open.
- [ ] **P1-14** [Azure] Add a health-check endpoint.
- [x] **P1-15** [Azure] Defined and exercised manual production EF Core migration strategy on 12 December: test locally/demo; generate and inspect versioned SQL delta; verify production migration history, compatibility and recovery readiness; apply transactional script with XACT_ABORT ON before compatible backend deployment; verify schema/history and smoke test. CreatedAt rollout succeeded (owner report); CI/CD verified for `b0afefb`. Keep migrations in Git; defer automation. Backup/restore and rollback readiness remain P0-13/P1-16/P2-09. See DEPLOYMENT.md.
- [ ] **P1-16** [Azure] Test database restoration.
- [ ] **P1-17** [Workout] Complete unsaved-change protection for SPA navigation and browser Back; existing beforeunload is not sufficient. Evaluate router migration only as needed.
- [ ] **P1-18** [Workout] Test authorization expiry during an active workout.
- [ ] **P1-19** [UI/UX] Verify main screens on physical Android/iOS devices, including keyboard, scrolling and active workout interactions.
- [ ] **P1-20** [API] Standardize API error responses (e.g. ProblemDetails). Partial: global unhandled exception response and trace logging implemented in `927a1a7`; integration test passed locally (owner report). Remaining: remove temporary Development-only test endpoint, verify deployment and align expected error responses across endpoints, including stable password-reset token/password-policy errors.
- [ ] **P1-21** [Frontend] Distinguish network, validation and server errors; handle timeouts, safe manual retries and reconnection; present actionable password-policy errors and invalid/expired reset-link messages. Distinguish temporary refresh failures (500/429/network) from definitive invalid-session responses; offer retry after /me failure. Audit GET loading/success/empty/error states in templates, workout history/setup/summary and exercise picker/forms; reset stale modal errors. Prioritize data-modifying views (P0-18). 11 December `cac7439` reads JSON errors in workoutSessionSetupPage; verify string, ProblemDetails object, plain text and invalid/empty body handling before assigning to string state. Do not render arbitrary JSON objects directly.
- [ ] **P1-22** [Frontend] Partial: login and confirmation resend now use mutual ref guards and disabled controls; registration has a submission guard. Confirmation endpoint handles concurrent activation. Remaining: verify other forms, including template editing. Template editing: guard duplicate submissions and handle network exceptions; failed-load protection tracked separately in P0-18.
- [ ] **P1-23** [Tests] Extend backend integration tests for remaining ownership, validation and concurrency cases. Verify concurrent finish versus set PATCH and other lifecycle writes; risk to verify, not confirmed defect.
- [ ] **P1-24** [Tests] Isolate/reset test data between integration tests.
- [ ] **P1-25** [Tests] Test selected SQL Server-specific behavior using a real SQL Server instance (e.g. Testcontainers).
- [ ] **P1-26** [Privacy] Provide user-data export; ensure applicable rights can be fulfilled manually before automation.
- [ ] **P1-27** [Privacy] Define incident and personal-data breach response procedure.
- [ ] **P1-28** [Product] Recruit 3–5 testers, run closed beta, collect feedback after real workouts and fix critical issues.

- [ ] **P1-29** [Exercises/Frontend] Investigate intermittent failure to load muscle groups when creating a private exercise; reproduce and inspect API/network response; show loading, error and safe retry states, and prevent incomplete selection caused by a failed fetch. Related P1-21/P2-32.
- [ ] **P1-30** [Workout/UI] Confirm finishing an active workout and removing an exercise containing recorded sets; cancel must preserve data and current view; confirm only once and handle unsaved changes. Specific high-priority cases of P2-33, not a duplicate general UI task.
- [ ] **P1-31** [Workout/QA] Verify set-value persistence: owner observed third pull-up set as 8 rather than intended 10 reps on 8 December; input error suspected but unconfirmed. Compare input, outgoing PATCH, response, persisted data and history across navigation/finish; add regression tests if reproduced. Promote to P0 if data corruption/loss is caused by the app.

## P2 — Normal / product improvements

- [ ] **P2-01** [Auth] Allow email-address change with verification.
- [ ] **P2-02** [Auth] Allow users to manage and revoke sessions on other devices.
- [ ] **P2-03** [Auth] Send security notifications for account changes.
- [ ] **P2-04** [Auth] Unify authentication and account settings UI.
- [ ] **P2-05** [Auth] Add show/hide password controls.
- [ ] **P2-06** [Security] Review security headers including CSP.
- [ ] **P2-07** [Security] Automate dependency vulnerability checks (e.g. Dependabot).
- [ ] **P2-08** [Azure] Evaluate a separate staging environment and automated post-deployment smoke tests (health checks P1-14, dedicated test account where suitable, isolated test data and safe cleanup; no production auth bypass). Deferred on 12 December; manual migrations and smoke checks remain appropriate at current scale.
- [ ] **P2-09** [Azure] Define deployment rollback strategy.
- [ ] **P2-10** [Azure] Establish versioning, Git tags and GitHub Releases; expose the application version and short build commit SHA (injected by CI at build time) on the login screen and main menu. Distinguish frontend and backend build identifiers if they can be deployed independently.
- [ ] **P2-11** [Exercises] Define ongoing system exercise catalog update/versioning strategy.
- [ ] **P2-12** [Exercises] Add GET /api/exercises/{exerciseId}/last-workout: latest completed, non-discarded session for the current user, including date, sets, weights and reps; define no-history response.
- [ ] **P2-13** [Exercises] Allow private exercise deletion while preserving historical records.
- [ ] **P2-14** [Exercises] Evaluate favorites and system catalog visibility (design decision pending).
- [ ] **P2-15** [Exercises] Filter exercises by muscle groups.
- [ ] **P2-16** [Exercises] Design and implement tracking types for weight/reps, bodyweight, additional load, assistance, duration and distance; adapt data model, validation, DTOs, dynamic set UI, history, previous-value copying and existing catalog migration; preserve historical semantics. Distinguish bodyweight from zero external load, and define weight meaning (total, per side, per dumbbell) and duration for isometric exercises. Ensure units and aggregation are explicit, without mixing seconds and reps. Prioritize model design before broader early-access expansion: classify system exercises by stable ID, preserve unknown/custom historical semantics, distinguish null from zero and snapshot historical tracking semantics; test migration on existing data with backup/restore verified. Do not blanket-convert zero kg to bodyweight. Full UI implementation remains P2; no new task ID or priority change agreed.
- [ ] **P2-17** [Templates] Unify create/edit flows using shared exercise picker.
- [ ] **P2-18** [Templates] Provide user-facing exercise reordering in templates; backend order normalization already exists.
- [ ] **P2-19** [Templates] Delete templates without losing workout history.
- [ ] **P2-20** [Templates] Duplicate templates.
- [ ] **P2-21** [Workout] Show completion indicator derived from filled sets; distinguish empty and completed sets and mark completed exercises; avoid color-only indication.
- [ ] **P2-22** [Workout] Show previous workout sets in active exercise view (depends on P2-12).
- [ ] **P2-23** [Workout] Copy previous weights and reps into current session (depends on P2-12).
- [ ] **P2-24** [Workout] Add rest timer between sets.
- [ ] **P2-25** [Workout] Reorder exercises in an active session and persist order.
- [ ] **P2-26** [Workout] Restore or intentionally replace swipe navigation; handle input/button gesture origins, cancellation and multitouch.
- [ ] **P2-27** [History] Delete completed workout sessions.
- [ ] **P2-28** [History] Redesign workout summary: compact read-only exercise list, drill-down into historical sets, elapsed time, exercise/set counts and meaningful metrics by tracking type; define representative set (e.g. best/last) and avoid aggregating incompatible units; coordinate with P2-16; reuse GET /api/workout-sessions/{id}, not a new summary endpoint.
- [ ] **P2-29** [History] Filter workout history by date range.
- [ ] **P2-30** [History] Improve exercise history formatting, null values, spacing, oversized headers and empty/error navigation. Do not display missing weight/reps as zero; retain Back navigation on empty history and fix notes rendering in workoutSessionsPage.tsx.
- [ ] **P2-31** [UI/UX] Unify buttons, forms, modals, cards, headers, spacing and typography; reduce exercise card height and improve mobile screen use.
- [ ] **P2-32** [UI/UX] Standardize loading, saving, disabled and empty states. Distinguish successful empty results from failed requests and provide consistent retry states (P1-21).
- [ ] **P2-33** [UI/UX] Confirm destructive operations.
- [ ] **P2-34** [UI/UX] Improve layout on larger screens.
- [ ] **P2-35** [UI/UX] Add installable PWA support (not offline synchronization).
- [ ] **P2-36** [Frontend] Add shared user notification mechanism.
- [ ] **P2-37** [Frontend] Inform users when connectivity is unavailable.
- [ ] **P2-38** [Frontend] Add React Error Boundary.
- [ ] **P2-39** [Frontend] Add a useful 404 page.
- [ ] **P2-40** [Tests] Introduce frontend unit/component tests for sets, dirtyIds and fetchApi. Prioritize regression coverage for decimal parsing, template GET failure and refresh concurrency/error handling as part of the relevant P0/P1 fixes; test partial saves.
- [ ] **P2-41** [Tests] Add automated end-to-end tests for main flows.
- [ ] **P2-42** [Tests] Report code coverage in CI.
- [ ] **P2-43** [Tech debt] Organize CSS by responsibility and remove cross-feature selectors and duplication.
- [ ] **P2-44** [Tech debt] Extract shared TypeScript API response types.
- [ ] **P2-45** [Tech debt] Separate API request logic from components where justified.
- [ ] **P2-46** [Privacy] Version legal documents and notify users of material changes.
- [ ] **P2-47** [Product] Create landing page with features, screenshots and register/login actions.
- [ ] **P2-48** [Product] Add in-app bug and suggestion reporting.
- [ ] **P2-49** [Product] Add privacy-conscious usage analytics.
- [ ] **P2-50** [Product] Promote on LinkedIn, Reddit and relevant training communities.
- [ ] **P2-51** [Product] Prepare public release (after P0 and beta readiness; other P2/P3 items are not prerequisites).

- [ ] **P2-52** [Exercises] Expose or verify editing the name of an owned private exercise in the UI (backend private-exercise PATCH already supports editing per existing docs); define historical-name semantics and keep system exercises read-only.
- [ ] **P2-53** [History] Allow correcting recorded sets in finished workouts; design a dedicated authorized edit flow, validation and historical consistency without weakening existing active-session lifecycle guards.

- [ ] **P2-54** [Development] Verify DevelopmentUserSeeder creates a usable confirmed development account after email-confirmation gating; fix development seeding only, without weakening production confirmation requirements.

## P3 — Low / optional and technical improvements

- [ ] **P3-01** [Auth] Retention agreed 13 December: delete unconfirmed accounts after 30 days. Until automation exists, perform a documented manual review/cleanup on a cadence that meets the deadline. Verify legacy NULL CreatedAt, ownership, dependent training data and confirmation races before deletion; resolve exceptions explicitly. Privacy implementation dependency P0-15/16.
- [ ] **P3-02** [Auth] Retention agreed 13 December: delete expired/revoked refresh-token records after 30 days from expiry or revocation as applicable, without removing valid sessions. Document and execute manual cleanup until a tested automated mechanism exists; verify rotation/revocation races. Privacy implementation dependency P0-15/16.
- [ ] **P3-03** [Auth] Consider security-event history.
- [ ] **P3-04** [Azure] Evaluate Infrastructure as Code (Bicep or Terraform).
- [ ] **P3-05** [Azure] Automate environment configuration.
- [ ] **P3-06** [Azure] Optimize infrastructure costs and performance as needed.
- [ ] **P3-07** [Exercises] Expand system exercise library.
- [ ] **P3-08** [Exercises] Optimize search when catalog growth warrants it.
- [ ] **P3-09** [Templates] Protect unsaved template-editor changes.
- [ ] **P3-10** [Workout] Evaluate automatic creation of an empty set after filling the last one.
- [ ] **P3-11** [Workout] Evaluate allowing the same exercise multiple times per session.
- [ ] **P3-12** [History] Add pagination when record volume warrants it.
- [ ] **P3-13** [UI/UX] Improve accessibility (critical accessibility defects take higher priority). Use native links/buttons for clickable cards; verify dialog semantics, focus trap/restore and Escape.
- [ ] **P3-14** [UI/UX] Evaluate light/dark themes.
- [ ] **P3-15** [UI/UX] Consider subtle animations and transitions.
- [ ] **P3-16** [Frontend] Consider automatic retries only for safe/idempotent operations.
- [ ] **P3-17** [Frontend] Centralize duplicated error-handling logic.
- [ ] **P3-18** [Tests] Standardize test names and helpers as needed.
- [ ] **P3-19** [Tests] Improve ESLint and code formatting configuration.
- [ ] **P3-20** [Tech debt] Decompose large React components and extract custom hooks where justified.
- [ ] **P3-21** [Tech debt] Review large backend endpoints and extract business logic where justified.
- [ ] **P3-22** [Tech debt] Remove unused code, styles and comments.
- [ ] **P3-23** [Tech debt] Standardize file, component and function naming.
- [ ] **P3-24** [Tech debt] Review EF Core query performance.
- [ ] **P3-25** [Tech debt] Maintain dependencies.
- [ ] **P3-26** [Privacy] Automate data-rights request handling if warranted.
- [ ] **P3-27** [Product] Add FAQ and short usage instructions.
- [ ] **P3-28** [Product] Consider an About page with application version/build identifier, user-facing release notes, curated planned improvements (not internal security tasks or promised dates), and contact/feedback links. Reuse P2-10 version metadata and the contact channel from P0-16. On 12 December agreed to defer a public roadmap in favor of P0; a small static React view is sufficient initially if implemented, without dates or database/admin infrastructure.

- [ ] **P3-29** [UI/UX] Correct Polish pluralization of set counts (e.g. `1 seria`, `2 serie`, `5 serii`).
- [ ] **P3-30** [Maintenance] Define retention and safe scheduled cleanup for discarded workouts; evaluate a shared idempotent cleanup mechanism for P3-01/02 and discarded sessions, with cascade verification (P1-09), race handling and retention policy.

## Completed foundations (not included in open count)

- Backend (.NET 10) on Azure B1 with Always On, Azure SQL, Managed Identity, 100 seeded system exercises.
- React frontend, custom domain https://gymassistant.pl/, HTTPS and redirects (reported working 23 November).
- GitHub Actions CI and automated frontend/backend deployment (backend CD confirmed by owner on 24 November).
- Registration/login, JWT and refresh rotation, password reset, workout lifecycle and exercise history. Email confirmation and resend implemented 7 December; all 124 existing integration tests passed and both deployment workflows succeeded. Feature-specific acceptance remains open above. On 8 December CI passed 128/128 tests, including four Data Protection scenarios; both deployment workflows succeeded. Owner completed a real workout on production and confirmed activation/password reset after full container replacement. 9 December: owner reports 141/141 local tests after 13 additional auth tests; production session expiry/recovery and reset acceptance verified.

See [ROADMAP.md](ROADMAP.md) for release gates and [DEPLOYMENT.md](DEPLOYMENT.md) for current infrastructure and cost controls, [CHANGELOG.md](CHANGELOG.md) for historical development notes and [Authentication.md](Authentication.md), [Api.md](Api.md) for implementation details.
