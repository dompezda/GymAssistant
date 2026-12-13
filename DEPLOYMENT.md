# GymAssistant — deployment

Updated: 13 December 2026. Configuration and manual checks below reflect the owner's Azure portal and browser observations; this is not an independent audit of the Azure account.

## Production topology

| Component | Configuration |
| --- | --- |
| Frontend | Azure Static Web Apps, https://www.gymassistant.pl/ (apex domain also configured) |
| API | Azure App Service Linux / .NET 10, Basic B1, one instance, Poland Central, Always On |
| API hostname | https://api.gymassistant.pl/ |
| SQL | GymAssistantDb, Azure SQL Basic, 5 DTU, 2 GB, Poland Central |
| Database identity | System-assigned Managed Identity, db_datareader/db_datawriter; migrations run separately with admin permissions |
| CI/CD | GitHub Actions, frontend and backend automated deployment |

## Production EF Core migration strategy (12 December 2026)

- Keep EF migrations and model snapshots in Git. Apply and test migrations on local/demo SQL first. Generate the SQL delta from the actual last production migration, review DDL/data changes and compatibility with the running backend; check backup/restore readiness before risky changes (P0-13/P1-16).
- Confirm target database and `__EFMigrationsHistory` before executing. For compatible transactional SQL, enable `SET XACT_ABORT ON` and run the reviewed script with separate administrative permissions; verify schema and migration history. Deploy the new backend only after a successful compatible migration and run targeted smoke checks. For breaking changes, plan staged expand/contract or controlled downtime; do not assume application rollback reverses schema changes.
- On 12 December the owner verified the previous production migration `20261121100404_ConfigureWorkoutSetWeightPrecision` and ran the generated delta to `20261211161818_add column CreatedAt fro ApplicationUser`: `ALTER TABLE [AspNetUsers] ADD [CreatedAt] datetime2 NULL` and EF history insert in one transaction. No default or backfill. Owner confirmed the new column and, after deployment, legacy NULLs and a populated new-account timestamp. CI run 48964583674 and backend/frontend runs 48964583692/48964583681 succeeded for `b0afefb`.
- On 13 December the owner applied the delta from CreatedAt to `20261213125754_AddLegalDocumentAcceptanceToUsers` with XACT_ABORT ON and a transaction: two nullable datetime2 timestamps and two nullable nvarchar(32) version fields on AspNetUsers plus EF history insert. Schema/history verified; existing-backend logout/login succeeded. No data backfill. Commit `1033149` ultimately had successful CI (49134199825), API deploy (49134199886) and frontend deploy (49134199887). Initial CI failed on the existing confirmation-concurrency test (148/149); rerun succeeded. Deployment workflows were independent of CI; evaluate gating and coordinate future contract changes. Full post-deploy registration acceptance remains open.
- P1-15 closed for the current manual strategy. Migration bundles/idempotent scripts, gated CI/CD automation, separate staging and automated smoke checks are future improvements, not current requirements. Keep generated local migration scripts and credentials out of Git. Backup/restore and deployment rollback work remains open.

## DNS and HTTPS

OVHcloud manages the DNS zone. CNAME `api` points to `gymassistant-api-hdcqexa5eze8e7au.polandcentral-01.azurewebsites.net`. TXT `asuid.api` contains the Azure domain verification identifier; retain it and obtain its value from Azure rather than copying account-specific values here. Azure App Service Managed Certificate bound with SNI SSL; portal status Secured. Keep existing frontend DNS records unchanged.

Production frontend workflow `.github/workflows/azure-static-web-apps-salmon-stone-005ef080f.yml` sets `VITE_API_URL=https://api.gymassistant.pl` at build time. API CORS must allow `https://www.gymassistant.pl` with credentials. Review actual production origin configuration and HTTPS enforcement under P0-10. Keep secrets in Azure settings or approved secret stores, not source control or logs.

## Manual smoke checks

- Custom API GET /api/exercises without JWT: 401, no certificate error.
- Login, delete only the access token from localStorage, reload: refresh 200 and session recovered; repeated test passed.
- DevTools Sec-Fetch-Site: same-site; frontend and API remain cross-origin.
- Logout then reload: session not recovered.
- Remaining P0-02: natural JWT expiry and explicit rotation check. Full production end-to-end smoke tests remain P0-14.

## Costs and billing

