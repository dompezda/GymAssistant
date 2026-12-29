# GymAssistant Authentication

This document describes the authentication and authorization flow currently implemented in GymAssistant.

## Current scope

Implemented authentication currently includes:

- public email/password registration through ASP.NET Core Identity,
- email/password login through ASP.NET Core Identity,
- unique email enforcement and a configured Identity password policy,
- JWT bearer access tokens,
- `POST /api/auth/register`, `POST /api/auth/login`, `POST /api/auth/refresh`, `POST /api/auth/logout`, `POST /api/auth/forgot-password`, `POST /api/auth/reset-password` and protected `GET /api/auth/me`,
- `ICurrentUser` for backend user resolution,
- frontend `/register` and `/login` flows, `AuthProvider`, `useAuth()`, protected routes and centralized bearer-token handling,
- email confirmation required before login/refresh, with a registration-to-login notice and confirmation/resend flows,
- persisted refresh-token records linked to `ApplicationUser`,
- cryptographically random refresh-token generation and SHA-256 hashing through `IRefreshTokenService`,
- an `HttpOnly` refresh-token cookie created during login and replaced during token rotation,
- refresh-token validation, rotation and revocation,
- refresh-token lifetime configured through `RefreshTokenOptions`,
- centralized frontend API base URL through `VITE_API_URL` and `getApiUrl()`,
- centralized frontend `401 -> refresh -> retry once` behavior,
- shared frontend refresh work so concurrent `401` responses do not start duplicate refresh requests,
- session recovery on application startup when the access token is missing or stale but the refresh cookie is still valid,
- server-side logout that revokes the active refresh token and removes its cookie,
- separate frontend authentication states for loading, authenticated, unauthenticated and technical-error cases,
- user ownership enforcement for templates, sessions and private exercises,
- system/private exercise ownership enforced by both API rules and a database check constraint,
- backend integration-test infrastructure based on `WebApplicationFactory` and SQLite in-memory, including unauthenticated exercise access and two-user private-exercise visibility coverage.

Password reset and email confirmation are implemented; production happy paths were verified by the owner on 1 and 7–8 December respectively. On 9 December password-reset acceptance and session recovery checks closed P0-02/03; remaining activation acceptance, account transition, failure and abuse checks are in P0-04/05/06/07/08. External providers and roles are outside the current 1.X commitment.

## Registration flow

`POST /api/auth/register` is public and creates a new `ApplicationUser` through ASP.NET Core Identity.

Since 13 December 2026 (`f4ed4e2`), the registration request contains `email`, `password`, `termsAccepted`, `privacyPolicyAcknowledged`, `termsVersion` and `privacyPolicyVersion`. Both booleans must be true and both versions must match the server constants in `LegalDocumentVersions` (currently `1.0`). Otherwise the endpoint returns 400 with a string-array validation message before account creation. The backend creates the Identity user with:

```txt
UserName = request.Email
Email = request.Email
```

The current application therefore treats email as the user-facing login identifier while Identity `UserName` is used only as the matching technical username value.

Since `b0afefb` (11 December 2026), `ApplicationUser.CreatedAt` is a nullable `DateTime` initialized with `DateTime.UtcNow` in the application. The SQL Server migration adds `AspNetUsers.CreatedAt` as nullable `datetime2` without a database default or backfill; pre-existing accounts retain NULL (unknown registration date). That timestamp change did not alter the registration contract. Owner verified the new-account timestamp and legacy NULL values on production on 12 December; targeted regression coverage remains open.

Legal-document acceptance also stores `TermsAcceptedAt` and `PrivacyPolicyAcknowledgedAt` using the same server UTC timestamp, and `TermsVersion`/`PrivacyPolicyVersion` using server constants. The migration adds nullable `datetime2` and `nvarchar(32)` fields; legacy accounts retain NULL. Acknowledgement of the privacy policy is not consent to processing. Existing-user acceptance and version-change enforcement are implemented as of 29 December 2026; production acceptance and consolidated legal review remain open.

