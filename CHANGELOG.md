# GymAssistant — historical development notes

## 23–29 December 2026

- `8e4e3c0` and `0448d3b`: enforce current legal-document versions and acceptance dates through the backend authorization policy; preserve JWT-only access to the acceptance and identity endpoints and normal authentication/recovery flows. Return HTTP 403 with code `LEGAL_DOCUMENTS_ACCEPTANCE_REQUIRED` for the failed legal requirement; unauthenticated requests remain 401.
- Refactor frontend request handling into `fetchWithAuth` and `fetchApi`; inspect the final response including retries, clone the response before parsing, and dispatch an event handled by AppLayout. Redirect to document acceptance with the current URL as returnTo, then return using history replacement. Do not automatically replay blocked writes.
- Twelve authorization test cases cover missing JWT, current documents, missing acknowledgements/dates, outdated versions and access restored after acceptance with the same JWT. Owner reports 210 local tests and successful manual redirect/return, browser Back, concurrent 403 responses, page refresh and missing-access-token recovery including 401 → refresh → 403.
- CI #62 (52511094981), frontend #53 (52511095054) and backend #36 (52511095211) succeeded for merge `b08a57c`. Production smoke check of this change is not yet reported. Technical enforcement is implemented; broader P0-15 legal/operational review and production acceptance remain open. Redirecting from active workout screens can lose unsaved component state; track this in workout UX/reliability work. No legal sign-off.

## 21 December 2026

- Remove Notes properties from WorkoutTemplate and WorkoutSession and drop both nullable columns via `20261221162949_RemoveWorkoutNotes`. Owner reports no stored notes before removal, 198/198 local tests, backend deployed before production SQL migration and preliminary successful smoke check. No independent CI/deployment or production database verification in this documentation update.
- Close technical P0-21; consolidated legal-document alignment and historical backup/restore review remain open under P0-13/15/16. No dedicated legacy-field regression tests added. Backlog: 9 of 141 complete, 132 open (17 P0, 29 P1, 54 P2, 32 P3).

## 19 December 2026

- `301fe07`: previous workout history in active exercise view, collapsible ordered sets, per-exercise cache, stale-response protection and shared Polish date formatter. Owner reports demo/build success and successful deployment; real workout acceptance pending.
- `2875e5d`: remove free-text notes from template create/edit/read contracts, session list response and React UI; adjust existing tests. Database schema unchanged. CI and both Azure deployments succeeded; owner verified creating a template on production without notes. Existing data cleanup, backup/legal review and regression tests remain P0-21.
- Add P2-56 consistent Back navigation and P3-32 conditional notes restoration. Close P2-12; P2-22 remains pending production workout acceptance.

## 17 December 2026

- `5e0d94b`: workout finish confirmation; remaining removal confirmation acceptance tracked in P1-30.
- `bd9d409`: migrate integration suite from SQLite to SQL Server using Testcontainers; remaining migration acceptance tracked in P1-25.

## 16 December 2026

- `27eb69e`: lastTraining endpoint with integration coverage for ownership, completed/non-discarded history and empty result; owner reports 197/197 tests.

## 15 December 2026

- `dbd9e73`, `1e35f8d`: existing-user legal document acceptance frontend flow, authenticated endpoint, login/refresh status flags and integration coverage. Owner reports production flow verified after deployment fix. Domain API enforcement remains open.

## 13 December 2026

- `f4ed4e2`: require both legal-document acknowledgements and exact v1.0 versions in registration; persist server-generated UTC dates and version strings in four nullable user columns. Eight new integration cases; owner reports 149/149 locally.
- `c7d7df6`: public /terms and /privacy-policy pages, shared Markdown renderer, required registration checkboxes and legal-document links.
- Applied reviewed transactional SQL delta with XACT_ABORT ON from CreatedAt migration to `20261213125754_AddLegalDocumentAcceptanceToUsers` before deployment. Owner verified all four columns and EF history; logout/login worked with the existing backend. No legacy acceptance backfill.
- `94e1b72`: add LocalDB-only account-deletion dry run with placeholder UserId and rollback. Verified production FK inventory; missing Exercise owner FK and template/session NO_ACTION relationship noted. Local test removed nine owned dependent records and zero unrelated dependent records in the fixture; rollback restored basic rows. No production deletion.
- `1033149`: finalize published retention wording: weekly review after 30 days for eligible unconfirmed accounts and expired/revoked refresh tokens (earlier event); individual handling of legacy/training-data accounts; seven-day PITR and erasure replay before restored service is reopened. Two legacy unconfirmed accounts have training data, no production rows qualified under the dated cleanup queries. Manual execution and secure deletion ledger remain open.
- Contact alias and infrastructure/retention checks recorded in `9a13a13`; reproduced registration SMTP outage recorded in `86a8561`. MFA/SMTP compatibility, rights handling, export, production-safe deletion and legal assessment remain open.
- CI run 49134199825 initially failed at 148/149 on EmailConfirmation_ShouldHandleConcurrentRequests (one HTTP 500); rerun succeeded. Backend deployment 49134199886 and frontend deployment 49134199887 succeeded for `1033149`. Deploy workflows ran independently of CI; gating is a follow-up. Owner reports app appears to work; full production registration, activation and persisted acknowledgement acceptance not yet explicitly verified.
- No additional backlog item closed; 7 of 133 tracked tasks complete, 126 open (14 P0, 28 P1, 54 P2, 30 P3). P0-15 is implemented/deployed in part, not legal or operational sign-off.

