# GymAssistant — 1.X roadmap

Updated: 21 December 2026. This is a release-direction document, not a second backlog. [todo.md](todo.md) is authoritative for task IDs, priorities and completion counts. No fixed dates or commitments beyond 1.X.

On 19 December `301fe07` and `2875e5d` delivered previous-workout history and removed free-text workout notes. CI and both deployments succeeded for `2875e5d`; owner verified template creation on production. On 21 December both Notes entity properties and database columns were removed; owner reports 198/198 local tests, production migration after backend deployment and preliminary working application. P0-21 technical scope is closed; legal alignment and historical backup review remain under P0-13/15/16. Production workout acceptance remains open. No broader release gate is closed by these changes.

## Current baseline — live early access, not broadly promoted

.NET 10 API, React frontend, Azure hosting, CI/CD, 100 seeded exercises, registration/login/refresh/logout, locally tested password reset, workout templates, active workout lifecycle and history are implemented. Global unexpected-error handling is committed. Production SMTP was configured and real password reset succeeded on 1 December (owner report). Email confirmation, resend, login/refresh gating and concurrent activation handling were implemented on 7 December. CI #32 passed all 124 existing integration tests; backend and frontend deployment workflows succeeded for `b29f55c`. On 8 December CI passed 128/128 integration tests and both deployments succeeded for `9452720`. Production activation/reset after container replacement passed; verify at next natural deployment. First full owner workout completed (77 minutes, six exercises, 17 sets), with UX issues and a suspected input discrepancy to investigate. On 9 December production natural JWT expiry/retry and replacement refresh cookie were verified; password reset manual acceptance and expired-token integration test completed P0-02/03. Dedicated 24-hour email confirmation provider and 12 confirmation-related tests committed in `4d5f442`; owner reports 141/141 local tests, CI and frontend deployment succeeded; backend deployment pending verification. On 11 December `b0afefb` added nullable UTC account CreatedAt; `cac7439` and `e9d6dcc` changed frontend error handling for workout setup and template GET respectively. CI and both deployments succeeded for `b0afefb`; owner verified production migration and new-account timestamp on 12 December while legacy accounts remain NULL. Manual reviewed SQL migration strategy is established (P1-15 closed); automation deferred. Frontend error handling, post-deploy activation acceptance, existing-account transition and failure/abuse protection remain open. Real early-access training data already exists (owner and family member). Deployment and production verification are distinct from implementation. On 10 December decimal weight input and failed template-load editing protections were implemented (`4f7e359`, `282ed4c`); CI and both deployments succeeded for both. P0-17 accepted on 12 December by owner following successful demo testing and no observed production workout issues on 11 December (no targeted decimal retest during that workout); broader regression coverage remains P2-40. P0-18 demo blocked-GET and retry behavior verified on 12 December; stale-response and persistence checks and production acceptance remain open. Historical local active-session duplicates were investigated; concurrency and safe reconciliation remain P1-07.

On 13 December, registration terms/privacy acknowledgement v1.0 was deployed (`f4ed4e2`, `c7d7df6`, `1033149`): public documents, backend version validation and four nullable acceptance fields. Production SQL delta verified before deployment; owner reports 149/149 local tests (+8). All three workflows succeeded after a CI rerun; intermittent confirmation-concurrency HTTP 500 remains unresolved (P0-04). LocalDB account deletion dry run (`94e1b72`) verified cascade behavior and rollback; production-safe deletion, manual export, weekly retention execution, mailbox MFA, backup erasure replay, legal assessment and complete production registration acceptance remain open (P0-15/16, P1-09/26). This deployment does not close the broader release gate.

On 23–29 December, current legal-document enforcement was implemented end-to-end (`8e4e3c0`, `0448d3b`). Owner reports 210 local tests and successful manual acceptance/return, Back navigation, concurrent 403 and refresh recovery. CI and both Azure deployments succeeded for `b08a57c`. Technical enforcement is complete; production smoke verification and the broader P0-15 legal/document alignment and operational requirements remain open. No broader promotion gate is lifted.