Identity configuration currently requires:

```txt
RequireUniqueEmail = true
RequiredLength = 8
RequireDigit = true
RequireLowercase = true
RequireUppercase = true
RequireNonAlphanumeric = true
```

`UserManager.CreateAsync()` remains the source of truth for password and email validation. The endpoint does not hash or validate password complexity manually.

Registration flow:

```txt
POST /api/auth/register
    -> reject missing email/password
    -> require both legal acknowledgements and exact current versions
    -> create ApplicationUser with UserName = Email and server-side legal audit fields
    -> UserManager.CreateAsync validates email, uniqueness and password policy
    -> success: generate confirmation token, send activation email, return 200 OK
    -> failure: return Identity validation descriptions
```

Because the same value is stored as both `UserName` and `Email`, a duplicate account can produce both `DuplicateUserName` and `DuplicateEmail` inside Identity. The endpoint filters the technical `DuplicateUserName` result and exposes the email-related error instead.

The frontend `/register` page validates that all fields are present, that password/confirmation match and that both legal checkboxes are selected before sending the request. The public `/terms` and `/privacy-policy` pages render versioned Markdown; the frontend submits matching version constants. Backend validation remains authoritative. Identity validation errors returned by the backend are displayed to the user.

After successful registration, the frontend directs the user to login with a registration/activation notice rather than automatically signing in. The registration endpoint itself does not create JWT or refresh tokens; token creation remains centralized in the normal login flow.

The login and registration pages provide navigation links between `/login` and `/register`.

## Password reset (local implementation, 9 November 2026)

Both password-reset endpoints are public and implemented in `AuthEndpoints`.

- `POST /api/auth/forgot-password` requires an email. It looks up the Identity user, generates a reset token using `GeneratePasswordResetTokenAsync` only for an existing user, constructs a frontend URL from `Frontend:Origin` with URL-encoded `userId` and `token`, then calls `IEmailSender.SendPasswordResetEmailAsync`. It returns the same `200 OK` message for existing and unknown emails to reduce account enumeration.
- `POST /api/auth/reset-password` accepts `UserId`, `Token` and `Password`; it calls `UserManager.ResetPasswordAsync` and returns `200 OK` on success. Missing fields and invalid requests return `400 Bad Request`. At present, failed Identity results are returned as arrays of `{code, description}`, including token errors; this needs a deliberate production error contract.
- The frontend exposes public `/forgot-password` and `/reset-password` routes. The latter reads the token and user ID from query parameters, checks the password confirmation and submits the new password. The requirements list reflects the configured Identity password policy; API password-policy error descriptions are not yet presented individually in the reset UI.
- `IEmailSender` is implemented by `EmailSender` using MailKit/MimeKit. Its `SmtpOptions` are bound from `Smtp` configuration. Development uses Mailpit (SMTP `localhost:1025`, inbox UI `http://localhost:8025`) with the test sender `noreply@gymassistant.local`. No real recipient inbox is required locally.
- `AddDefaultTokenProviders()` enables Identity password-reset tokens. The token is not a JWT access token.
- The full happy-path flow was verified manually on 9 November 2026: request email, read Mailpit message, follow link and submit new password. Auth integration tests were added on 10 November 2026 using a `FakeEmailSender`; they cover registration, login, forgot-password responses and email generation, password reset success, reused/invalid tokens and revocation of active refresh tokens. An expired-token HTTP test was added on 9 December (`7fffdc5`), verifying 400, InvalidToken and unchanged password. Refresh/logout edge-case tests remain open.

**Remaining production hardening:** SMTP TLS/authentication and real delivery were configured on 1 December (owner verified). Handle delivery failures without leaking account existence, rate-limit abuse, standardize error handling, avoid reset-token exposure in logs/referrers, and add remaining tests. Frontend password-reset forms guard duplicate submissions.