## 12 December 2026

- Applied the reviewed, transactional EF Core SQL delta for `CreatedAt` manually on production before pushing/deploying the pending commits. Prior migration history checked; new account stored a UTC timestamp and legacy accounts remained NULL (owner report).
- GitHub Actions CI and both Azure deployments succeeded for `b0afefb` (CI run 48964583674, backend 48964583692, frontend 48964583681).
- Agreed to retain manual SQL migrations and manual smoke checks at current scale. Closed P1-15; staging and automated smoke checks deferred (P2-08). Public roadmap deferred (P3-28); P0 takes priority. 6 of 133 tasks complete, 127 open (15 P0, 28 P1, 54 P2, 30 P3).
- Owner accepted P0-17 after successful demo testing and no observed issues during the 11 December production workout; no targeted decimal retest during that workout. Broader regression remains P2-40. Demonstrated P0-18 blocked GET showing error/retry without edit/save controls, followed by successful retry on demo. P0-18 remains open for remaining safety checks. 7 of 133 tasks complete, 126 open (14 P0, 28 P1, 54 P2, 30 P3).

## 11 December 2026

- `cac7439`: workout-session setup reads JSON error response instead of raw text; non-string/malformed response handling remains P1-21.
- `e9d6dcc`: template edit GET failure now sets error text and status; stale failure state updates bypass the effect guard and debug logging remains. P0-18 acceptance remains open.
- `b0afefb`: added nullable `ApplicationUser.CreatedAt` initialized with `DateTime.UtcNow`, EF model mapping, migration and snapshot. SQL Server datetime2 column has no database default and existing accounts are not backfilled. Owner reports 141/141 local integration tests; no new tests added in these three commits. Deployment completed on 12 December.

## 10 December 2026

- Triaged static review findings (`c0de2e0`); 133 tracked tasks, 128 open (15 P0, 29 P1, 54 P2, 30 P3).
- Fixed decimal weight entry (`4f7e359`): extracted WorkoutSessionSetRow, string drafts, blur-time decimal normalization and numeric validation. Owner reports local behavior works.
- Protected template editing from failed initial GET (`282ed4c`): explicit loading/error/success states, retry, stale-response cleanup and loaded-ID submit/render guards. Owner reports local behavior appears correct.
- CI and both Azure deployments succeeded for both code commits. Production smoke tests and complete regression acceptance remain pending; P0-17/18 stay open.
- Investigated multiple historical active sessions in local SQL database. October dates precede the 3 November sequential guard (`fe58897`); no current finish regression established. Concurrency, duplicate reconciliation and filtered unique index remain P1-07.

## 9 December 2026

- Verified production natural JWT expiry (401 → refresh 200 → retry 200) and replacement cookie; closed P0-02. Refresh took 8.16 s; retry GET 2.36 s. First login reported immediate; P1-12 remains open for intermittent latency.
- Production reset manual acceptance and expired-token integration test (`7fffdc5`); CI and both deployments succeeded. Closed P0-03; actionable error UX remains P1-20/21.
- Added dedicated email confirmation provider with explicit 24-hour lifetime and independent options plus 12 auth tests (`4d5f442`). Owner reports 141/141 local tests (+13 today); CI and frontend deployment succeeded, backend deployment pending verification. Old confirmation links require resend. P0-04 remains open for account timestamp, frontend handling and production acceptance.
- Recognized live early access with real user data; prioritize tracking model and historical-data migration design before wider promotion (P2-16, no priority/ID change). 5 of 130 tasks complete, 125 open (13 P0, 29 P1, 53 P2, 30 P3).

## 8 December 2026