- B1 portal estimate at selection: USD 13.155/month per instance (before applicable taxes, other usage and currency conversion); subscription cost analysis uses EUR. Actual bill may differ. Always On keeps the API active; it did not prevent cold starts on the former serverless SQL tier. Current Basic SQL does not auto-pause.
- Monthly-Azure-Budget: EUR 20, entire Personal-Projects subscription, monthly reset, expiry 31 October 2028. Actual-cost email alerts at EUR 10/16/20 (50/80/100%) and forecast alert at EUR 20 (100%). Saved conditions and recipient verified. Default payment method present; no card or email details recorded.
- Budgets notify; they do not cap spending or automatically stop resources. Cost reporting can lag. Stopping the web app alone does not stop B1 plan charges; downgrade or remove the paid plan if necessary, considering service interruption and custom TLS limitations.
- SQL changed to paid Basic on 25 November: USD 4.90/month portal estimate, 5 DTU, 2 GB maximum data size, 23.8 MB reported used. No inactivity auto-pause. Combined B1 and SQL estimate USD 18.055/month before taxes, domain and other usage. Free-offer settings are historical.
- Review actual costs against the existing EUR 20 budget, monitor DTU and data-space usage, and renew the budget before expiry.

## Historical SQL connection timeout investigation (24 November 2026)

After an idle period, two production POST /api/auth/login attempts returned HTTP 500; the third succeeded with approximately 5.76 seconds waiting for server response. App Service logs at 18:24:51 UTC show Microsoft.Data.SqlClient.SqlException, error -2, Connection Timeout Expired during the SQL post-login phase (pre-login initialization 81 ms, handshake 744 ms, post-login 14,004 ms). This is a connection-open failure, not a query execution timeout. Program.cs already configures EnableRetryOnFailure; effective deployed retry behavior has not been verified. SQL serverless auto-resume is the leading hypothesis, not established root cause.

Historical proposed next steps (superseded by the Basic-tier mitigation below): confirm database state around reproduction, inspect effective connection timeout and retry logs, then test Connect Timeout=60 in a controlled configuration change and compare cold/warm login behavior. This is a diagnostic, not a latency fix; assess reliable mitigation and error UX before public release. Do not change SQL tier, paid overage or add periodic database wake-up probes without assessing cost and quota impact. P1-12 is now a P0 release blocker (stable ID retained). No configuration change was made during this investigation.

## SQL mitigation and error diagnostics (25 November 2026)

- Reproduced SqlClient error -2 at 15:11:46 UTC (12,010 ms post-login). Azure Activity Log showed recurring Pause/Resume Databases operations, supporting the cold-start hypothesis; exact causal correlation was not established.
- Owner switched SQL from Serverless Free Offer to Basic. First successful login measured 776 ms. Post-idle and next-morning verification remain pending; P1-12 remains open. No connection-string timeout change was made; existing EnableRetryOnFailure was retained.
- Commit `927a1a7` adds AddProblemDetails, UseExceptionHandler before CORS, and AddSimpleConsole with IncludeScopes. Local HTTP 500 returned sanitized ProblemDetails with traceId; browser could read it across origins and console showed trace scopes and exception stack. Integration test with ThrowingAccessTokenService passed locally as reported by owner. Production CI/CD and historical trace lookup are not yet verified. Remove the temporary Development-only /api/test-error endpoint still present in the reviewed commit.

## Data Protection verification (8 December 2026)

- No explicit production key-store override was added. SSH confirmed `$HOME=/home` and an existing key XML under `/home/ASP.NET/DataProtection-Keys` dated 21 November. Do not copy key contents, change permissions blindly, or delete the key ring. The default XML is not separately encrypted by Data Protection; restrict access to the application/storage and consider stronger wrapping/key-store protection as a separate security decision. The observed broad filesystem mode does not by itself establish public exposure; actual access controls have not been independently audited.
- `DataProtectionTests` uses two independent test hosts sharing a test database and an explicitly configured temporary key directory/application name. Confirmation and reset pass with preserved keys and fail with deleted keys. Tests verify resulting confirmation/password state; all four cases pass. CI run 48107881375 passed 128/128 total integration tests on `9452720`; both deployment workflows succeeded.
- First evening attempt was inconclusive: requests ran before the new process reported Application started. Repeated test: restart began 20:27:18 UTC, Application started 20:29:27, warm-up succeeded 20:29:28, site started 20:29:29, old container terminated 20:29:55. Pre-restart password reset persisted at 20:31:12 and email confirmation persisted at 20:31:22; owner confirmed both links worked. New login completed at 20:31:31. No extra production code or services needed.
- Remaining P0-08: at the next natural backend deployment, generate fresh links for separate test accounts before the deployment, wait for the new host and old-container shutdown, use both links and record outcomes. A restart is not evidence that pre-deployment tokens survived a redeploy. Do not force a deployment solely for this check.