Successful password reset revokes all non-revoked refresh tokens belonging to the user. Existing access JWTs remain valid until expiry; the current implementation does not immediately invalidate them.

## Email confirmation (implemented 7 December 2026)

- `POST /api/auth/confirm-email` accepts user ID and token; Identity verifies the token for an unconfirmed user. Already confirmed accounts return OK, including the handled concurrent-confirmation case.
- `POST /api/auth/resend-confirmation-email` sends a new token only for an existing unconfirmed account and returns the same normal response for other emails.
- Login checks credentials before requiring confirmation; refresh also checks confirmation. Unconfirmed accounts receive HTTP 403 with code `EmailNotConfirmed` in these cases. Registration does not issue access/refresh tokens.
- Public confirmation route and production delivery/activation were verified by the owner. On 9 December `4d5f442` added `EmailConfirmationTokenProvider<TUser>` with `EmailConfirmationTokenProviderOptions` (24 hours), registered under `EmailConfirmationTokenProvider`; Data Protection name is `EmailConfirmationTokenProviderGA`. Password reset retains default provider/options. Tests cover confirmation validity/expiry/idempotency/concurrent requests, resend behavior, login/refresh gating and provider independence. Owner reports 141/141 local tests; CI succeeded. Account creation timestamp, frontend error-body handling, post-deployment checks and existing-session transition remain open. Previously issued confirmation links cannot be validated by the new provider; users must request a new link.

On 13 December `EmailConfirmation_ShouldHandleConcurrentRequests` intermittently returned HTTP 500 for one of two concurrent requests in CI (148/149 passed initially); rerun succeeded. Exact exception/root cause is not established; investigate test-provider versus application concurrency, capture diagnostics and add reproducible coverage rather than weakening assertions.

## Data Protection

Identity confirmation and reset tokens use Identity Data Protection token providers (dedicated confirmation provider since 9 December), not the application's JWT signing key or the SQL refresh-token hash. Azure's default key directory was verified at `/home/ASP.NET/DataProtection-Keys`; no custom production provider was added. Four integration cases verify token validity with preserved/deleted temporary key files across two hosts. On 8 December both previously generated links worked after a complete App Service container replacement. Redeploy check remains pending (P0-08); compare tokens generated under compatible provider names, not old-provider activation links; see [DEPLOYMENT.md](DEPLOYMENT.md) for timeline and residual key-protection risk.

## Login flow

```txt
POST /api/auth/login
    -> UserManager validates email/password
    -> reject unconfirmed email with 403 EmailNotConfirmed
    -> AccessTokenService creates JWT
    -> RefreshTokenService creates a random refresh token
    -> SHA-256 hash is stored in RefreshTokens
    -> raw refresh token is written to an HttpOnly cookie
    -> access JWT is returned to the frontend
```

The frontend stores the access token and its expiration in `localStorage`. The raw refresh token is not returned in JSON and is not accessible through application JavaScript.

The frontend login request uses `credentials: "include"`. Backend CORS allows credentials for the configured frontend origin read from `Frontend:Origin`; the current development value is `http://localhost:5173`.

## Refresh-token persistence

`ApplicationUser` has a one-to-many relationship with `RefreshToken`.

`RefreshToken` stores:

- `Id`,
- `TokenHash`,
- `CreatedAtUtc`,
- `ExpiresAtUtc`,
- nullable `RevokedAtUtc`,
- `UserId`.

Deleting an application user cascades to their refresh-token records.

`TokenHash` is stored as required SQL Server `binary(32)` with a unique index. SHA-256 produces exactly 32 bytes, so the database stores the binary hash rather than a text representation. Only the hash is persisted; the raw token stays in the browser cookie.

The refresh-token lifetime is configured through the `RefreshToken:LifetimeDays` setting and bound to `RefreshTokenOptions`. The current development value is seven days. Configuration is validated on application startup and must be between 1 and 90 days.