- Added structured login timing diagnostics (`75cfb51`); measured 1345 ms afternoon, 7081 ms during container replacement (6296 ms password verification), and 685 ms afterward (333 ms password verification). Morning 23.06 s browser login remains unexplained; P1-12 stays open.
- Added four DataProtectionTests cases (`9452720`) for email confirmation and password reset with retained/deleted keys across separate test hosts; CI run 48107881375 passed 128/128, and frontend/backend deployments succeeded.
- Verified Azure's existing persistent key directory and both pre-restart links after complete old-container termination. First attempt was inconclusive because the old host could still handle requests. P0-08 awaits the next natural redeploy and residual risk acceptance; no production provider change.
- First real production workout by owner: 77 minutes, six exercises, 17 sets. Core workout flow passed; intermittent muscle-group loading, accidental finish risk and a suspected set-input discrepancy recorded. See [report](PRODUCTION-WORKOUT-2026-12-08.md).
- Added seven backlog IDs and extended existing acceptance criteria. No task closed prematurely: 3 of 130 tracked tasks complete, 127 open (15 P0, 29 P1, 53 P2, 30 P3).

## 25 November 2026

- Reproduced production SQL connection timeout (-2, 12,010 ms post-login) and observed recurring pause/resume operations. Changed Azure SQL to Basic (5 DTU, 2 GB, USD 4.90/month estimated); first login succeeded in 776 ms. Post-idle verification remains pending (P1-12).
- Retained existing EF Core retry configuration; no global timeout retry or connection timeout change.
- Added global exception handling, sanitized ProblemDetails and console trace scopes. Local browser and log checks passed; added ExceptionHandlingTests using WithWebHostBuilder and ThrowingAccessTokenService; owner reported test passed. Commit `927a1a7`. Production deployment verification and removal of temporary Development-only test endpoint remain pending.
- Existing EUR 20 budget remains configured. No backlog tasks closed today pending outstanding verification.

## 24 November 2026

### Evening SQL connection investigation

- Reproduced production login failures after idle time: two HTTP 500 responses, then successful login with 5.76 s server wait. App Service logs confirmed SqlClient connection timeout (-2) during SQL post-login (14,004 ms); SQL auto-resume remains an unconfirmed hypothesis.
- Confirmed EnableRetryOnFailure exists in Program.cs. Promoted P1-12 to P0 without changing its stable ID. Planned controlled Connect Timeout=60 test and cold/warm comparison, with database-state and retry verification. No code, Azure tier or billing configuration changed.
- Backlog remains 123 tracked tasks, 2 completed and 121 open; open P0 count is now 16, P1 count 26.

### Production deployment and cost controls

- Reproduced refresh failure with cross-site Azure API hostname; migrated App Service from F1 to B1 (one Linux instance), enabled Always On and configured `api.gymassistant.pl` using OVHcloud CNAME/TXT and Azure-managed SNI TLS.
- Updated frontend CI build URL to the custom API domain; unauthenticated exercise GET returned 401 over HTTPS. Production refresh returned 200 with `Sec-Fetch-Site: same-site`; repeated recovery and logout/reload passed. Kept `SameSite.Strict`. Natural JWT expiry and explicit rotation verification remain open (P0-02).
- Configured and verified subscription-wide EUR 20 monthly budget with actual 50/80/100% and forecast 100% email alerts; verified SQL free-offer auto-pause and disabled paid overage, and default payment method presence. No payment details recorded. Completed P0-12 and P1-11; 121 of 123 tasks remain open.
- Extended backlog P2-10 with version/build SHA display and P3-28 with an About page; no new task IDs.

### Earlier planning session

- Reorganized active backlog into 123 tasks across P0–P3, scoped to 1.X. See [todo.md](todo.md) for current priorities.
- At the start of the session, owner confirmed backend was on Azure F1 and GitHub Actions backend deployment was configured.
- Frontend and custom domain https://gymassistant.pl/ reported working on 23 November. At that point production refresh and email delivery remained unverified.

## Historical snapshot (through 21 November 2026)

The following is the previous TODO preserved verbatim for traceability. Status, open tasks and future roadmap below are historical, not the current backlog; refer to todo.md for current decisions. No later major features were added to the active backlog.

# GymAssistant TODO

The core authentication flow is implemented: public registration, login, persisted refresh tokens, refresh-token rotation, centralized frontend `401 -> refresh -> retry once`, startup session recovery and server-side logout/revocation.

Registration is now end-to-end: ASP.NET Core Identity enforces unique email addresses and the configured password policy, the frontend has a `/register` page with password confirmation and validation-error display, successful registration reuses the existing `login()` flow for automatic sign-in, and login/register pages link to each other.

Configuration cleanup for the current auth/frontend flow is also complete: the frontend API base URL is centralized through `VITE_API_URL`, refresh-token lifetime is configured and validated through `RefreshTokenOptions`, the credential-enabled CORS origin is read from backend configuration, and OpenAPI plus Scalar are mapped in Development for manual API testing.