## Token provider compatibility (9 December 2026)

`4d5f442` introduces a dedicated email-confirmation provider with 24-hour lifetime and a new Data Protection name. Old confirmation links are incompatible by design; resend is required. Password-reset provider remains unchanged. For P0-08 verify reset links across deployment and confirmation links across a subsequent deployment using the same new provider; old confirmation-link failure is not evidence of key loss. CI and frontend deployment succeeded; backend deployment pending verification at documentation update.

## Login timing investigation (8 December 2026)

Owner measured morning login at 23.06 s and subsequent attempt at 477.74 ms (browser). SQL CPU/DTU and failed-connection metrics were low in the inspected window; these do not rule out connection-open delays. No definitive morning root cause was established. Commit `75cfb51` adds per-step Stopwatch diagnostics and a finally-block total/current-step log in the login handler; no credential/token values are logged by these diagnostics. Handler timing excludes time outside the handler.

| Operation (ms) | Afternoon | During container replacement | After replacement |
| --- | ---: | ---: | ---: |
| FindByEmailAsync | 401 | 150 | 11 |
| CheckPasswordAsync | 341 | 6296 | 333 |
| RefreshTokenGeneration | 151 | 359 | 182 |
| SaveChangesAsync | 320 | 98 | 90 |
| CreateAccessToken | 92 | 62 | 31 |
| Total handler | 1345 | 7081 | 685 |

During replacement, password verification represented 88.9% of the handler; SQL commands were 18/19 ms in that login. Later commands were 9/10 ms. Startup overlap/resource contention is plausible but not proven; do not reduce password-hash cost. The documented App Service tier is B1 with Always On; actual current tier was not independently rechecked. Restart logs show approximately 40 s certificate update and 70 s warm-up in the second restart. An old-container shutdown after new-site readiness is expected in the observed sequence. Earlier browser logout took 22.19 s and two distinct logout requests appeared close together; investigate frontend initiation separately. First reload after idle returned a refresh taking 4.70 s.

9 December: owner reported immediate first login (no measured time); during natural JWT expiry, workout GET 401 took 807 ms, refresh 200 took 8.16 s, and retry GET 200 took 2.36 s. Replacement cookie differed from original. P0-02 functionality verified; latency cause remains unknown. Next: keep diagnostics, correlate login/refresh browser timing, handler/SQL/App Service metrics, and investigate duplicate logout. P1-12 stays open. Do not infer the original SQL timeout is resolved or the morning latency has the same cause.

## Data retention and recovery (13 December 2026)

- Owner portal observations: Azure SQL Basic, 7-day PITR, LRS, no LTR configured, differential backups every 12 hours. No actual restore tested. Reapply recorded erasures before serving restored data; secure minimal deletion ledger and tested recovery procedure remain open.
- App Service filesystem application logs configured for 30 days, 35 MB quota; no diagnostic settings observed, portal Application Insights integration off. Other provider diagnostics may differ.
- Registration/contact mail uses OVHcloud Zimbra; dedicated contact alias verified inbound/outbound. Mailbox MFA and SMTP compatibility remain open. Provider agreements reviewed; transfer and other legal assessment remain open.
- Published policy specifies weekly manual retention review for unconfirmed accounts without training data and expired/revoked tokens after 30 days; legacy and training-data accounts require individual review. No production deletion performed on 13 December. LocalDB-only `scripts/maintenance/DeleteUser.DryRun.sql` tests rollback, not a production administrative script. Production-safe deletion/export, in-transaction checks and actual cleanup remain P0-16/P1-09/P1-26.

## Open operational work

Production SMTP failure handling (SMTP setup completed 1 December), remaining Data Protection deployment check, firewall review, backup retention and restoration verification, post-idle SQL verification, health checks and monitoring, migration and rollback strategy, and full QA remain tracked in [todo.md](todo.md). Earlier deployment history is in [CHANGELOG.md](CHANGELOG.md).