## Refresh-token cookie

Login and successful refresh currently write the raw refresh token with:

```txt
HttpOnly = true
Secure = true
SameSite = Strict
Expires = refresh-token expiration
```

`HttpOnly` keeps the cookie out of frontend JavaScript. `Secure` requires secure transport behavior. `SameSite=Strict` remains the production policy. The frontend (`https://www.gymassistant.pl`) and API (`https://api.gymassistant.pl`) are cross-origin but same-site (HTTPS and the same registrable domain). Keep the refresh cookie scoped to the API host, with `HttpOnly`, `Secure` and `credentials: "include"` on credentialed requests. Credential-enabled CORS must allow the actual frontend origin; same-site is not a substitute for CORS or CSRF review.

### Production verification (24 November 2026)

Previously the frontend called the default Azure App Service hostname. DevTools showed `Sec-Fetch-Site: cross-site`, and removing the access token followed by reload produced `/me` 401 and `/refresh` 401. After configuring the custom API subdomain, managed TLS and updating the Vite CI build URL, `/refresh` returned 200 and DevTools showed `Sec-Fetch-Site: same-site`. Repeated recovery after removing the access token succeeded; logout followed by reload did not restore the session. No backend authentication code changes were required. On 9 December natural JWT expiry produced 401 → refresh 200 → retry 200, and the owner confirmed the cookie value changed. P0-02 closed; old-token rejection tests remain in P1-03. Access JWT lifetime is configured at 30 minutes with 30-second ClockSkew. Refresh latency (8.16 s) remains under P1-12. Never share raw token values. See [DEPLOYMENT.md](DEPLOYMENT.md).

## Refresh flow

`POST /api/auth/refresh` does not require a valid access JWT. It authenticates the refresh operation through the refresh-token cookie.

```txt
refresh-token cookie
    -> hash raw token
    -> find RefreshToken by TokenHash
    -> reject missing / revoked / expired token
    -> resolve ApplicationUser
    -> reject unconfirmed email with 403 EmailNotConfirmed
    -> revoke used refresh token
    -> create and persist replacement refresh-token hash
    -> replace HttpOnly cookie with the new raw refresh token
    -> return new access JWT
```

This implements refresh-token rotation: a successfully used refresh token cannot be used again because its `RevokedAtUtc` is set before the replacement token becomes the active credential.

The refresh endpoint returns `401 Unauthorized` when the cookie is missing/empty, the token cannot be found, the token is expired or revoked, or its user cannot be resolved.

## Frontend API configuration

The frontend API base URL is read from Vite configuration through `VITE_API_URL`. `frontend/src/config/apiConfig.ts` exposes `getApiUrl()`, which fails fast when the value is missing.

Protected domain calls pass relative paths such as `/api/exercises` or `/api/workout-sessions/...` to `fetchApi`; the wrapper combines those paths with the configured API base URL. Registration, login, logout and refresh requests also use the same centralized base URL instead of hard-coded backend addresses.

Because `VITE_` variables are exposed to browser code, `VITE_API_URL` must contain only public configuration and must not contain secrets, tokens or connection strings.

## Frontend request and retry flow

Protected domain requests use `frontend/src/api/fetchApi.ts`.

Since 29 December, `fetchWithAuth` handles bearer attachment and the existing 401 refresh/retry flow. `fetchApi` inspects its final response, including retries, and recognizes HTTP 403 with `LEGAL_DOCUMENTS_ACCEPTANCE_REQUIRED` using a cloned response. It emits `legalDocumentsAcceptanceRequired`; AppLayout listens with effect cleanup, redirects to `/documents-acceptance` and preserves pathname, search and hash in navigation state. The acceptance page returns to that URL (or `/main-menu`) using history replacement. Current-document enforcement is server-side; `/api/auth/me` and `/api/auth/accept-documents` remain accessible with a valid JWT even when documents are outdated. Blocked writes are not replayed automatically; unsaved component state may be lost on redirect.