System/private exercise ownership is now enforced: normal users create and edit only their own private exercises, `IsSystem` is not accepted from create/edit requests, and SQL Server enforces valid `IsSystem` / `OwnerUserId` combinations through a check constraint. The frontend marks system exercises with a `System` badge in both the exercise picker and the main exercise list, and system exercise details are presented in a read-only mode without an edit action.

Backend integration testing is bootstrapped with xUnit and `WebApplicationFactory`. The test host replaces the normal SQL Server `AppDbContext` configuration with SQLite in-memory and creates the schema for the test host. Current exercise coverage verifies unauthenticated `401 Unauthorized`, two-user private-exercise isolation, visibility of the current user's private exercises together with system exercises, ownership and `IsSystem = false` when creating a private exercise, `400 Bad Request` for an empty exercise name, successful editing of the current user's private exercise including muscle-group changes, blocked edits of another user's or a system exercise with persisted data verified unchanged, muscle-group patch behavior without duplicate relations and with only missing relations added, system-exercise history filtered to the authenticated user's workout sessions, and `404 Not Found` when requesting history for another user's private exercise. Authenticated cases use real JWT bearer tokens generated for Identity users created by the test setup. Reusable `TestHelpers` now centralize common user creation, client authorization, private/system exercise setup (including muscle groups) and workout-template setup so individual tests stay focused on behavior. Workout-template integration tests now cover create validation and ownership, list/detail user isolation, order normalization and successful PATCH behavior. PATCH tests also cover empty title, empty exercises, another user's private exercise, duplicate exercises, non-positive planned sets, adding a system exercise, a missing template id, and blocked access to another user's template with persisted data verified unchanged.

Workout-session integration coverage now includes GET list/detail, owned and non-owned requests, session creation and validation, set PATCH (including finished-session blocking), finish success/idempotency, exercise POST (valid/invalid, duplicate and ownership cases) and DELETE (removal, cascade deletion, order renumbering, ownership and lifecycle rules). Details GET also returns `StartedAt` and `FinishedAt` and replaces the removed backend `/summary` endpoint; the React summary view still exists. The workout-session test file is organized by GET, POST, PATCH and DELETE. Final suite execution should be rerun locally after removal of stale summary tests.

Frontend update (13 October 2026): the active workout session uses a compact four-column set layout, numeric mobile keyboards, a contextual exercise-delete dropdown and horizontal swipe between exercises. Swipe is limited to the exercise header/card area and ignores predominantly vertical movement. Gesture-origin filtering, touch cancellation/multitouch handling and real-device verification are still outstanding.

Frontend update (15 October 2026): active-workout write operations and exercise navigation now share a component-local `isSavingRef` guard with `isSaving` used to disable interactive controls. `saveCurrentExerciseIfDirty()` saves an edited exercise before switching to another exercise or adding a new one. Finishing uses `Promise.allSettled()` to remove successful exercise IDs from `dirtyIds`, retain failed ones for retry, and avoid calling `/finish` until the exercise writes succeed. After a successful finish, React navigates to `/workout-sessions/:id/summary`, which uses the existing session-details GET. Manual DevTools throttling (200 kb/s, 5000 ms latency) confirmed disabled UI during PATCH/DELETE and no duplicate PATCH on repeated navigation clicks; explicit failure-path tests and the full build/test suite are still pending.

Frontend update (16 October 2026): the active workout screen now displays errors for failed exercise PATCH/POST/DELETE, finish operations and session GET requests instead of reporting failures only in the console. Failed writes do not advance exercise navigation or finish the workout, and unsuccessful exercise saves remain marked dirty for retry. A manual session refresh action reloads backend state, asks for confirmation before discarding locally edited sets, and clears dirty IDs only after a successful GET. Initial loading failures offer retry, and empty-session fallback UI offers refresh/navigation. This is a manual recovery path, not offline caching or automatic conflict resolution; failure and production-build verification remain part of release QA.

Frontend update (28 October 2026): exercise create/edit/read-only modals received UI spacing and alignment improvements, consistent action-button layout, and optional history navigation from the shared `ExerciseForm`. Create/edit modals lock background vertical scrolling while open, restoring the previous value in effect cleanup. The shared form now uses `isSavingRef` to prevent rapid duplicate submits and `isSaving` to disable save, close and history buttons during submission. Manual mobile checks covered the modal and scroll behavior; automated frontend tests and robust network-error handling remain outstanding. The modal CSS has since been updated to use `max-width: 400px` and `max-height: 90dvh`; scroll access was manually checked at narrow viewport heights on 6 November 2026.