## Stabilization decision — 17 December 2026

The supplied independent audit of [27eb69e](https://github.com/dompezda/GymAssistant/commit/27eb69e3917a863cf4dbe409a2f255412a5129ef) reports 21 findings (4 P0, 9 P1, 7 P2, 1 P3), with 197/197 integration tests and successful builds/deployments reported by the auditor. These are audit findings, not independent reproduction or production incident confirmation. Public promotion remains NO-GO; limited early access may continue with appropriate caution. See TODO for authoritative IDs and acceptance criteria.

Stabilization order: lastTraining backend/UI, finish confirmation and SQL Server Testcontainers migration are implemented. Notes schema cleanup (P0-21) is complete; finish SQL Server migration acceptance (P1-25), then verify deployed document acceptance (technical enforcement implemented 29 December), bind client requests to identity, make logout resilient, and protect training writes from stale versions (P0-20 demoted to P1: low likelihood in current usage, serious impact if triggered; not a standalone public-release blocker). Follow with atomic lifecycle/refresh operations, database constraints, abuse and SMTP handling, migration/restore verification, compatible deployments and regression/E2E checks. Defer further new feature work. Do not add rowversion indiscriminately; protect the relevant aggregate and verify client version contracts. No architecture rewrite or release date commitment.

## Gate 1 — public-release blockers

Complete all open P0 tasks in the backlog, including promoted P1-12. Follow the near-term order in TODO: remaining acceptance of P0-18, post-idle login/refresh latency investigation, Data Protection and remaining email confirmation acceptance checks, abuse protection, security/ownership review, operational checks, privacy and smoke testing. Do not treat the initial successful Basic-tier login as closure of the SQL issue; 8 December measurements show significant variation in password verification during startup, not a proven cause of all post-idle latency. Investigate the set-value discrepancy before release and escalate if application-induced.

## Gate 2 — closed beta and public release

Run closed beta (P1-28) with 3–5 testers after critical safety and privacy requirements are met. Resolve critical findings before public release (P2-51). P1 items improve reliability; P2/P3 are not blanket prerequisites. The live site is publicly reachable and already used by a small early-access group; the gate refers to wider recruitment and promotion, not initial deployment.

## Subsequent 1.X improvements

Prioritize account management, operational reliability, workout UX, exercise catalog and tracking types, history, accessibility and automated testing according to TODO. Preserve dependencies such as P2-12 before P2-22/P2-23. Use the [8 December workout report](PRODUCTION-WORKOUT-2026-12-08.md) to prioritize training UX; avoid expanding the release gate to every enhancement. Prioritize tracking-model design and safe historical-data migration before broader recruitment (P2-16); full UI scope remains flexible. A small user-facing roadmap is deferred until higher-priority P0 work is addressed (P3-28); no promised release dates. Assign specific minor versions only when scope is agreed; earlier v1.1 ideas are not a separate commitment.

## Future feature — Workout Scheduler

**Target:** GA 1.X (specific minor version TBD). **Trainer extension:** GA 2.X (direction, not a release commitment).

- Training calendar with workout templates assigned to specific dates.
- Recurring schedules, e.g. Push/Pull/Legs on Mondays, Wednesdays and Fridays throughout a month.
- On a scheduled day, the user can start the planned workout, select a different template or start an empty workout.
- Link the planned workout to the actual workout session to support future schedule adherence analysis.
- GA 2.X: allow personal trainers to manage their clients' training calendars, schedule workouts in advance and monitor plan completion.

**Value:** time savings, better workout organization and a foundation for the future trainer ecosystem.

This is a future feature, not a public-release blocker or an active backlog task.

## Documentation maintenance

Update TODO when a task changes status; close only when its acceptance checks are met. Keep README and technical references descriptive of current behavior, DEPLOYMENT focused on infrastructure and verification, and CHANGELOG historical. Avoid copying task lists into other files.