The wrapper:

1. combines the configured API base URL with the relative endpoint path,
2. reads the current access token from `localStorage`,
3. attaches `Authorization: Bearer <token>` when available,
4. returns successful/non-401 responses normally,
5. on `401`, first checks whether another request has already replaced the access token,
6. if a newer access token already exists, retries the original request once with that token,
7. otherwise waits for a shared `refreshPromise`, creating one only when no refresh is already running,
8. `refreshAccessToken()` calls `/api/auth/refresh` with `credentials: "include"`,
9. a successful refresh stores the replacement access token and expiration,
10. the original API request is retried once with the replacement bearer token.

The refresh request deliberately uses native `fetch`, not `fetchApi`, so a failed `/refresh` response cannot recursively trigger another refresh attempt.

When refresh fails, `refreshAccessToken()` removes the stale access-token data and returns `null`. The original unauthorized response is then returned to the caller rather than entering an infinite retry loop.

### Concurrent 401 handling

A module-level `refreshPromise` is shared by all `fetchApi` calls. If several requests receive `401` at nearly the same time, they wait for the same refresh operation instead of rotating the same refresh token independently.

There is also a second race-condition guard: after receiving `401`, a request compares the token it originally used with the token currently stored in `localStorage`. If another request already completed refresh, the late request simply retries with the newer token instead of starting an unnecessary second refresh.

## Startup session recovery

`AuthProvider` starts in the `loading` state and calls protected `/api/auth/me` through `fetchApi`.

This means the provider does not assume that a missing access token means the session is gone:

```txt
application startup / F5
    -> fetchApi calls /api/auth/me
    -> valid JWT: /me succeeds directly
    -> missing/stale JWT: /me returns 401
        -> fetchApi attempts /api/auth/refresh
        -> valid refresh cookie: new JWT + retry /me
        -> invalid/missing refresh cookie: final 401
```

A final `401` sets the auth state to `unauthenticated`. Other HTTP failures and network failures use the separate `error` state instead of incorrectly treating a backend outage as a logout.

`ProtectedRoute` therefore distinguishes:

- `loading` — authentication is still being checked,
- `authenticated` — protected content can be rendered,
- `unauthenticated` — redirect to `/login`,
- `error` — show an authentication/server error instead of redirecting to login.

## Logout flow

`POST /api/auth/logout` is intentionally idempotent and does not require a valid access JWT.

```txt
POST /api/auth/logout
    -> read refresh-token cookie when present
    -> hash it
    -> find matching non-revoked RefreshToken
    -> set RevokedAtUtc when found
    -> delete refresh-token cookie
    -> return 204 No Content
```

Missing cookies or missing/already-revoked database records still result in `204 No Content`: the requested end state is already satisfied.

Frontend `logout()` calls this endpoint with `credentials: "include"` and clears the local access token, user, auth error and auth status in a `finally` block so local logout still happens if the network request itself fails.

A current edge case remains: if the backend cannot be reached during explicit logout, the frontend is cleared locally but the server-side refresh token and HttpOnly cookie may remain valid because the revoke request never reached the API. This can be hardened later if required.

Deleting a refresh-token cookie manually in the browser does not notify the backend. The corresponding database record therefore remains non-revoked until it expires; this is expected in the current multi-session model because the server stores only the token hash and revocation happens through refresh/logout requests that present the raw token.

## Domain authorization

Frontend route protection is only a UX mechanism. Backend endpoints remain the security boundary.

Current rules:

- workout templates belong to the authenticated user,
- workout sessions belong to the authenticated user,
- system exercises are globally readable and have `OwnerUserId = null`,
- private exercises are scoped by `OwnerUserId`,
- ordinary authenticated users create exercises only as private records with `OwnerUserId = currentUser.UserId` and `IsSystem = false`,
- ordinary authenticated users can edit only their own private exercises; system exercises cannot be modified through the normal user PATCH endpoint,
- create/edit request DTOs do not accept `IsSystem`, so ownership mode is not trusted from the frontend,
- exercise history is built only from the authenticated user's workout sessions,
- ownership identifiers are resolved on the backend rather than trusted from frontend requests.