Frontend/backend update (3 November 2026): workout sessions now have nullable `DiscardedAt`, with a database migration and mutually exclusive active/finished/discarded lifecycle checks in the API. The start-workout page checks `GET /api/workout-sessions/active`, allows resuming the existing workout, and confirms discard through `POST /api/workout-sessions/{sessionId}/discard`; the backend rejects creating another active session (`409`) and blocks editing/finishing discarded sessions. Completed workout lists and exercise history exclude discarded and active sessions. Integration tests cover active lookup, discard ownership/idempotency, blocked writes and creating after discard. The exercise-history assertion was subsequently corrected (100 backend tests passed locally on 3 November 2026). Backend `dotnet test` passed locally again on 11 November 2026 (user reported); frontend production build and final manual end-to-end verification remain pending. A filtered unique SQL Server index may later be needed to enforce one active session against concurrent POST requests.

Frontend UI update (6 November 2026): login and registration now use a shared `.auth-page` layout; the main menu prioritizes the start-workout action; the exercise library uses shared `.page-header`, `.page-title` and `.back-button` styles. Exercise create/edit/read-only dialogs now share `.modal-header`, `.modal-title`, `.modal-body` and `.modal-component` styling; the muscle-group checkbox grid and action spacing were refined. Manual responsive checks verified modal scrolling at 375 × 400 and 375 × 600 viewports. This completes a UI pass for the exercise section, not the app-wide consistency task; other views still require review.

Frontend UI update (7 November 2026): workout-template list/detail screens received responsive layout adjustments, and the template detail description is clamped to four lines until expanded. The workout-template edit screen now uses a height-constrained flex layout with independently scrollable form content and an always-visible Save action. It renders only exercises selected for the template, uses the existing `ExercisePickerModal` to select library exercises and `CreateExerciseModal` to create and immediately add a new one, and coordinates modal visibility through a single `ActiveModal` union state. Each selected exercise has explicit remove and planned-set controls (minimum one set); picker selection checks for duplicate exercise IDs. No new backend endpoint or integration test was added for this UI refactor. Remaining work: bring template creation to the same selection flow; consider large-library favorites, picker loading/error feedback, template PATCH submission guards and narrow-screen/mobile keyboard verification. Search/filtering and open-only picker fetch have since been implemented.

Authentication update (9 November 2026): implemented public `POST /api/auth/forgot-password` and `POST /api/auth/reset-password` using ASP.NET Core Identity token providers, `IEmailSender` / MailKit SMTP, `SmtpOptions` and development Mailpit. React now includes `/forgot-password` and `/reset-password` pages, email links and password requirements. The happy path was manually verified end-to-end; integration tests now cover several negative cases, while production delivery and additional coverage remain open. Mailpit is local-only, not a production mail provider.

Frontend update (12 November 2026, v1.1 in progress): the active workout UI has been split into an exercise list in `WorkoutSessionPage` and a separate `WorkoutSessionExerciseDetails` component for entering sets, weights and repetitions. Selection is tracked by `selectedExerciseId`, and the selected exercise is derived from the parent session state rather than duplicated. The parent still owns `session`, `dirtyIds`, the save-in-flight guard and API writes; the details component updates sets through `setSession` and reports edits through `onExerciseChanged`. Returning from details calls the parent's dirty-only PATCH flow, keeping the details view open on save failure. The exercise list exposes add/remove actions (last exercise cannot be deleted by backend rule), while session finish and refresh are shown on the list rather than in details. JSX/CSS for both views was adjusted using scoped workout selectors to avoid changing shared styles. **Not complete:** horizontal swipe navigation was removed during this refactor and must be restored or deliberately replaced; PATCH/error-path behavior, mobile scrolling and full regression checks still need verification. Existing descriptions of swipe and the earlier single-screen workout layout refer to the pre-refactor implementation. No backend endpoint or data-model change was required.

Frontend update (14 November 2026): the exercise-history page now renders sets, repetitions and weights for completed workouts and lets users expand a workout to view its full exercise list and per-exercise set counts, highlighting the selected exercise. Details are loaded through the existing `GET /api/workout-sessions/{id}` endpoint on demand and cached in a component-local `Map`, avoiding repeated GETs when reopening a session. A `useRef` request guard and `isFetchingSession` disable details buttons while fetching; per-session error feedback handles HTTP errors and caught exceptions, with retry available through the same Show details action. No backend endpoint or data-model change was required. Remaining polish: improve set-value formatting (especially `null`), tidy the history layout, check loading/empty/error navigation states, and verify failure and narrow-screen behavior.

Frontend QA note (16 November 2026; locally tested, not yet confirmed committed): a `beforeunload` listener conditioned on `dirtyIds.length > 0` warns about unsaved edits on page reload or tab close. Manual checks confirmed a warning for F5 and tab close with dirty edits and no warning for F5 when there are no dirty edits. Modern browsers show their own localized/generic dialog; custom `window.confirm()` inside `beforeunload` is blocked. This is not complete route-leave protection: the app currently uses declarative `BrowserRouter`/`Routes`, and same-document navigation (including browser Back) is not guarded by `beforeunload`. A possible follow-up is migration to `createBrowserRouter`/`RouterProvider` and `useBlocker`, with auth/navigation regression tests. No router migration or SPA-blocker implementation was completed during this session. Verify the local implementation is committed before marking it as repository-implemented.

Deployment update (21 November 2026): .NET 10 backend manually deployed to Azure App Service Linux Free F1 (`gymassistant-api`) and Azure SQL Database (`GymAssistantDb`, Serverless Free Offer, Poland Central) created with overage billing disabled. System-assigned Managed Identity was enabled for App Service and granted `db_datareader`/`db_datawriter` inside the database. Eight EF Core migrations were run through an idempotent SQL script in SSMS; the existing `Data/Seed/system-exercises.sql` populated 100 system exercises. A new migration configures `WorkoutSessionSet.Weight` as `decimal(8,2)`. Production app settings include `ASPNETCORE_ENVIRONMENT`, JWT signing key, and an Azure SQL connection string without a SQL password. API smoke tests confirmed 401 for unauthenticated exercises, then successful registration (200 after a post-login SQL connection timeout), login and authenticated exercise GET. EF Core `EnableRetryOnFailure()` was added and a ZIP redeploy initiated; confirm the updated deployment completed and retest. No frontend hosting, production SMTP or full end-to-end workout smoke test yet. Temporary cafe-IP SQL firewall access needs removal/confirmation; a publish artifact mistakenly included `appsettings.Development.json`, so future deployments must exclude it and verify that it has no secrets.

CI update (18 November 2026): GitHub Actions build/test workflow for backend and frontend was added and reported green; the frontend production build surfaced TypeScript issues that were corrected. Automated Azure CD is still pending.

## Roadmap

### Must-have — before first public release (v1.0)

#### Error handling and data safety
- [ ] Standardize user-visible API error presentation across the app and agree on a backend error response contract (active workout GET/PATCH/POST/DELETE/finish feedback is implemented).
- [ ] Complete failure-path verification for PATCH/POST/DELETE/finish and session refresh, including network failures and HTTP errors; active-workout guards and retry behavior are implemented.
- [ ] Complete unsaved-changes protection for the active workout when `dirtyIds.length > 0`: the `beforeunload` warning was implemented and manually validated locally on 16 November 2026 for F5/tab close (not yet confirmed committed); React Router in-app navigation and browser Back within the SPA remain unprotected. Keep the existing save-on-return/finish flow; no autosave or offline persistence for v1.0. Evaluate `createBrowserRouter`/`RouterProvider` + `useBlocker` as a small separate router migration, then regression-test protected routes, login, navigation and save flow.
- [ ] Review the PATCH edge case where a set ID belongs to another workout-session exercise.
- [ ] Consider a SQL Server filtered unique index for one active workout per user to protect against concurrent creation requests.

#### UI/UX consistency
- [ ] Unify buttons, forms, modals, spacing and feedback patterns across screens.
- [ ] Bring template creation onto the shared exercise picker flow and improve selection visibility for large catalogs. The shared ExercisePickerModal now has client-side name search, empty results and a fixed-height scrollable list.
- [ ] Add template-editor save-in-flight protection and user-visible request/network error handling; validate mobile scrolling and keyboard behavior.
- [ ] Make loading, saving and disabled states consistent.
- [ ] After restoring swipe in the v1.1 exercise-list/details flow, ignore gestures starting on inputs/buttons and handle touch cancellation and multitouch.
- [ ] Verify set editing, exercise-list add/remove, return-to-list PATCH/error handling and responsive layout on a physical mobile device; verify swipe again after its restoration.

#### Authentication and release quality
- [ ] Complete remaining authentication integration coverage: logout, refresh rotation, expired/revoked token rejection, unauthorized access, and outstanding reset-password negative cases (e.g. expired token, password policy and missing fields). `AuthEndpointsTests` already covers register/login, forgot-password and reset-password success, invalid/reused reset tokens, and refresh-token revocation, using `FakeEmailSender`.
- [ ] Prepare production email delivery: real SMTP provider, credentials stored outside source control, TLS/STARTTLS, delivery-failure behavior, rate limits and logging that does not expose tokens.
- [ ] Standardize password-reset error responses; distinguish password-policy failures from invalid tokens and show actionable feedback in React. Duplicate password-reset submissions are already guarded in the frontend.
- [ ] Verify the frontend production build (`npm run build`) and complete final end-to-end smoke tests (registration/login/reset/logout, exercise/template creation, workout start/resume/discard/finish and history). User reported `dotnet test` passing locally on 11 November 2026; no frontend build result has been confirmed.
- [ ] Clean up temporary authentication/debug behavior and review access-token storage (`localStorage` is not a production decision).
- [x] Seed initial 100 system exercises in Azure SQL using the existing versioned `Data/Seed/system-exercises.sql` (21 November 2026). Document an ongoing update/versioning strategy before later catalog changes.
- [ ] Reset development/demo data before the public release.