The database also enforces the exercise ownership invariant through `CK_Exercises_SystemOwnership`:

```txt
(IsSystem = 1 AND OwnerUserId IS NULL)
OR
(IsSystem = 0 AND OwnerUserId IS NOT NULL)
```

This prevents invalid system/private ownership combinations even if an application-level bug attempts to persist one.

The initial catalog of 100 system exercises is seeded in production; ongoing catalog maintenance/versioning remains open (P2-11). Normal authenticated users are intentionally not allowed to create or edit system exercises.

## Integration-test coverage

Backend integration tests use `WebApplicationFactory<Program>` and the `Testing` environment. The test host removes the production `AppDbContext` provider configuration and registers SQLite in-memory instead, keeping one SQLite connection open for the lifetime of the factory and creating the schema with `Database.EnsureCreated()`.

Common test setup is centralized in reusable helpers for:

- Identity user creation,
- JWT bearer authorization of the test `HttpClient`,
- private and system exercise creation, including optional muscle-group relations created before the initial save,
- standard workout-template creation.

Current exercise integration coverage verifies unauthenticated access, two-user private-exercise isolation, current-user plus system-exercise visibility, private-exercise ownership on create, empty-name validation, editing the current user's private exercise, blocked edits of another user's or a system exercise with persisted state verified unchanged, muscle-group patch behavior, system-exercise history isolation and `404 Not Found` for another user's private exercise history.

Workout-template integration coverage verifies ownership on create, required title/exercises, positive planned-set validation, rejection of another user's private exercise, support for system exercises, duplicate-exercise rejection, exercise-order normalization, user-isolated template listing and `404 Not Found` for another user's template.

Authenticated domain tests deliberately create Identity users and issue real access JWTs through `IAccessTokenService` instead of depending on the login endpoint. Authentication endpoint integration coverage now includes register/login and forgot/reset-password cases in `AuthEndpointsTests` with a `FakeEmailSender`; refresh/logout coverage and selected negative cases remain outstanding.

On 13 December eight legal-registration cases were added covering missing acknowledgements/fields, invalid document versions, and successful persistence of server-side dates/versions and activation email. Owner reports 149/149 local tests. CI initially failed at 148/149 on the existing concurrent-confirmation case and later succeeded; both Azure deployments succeeded. Full production registration acceptance remains open.

The current `IClassFixture<GymAssistantWebApplicationFactory>` setup keeps the SQLite database alive across tests using the same factory. As the suite grows, test-data reset/isolation must be made explicit so tests do not become order-dependent or leak state into one another.

## Remaining authentication hardening

- complete password-reset and confirmation acceptance tests, existing-account transition, rate limiting, enumeration/failure protection and Data Protection redeploy verification (P0-03–08),
- extend existing auth endpoint integration tests with refresh/logout, expired-token and additional password-policy/missing-field scenarios, plus additional two-user ownership boundaries,
- add an explicit integration-test data reset/isolation strategy as the suite grows,
- remove temporary auth/debug behavior,
- decide whether the access token should remain in `localStorage` for the production version,
- harden explicit logout behavior for the backend-unavailable edge case (P1-05).

See [todo.md](todo.md) for authoritative task status.

## Security notes

JWT claims are signed but not secret. The access token is currently stored in `localStorage`, so an XSS vulnerability could expose it; a later hardening pass should explicitly evaluate the desired storage model.

The long-lived refresh credential is kept in an `HttpOnly` cookie, while SQL Server stores only its SHA-256 hash. Raw refresh tokens should not be logged or committed.

Refresh-token rotation limits reuse of an already-used token, while server-side revocation makes normal logout invalidate the active persisted refresh credential.