#### Azure deployment
- [x] Create Azure Resource Group, deploy .NET 10 backend on App Service Free F1, and create Azure SQL Database Free Offer (21 November 2026).
- [x] Configure App Service system-assigned Managed Identity and Azure SQL reader/writer roles; apply eight EF Core migrations and seed 100 system exercises (21 November 2026).
- [x] Manually verify registration, login, authenticated exercise list and 401 for unauthenticated list on deployed API (21 November 2026); first registration attempt timed out during SQL post-login and succeeded after retry.
- [ ] Confirm the ZIP redeploy containing EF Core `EnableRetryOnFailure()` succeeded and retest authenticated API; assess F1/Serverless cold-start reliability before upgrading to a paid plan.
- [ ] Remove/verify removal of temporary SQL firewall allowlist entry for cafe public IP; review Azure SQL public-network access policy.
- [ ] Exclude `appsettings.Development.json` from future published ZIPs and verify no development secrets were shipped.
- [ ] Deploy React via Azure Static Web Apps; configure `VITE_API_URL`, `Frontend__Origin`, React Router fallback and production HTTPS/CORS.
- [ ] Resolve refresh-token cookie `SameSite=Strict` and cross-origin/cross-site credential behavior before release, including CSRF considerations and browser testing.
- [ ] Configure production SMTP, secure credentials and recovery-flow tests; verify budget/alerts and actual Azure service costs.
- [ ] Smoke-test the full register → login → workout → finish → history flow in the deployed environment.
- [ ] Add a public web demo URL and final deployment notes to README.

### Top priority immediately after v1.0 — workout summary redesign (v1.1)
- [ ] Redesign the existing React workout summary screen as the **highest-priority post-v1.0 UX task**. Reuse the active workout's exercise-list/details interaction pattern rather than presenting all exercise metrics in tall summary cards.
- [ ] Show a compact read-only list of exercises from the finished session; each list item should include a short, scannable summary (for example, completed sets, reps and volume, where meaningful).
- [ ] Tapping an exercise opens that exercise **within the selected historical session**, showing its saved sets, reps and weights in a read-only details view; provide a clear return path to the session exercise list. No editing or writes for finished sessions.
- [ ] Keep overall session metrics in a concise header/summary (e.g. duration, total sets, total reps), with consistent units, spacing and mobile layout. Reuse existing components carefully; prefer shared presentational pieces over coupling the read-only history view to editing/save state.
- [ ] Reuse the existing authorized `GET /api/workout-sessions/{id}` response. The separate backend `/summary` endpoint was deliberately removed in October 2026; the React `/workout-sessions/:id/summary` route remains. Do **not** reintroduce a dedicated summary endpoint unless a concrete API requirement emerges.
- [ ] Verify navigating from finished-workout history to the summary and per-exercise details, mobile scrolling, long exercise names, empty/null set values, and loading/error states.

### Nice-to-have — after v1.0 (v1.1)
- [ ] Add email confirmation for registration (v1.1): generate/send Identity email-confirmation tokens, add confirmation and resend endpoints plus frontend verification UX, require a confirmed email in login and refresh flows, and test invalid/expired tokens. Plan rollout for existing accounts (`EmailConfirmed = false`): require verification via resend flow rather than silently treating unverified addresses as confirmed. Depends on production email delivery.
- [x] Introduce separate active-session exercise list and set-entry details component, with add/remove actions on the list (12 November 2026; UI and regression verification ongoing).
- [ ] Restore or consciously replace quick swipe navigation lost in the 12 November split; keep gestures away from editable inputs and actions.
- [x] Move set-entry UI/handlers out of the large `WorkoutSessionPage`, keep parent-owned session state, `dirtyIds`, dirty-only PATCH on return and request guards (12 November 2026; manual failure-path regression checks pending).
- [ ] Allow reordering exercises in a session (drag and drop); explicitly define order persistence and reconcile frontend display order with backend-assigned order.
- [ ] Evaluate auto-appending an empty set when the last set is filled. Decide trigger rules, persistence semantics and how to avoid accidental extra sets before implementing; retain manual add until validated.
- [ ] Add a clear completion indicator to the active-session exercise list when all sets for an exercise are filled (for example a checkmark plus a subtle completed-state accent). Derive the state from the current frontend session data; do not rely on color alone and avoid adding backend state unless a concrete need appears.
- [ ] Organize CSS by responsibility (global tokens/base layout, shared components, auth and workout-specific styles), reduce duplicated selectors and remove cross-feature dependencies such as `.templates-page` outside templates. Do this as a separate regression-tested refactor.
- [x] Implement expandable exercise history with per-workout sets, dates, weights/repetitions, on-demand session details, per-page cache and guarded loading/error states (14 November 2026).
- [ ] Polish exercise-history presentation (clearer set columns, `null` values and spacing), preserve navigation on empty/error states, and verify error/retry plus mobile behavior.
- [ ] Show the last recorded sets for the same exercise on the active workout card; optionally allow copying previous values.
- [x] Add GitHub Actions CI (build + tests), confirmed green on 18 November 2026.
- [ ] Add automated Azure deployment (CD) after manual deployment and full production verification.
- [ ] Extend integration coverage for remaining exercise/template and ownership edge cases.
- [ ] Introduce explicit test-data isolation/reset for the growing integration suite.
- [ ] Add frontend tests/E2E for the main workout flow.
- [ ] Optionally improve logout behavior when the backend cannot be reached.
- [ ] Decide whether duplicate exercises should remain forbidden within a single workout session (currently rejected).

### Future — larger product features (v2.0+)
- [ ] Trainer mode: trainer/trainee roles, assigning workout plans and reviewing trainee sessions.
- [ ] Workout plan sharing: private/public sharing and importing/copying plans.
- [ ] Progress charts: weight and volume trends, personal records and weekly/monthly statistics.

### Completed milestones
- [x] Deploy .NET 10 API and Azure SQL with Entra Managed Identity, eight EF migrations, seed 100 system exercises and verify registration/login/authenticated exercise GET (21 November 2026; frontend and remaining release checks pending).
- [x] Add GitHub Actions CI and correct TypeScript production-build errors (18 November 2026).
- [x] Add expandable exercise-history session details with local `Map` cache, guarded requests, per-session error feedback and scoped styling (14 November 2026).
- [x] Split active workout into selectable exercise list and separate set-entry details view, with scoped styling and parent-controlled save-on-return (12 November 2026; swipe restoration and regression QA remain open).
- [x] Improve the start-workout and select-template mobile UI, use accessible `Link` cards to select a plan, and align session setup cards with workout-template edit cards (11 November 2026).
- [x] Add ExercisePickerModal client-side search, empty-result messaging, open-only loading and a stable scrollable picker layout (11 November 2026).
- [x] Update workout-session setup with shared add-exercise handling, duplicate checks, and guarded POST submission with error display (11 November 2026).
- [x] Reorganize active workout mobile layout into a persistent header, scrollable set-entry area, and visible navigation/add/finish actions; further polish and regression smoke tests remain (11 November 2026).
- [x] Add authentication integration coverage for register/login, forgot/reset password and successful reset-token invalidation/revocation using FakeEmailSender (10 November 2026); other auth coverage remains outstanding.
- [x] Implement local password-reset flow with MailKit, Identity token generation/verification, Mailpit and two React pages; manually verify successful reset (9 November 2026). Production email and additional automated edge-case tests remain open.
- [x] Refactor workout-template editing to show selected exercises only, add the exercise picker/create flow, and keep the save action visible with a scrollable form (7 November 2026).
- [x] Add active workout resume/discard flow, nullable `DiscardedAt` migration, active-session creation guard and lifecycle restrictions.
- [x] Filter completed-workout lists and exercise history to finished, non-discarded sessions, add lifecycle integration scenarios, and correct the exercise-history assertion.
- [x] Improve exercise create/edit modal layout, action consistency, background scroll locking and duplicate-submit prevention.
- [x] Unify login/registration page spacing, main-menu action priority, exercise page headers and exercise dialog layout (6 November 2026).
- [x] Add active-workout request error messages, manual backend session refresh with unsaved-change confirmation, and GET retry/empty-session fallback UI.
- [x] Consolidate workout-session details and summary data into `GET /api/workout-sessions/{id}`; remove the unused backend summary endpoint and tests.
- [x] Enforce finished-session immutability in exercise PATCH/POST/DELETE, and cover finish idempotency.
- [x] Add exercise POST/DELETE integration tests for the core success, validation, ordering and access-control cases.
- [x] Improve the active workout-session set layout and add a compact exercise-delete menu.
- [x] Implement initial horizontal swipe navigation between workout-session exercises (historical milestone; removed by the 12 November 2026 refactor, restoration tracked under v1.1).
- [x] Prevent overlapping active-workout write operations and rapid exercise-navigation requests using `isSavingRef`; disable relevant controls with `isSaving`.
- [x] Keep `markExerciseDirty()` calls outside `setSession()` updater callbacks and avoid duplicate dirty marking.

See [Authentication.md](Authentication.md) for the authentication and authorization design, [README.md](README.md) for project status and [Api.md](Api.md) for the HTTP API.
