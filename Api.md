# GymAssistant API Documentation

This document describes the current HTTP API exposed by the GymAssistant backend.

The API is implemented as a .NET 10 Minimal API and application endpoints use the `/api` prefix.

Local frontend currently calls the API at:

```txt
http://localhost:5235
```

In the Development environment, the backend also maps the OpenAPI document and a Scalar API reference for manual endpoint testing. Scalar is backed by the existing ASP.NET Core OpenAPI definition and is not mapped outside Development.

## Unexpected errors

Unhandled exceptions in the HTTP pipeline are handled by ASP.NET Core exception middleware and return HTTP 500 with `application/problem+json` when the request accepts that representation and the response has not started. The response includes a generic title, status, type and traceId; exception details remain in backend logs. Console logging includes TraceId and SpanId scopes for correlation. Existing explicit business/validation responses are unchanged; this is not yet a uniform contract for all errors. Production verification remains pending.

## Authorization model

`POST /api/auth/register`, `POST /api/auth/login`, `POST /api/auth/refresh`, `POST /api/auth/logout`, `POST /api/auth/forgot-password` and `POST /api/auth/reset-password`, `POST /api/auth/confirm-email` and `POST /api/auth/resend-confirmation-email` do not require a valid access JWT. Refresh and logout use the `refreshToken` HttpOnly cookie when available. `GET /api/auth/me` and the current domain API require a valid JWT bearer token.

Protected requests use:

```http
Authorization: Bearer <access-token>
```

The backend resolves the authenticated user through `ICurrentUser`. Ownership identifiers are derived from the validated JWT and are not accepted from workout-template or workout-session request bodies.

Current data rules:

- workout templates belong to one user,
- workout sessions belong to one user,
- private exercises belong to one user through `OwnerUserId`,
- system exercises are global and have `OwnerUserId = null`,
- ordinary users can create and edit only their own private exercises,
- `IsSystem` is not accepted from normal exercise create/edit requests,
- SQL Server enforces valid system/private ownership combinations through `CK_Exercises_SystemOwnership`,
- exercise history includes only the authenticated user's finished, non-discarded workout sessions.

The frontend uses `fetchApi` for protected domain requests so bearer-token attachment, refresh and one-time retry are centralized.

### Current legal documents

Domain endpoints (exercises, muscle groups, workout templates and workout sessions) require an authenticated user whose persisted terms and privacy-policy versions match the current backend constants and whose acceptance/acknowledgement dates are present. A missing or invalid JWT returns 401; failure of the current-document requirement returns HTTP 403 with JSON:

```json
{ "code": "LEGAL_DOCUMENTS_ACCEPTANCE_REQUIRED" }
```

Other authorization failures retain their normal handling. `GET /api/auth/me` and `POST /api/auth/accept-documents` remain JWT-protected but do not require current documents; login, refresh, logout and recovery retain their existing authentication requirements. Acceptance restores domain access without issuing a new JWT. The frontend inspects the final response after any authentication retry and redirects to `/documents-acceptance` only for this specific error code. It returns to the previous URL after successful acceptance, without automatically replaying a blocked write.

In the endpoint table below, Required means a valid JWT and, for domain endpoints, current legal documents.

---

## Endpoint overview

| Method | Endpoint | Authorization | Description |
| ------ | -------- | ------------- | ----------- |
| POST | `/api/auth/register` | Public | Creates a new Identity user after validating credentials and current legal-document acknowledgements |
| POST | `/api/auth/login` | Public | Authenticates a user, returns a JWT access token and creates the refresh-token cookie |
| POST | `/api/auth/refresh` | Refresh cookie | Validates and rotates the refresh token, then returns a new JWT access token |
| POST | `/api/auth/logout` | Refresh cookie optional | Revokes the active refresh token when present and deletes the refresh cookie |
| POST | `/api/auth/forgot-password` | Public | Sends a password-reset link for a registered email (local Mailpit SMTP in Development) |
| POST | `/api/auth/reset-password` | Public | Resets an Identity password using a user ID and reset token |
| POST | `/api/auth/confirm-email` | Public | Confirms an email address with an Identity token; repeated confirmation is idempotent |
| POST | `/api/auth/resend-confirmation-email` | Public | Sends a confirmation link only for an existing unconfirmed account |
| POST | `/api/auth/accept-documents` | Required | Accept current legal documents |
| GET | `/api/auth/me` | Required | Returns the currently authenticated user |
| GET | `/api/exercises` | Required | Returns system exercises plus the current user's private exercises |
| POST | `/api/exercises` | Required | Creates a private exercise owned by the current user |
| PATCH | `/api/exercises/{exerciseId}` | Required | Updates a private exercise owned by the current user |
| GET | `/api/exercises/{exerciseId}/lastTraining` | Required | Latest completed training for an accessible exercise |
| GET | `/api/exercises/{exerciseId}/history` | Required | Returns the current user's history for an accessible exercise |
| GET | `/api/muscle-groups` | Required | Returns available muscle groups |
| GET | `/api/workout-templates` | Required | Returns the current user's workout templates |
| POST | `/api/workout-templates` | Required | Creates a workout template owned by the current user |
| GET | `/api/workout-templates/{id}` | Required | Returns an owned workout template |
| PATCH | `/api/workout-templates/{id}` | Required | Updates an owned workout template |
| GET | `/api/workout-sessions` | Required | Returns the current user's finished, non-discarded workout sessions |
| POST | `/api/workout-sessions` | Required | Starts a workout session when no other active session exists |
| GET | `/api/workout-sessions/active` | Required | Returns the current active workout id or `204 No Content` |
| POST | `/api/workout-sessions/{sessionId}/discard` | Required | Marks an owned, unfinished workout as discarded |
| GET | `/api/workout-sessions/{id}` | Required | Returns owned session details including exercise sets, `startedAt` and nullable `finishedAt` |
| PATCH | `/api/workout-sessions/{sessionId}/exercises/{sessionExerciseId}` | Required | Updates sets for an exercise inside an owned session |
| PATCH | `/api/workout-sessions/{sessionId}/finish` | Required | Finishes an owned workout session |
| POST | `/api/workout-sessions/{sessionId}/exercises` | Required | Adds an accessible exercise to an owned session |
| DELETE | `/api/workout-sessions/{sessionId}/exercises/{sessionExerciseId}` | Required | Removes an exercise from an owned active session |

---

# Authentication

## POST `/api/auth/register`

Creates a new ASP.NET Core Identity user. A valid access JWT is not required.

### Request

```json
{
  "email": "user@example.com",
  "password": "Example123!",
  "termsAccepted": true,
  "privacyPolicyAcknowledged": true,
  "termsVersion": "1.0",
  "privacyPolicyVersion": "1.0"
}
```

Both acknowledgement flags must be true and both version strings must match the backend `LegalDocumentVersions` constants (currently 1.0). The server rejects missing/false flags or non-current versions before creating an account. It stores both dates from the same UTC server timestamp and both version strings from server constants; the client cannot supply acceptance dates. Privacy-policy acknowledgement is not consent. Legacy accounts retain NULL acceptance fields.

The backend creates the Identity user with:

```txt
UserName = request.Email
Email = request.Email
```

Email is therefore the user-facing login identifier and is also stored as the technical Identity username value.

Identity is configured with unique-email enforcement and the following password policy:

```txt
minimum length: 8
requires digit: yes
requires lowercase: yes
requires uppercase: yes
requires non-alphanumeric character: yes
```

`UserManager.CreateAsync()` performs the actual Identity validation and password hashing. The endpoint does not implement custom password hashing.

When the same email already exists, Identity can produce both username and email duplicate errors because `UserName` and `Email` contain the same value. The endpoint filters the technical `DuplicateUserName` error and keeps the email-oriented validation result.

### Responses

- `200 OK` — the user was created successfully.
- `400 Bad Request` — missing email/password, missing/false legal acknowledgements, incorrect document versions, or failed Identity validation (e.g. email already used or weak password). Explicit endpoint validation returns arrays of strings.

The frontend registration page also checks matching passwords and both legal checkboxes before sending the request. Public documents are available at `/terms` and `/privacy-policy` on the frontend. After `200 OK`, it navigates to login with an email-confirmation notice; registration sends an activation link. The registration endpoint itself does not issue JWT or refresh tokens.

---

## POST `/api/auth/login`

Authenticates a user with email and password through ASP.NET Core Identity.

### Request

```json
{
  "email": "user@example.com",
  "password": "example-password"
}
```

### Responses

- `200 OK` — credentials are valid.
- `400 Bad Request` — email or password is empty/invalid input.
- `401 Unauthorized` — credentials are invalid.

Successful response:

```json
{
  "accessToken": "jwt-access-token",
  "expiresAtUtc": "2026-08-20T20:30:00Z"
}
```

Successful login also creates a refresh token using the configured lifetime. Only its SHA-256 hash is persisted in SQL Server; the raw token is returned only through the `refreshToken` cookie configured as `HttpOnly`, `Secure` and `SameSite=Strict`.

The login response intentionally does not reveal whether an email exists.

---

## POST `/api/auth/forgot-password`

Requests an Identity password-reset link.

```json
{ "email": "user@example.com" }
```

- `200 OK` — same confirmation message whether the account exists or not; an email is sent only for an existing account.
- `400 Bad Request` — email is empty/whitespace.
- SMTP failures reach the global exception handler and can return HTTP 500 for existing accounts, leaving an enumeration risk (P0-07).

The backend generates a token with `GeneratePasswordResetTokenAsync`, builds a link using configured `Frontend:Origin` and URL-encoded `userId`/`token`, then calls `IEmailSender`. In Development, MailKit sends to Mailpit at `localhost:1025`; view messages at `http://localhost:8025`. Mailpit does not deliver real email.

---

## POST `/api/auth/reset-password`

Uses a token from the email link to set a new Identity password.

```json
{
  "userId": "6e40dbd4-6f8f-43bc-9522-a041fbe9138d",
  "token": "<password-reset-token>",
  "password": "Example123!"
}
```

- `200 OK` — successful reset.
- `400 Bad Request` — missing data, unknown user, invalid token, or password validation failure.
- When Identity rejects the reset, the current implementation returns an array of `{ "code": "...", "description": "..." }` errors. Unknown users and missing inputs currently return plain-text error messages instead; response unification remains open.

`ResetPasswordAsync` performs token verification and Identity password-policy validation. After a successful reset, all non-revoked refresh tokens for that user are revoked and saved. Already-issued access JWTs remain valid until expiry. The password is sent in the HTTPS request body in production; it must never be included in the reset URL.

---

## POST `/api/auth/confirm-email`

Public request: `{ "userId": "...", "token": "..." }`. Returns 200 on successful or already completed confirmation; 400 on missing fields, unknown account or invalid/expired token for an unconfirmed account. Concurrent confirmations are handled idempotently. Dedicated email confirmation provider has a 24-hour lifetime since 9 December (`4d5f442`); old-provider links require resend.

## POST `/api/auth/resend-confirmation-email`

Public request: `{ "email": "..." }`. Returns the same normal 200 response for confirmed, unconfirmed and unknown accounts; sends a link only to an existing unconfirmed account. Missing email returns 400. SMTP failure/abuse hardening remains open.

Login (after valid credentials) and refresh (after valid cookie/session) reject unconfirmed users with HTTP 403 and `{ "code": "EmailNotConfirmed" }`.

## POST `/api/auth/refresh`

Issues a replacement access JWT when the browser has a valid refresh-token cookie. A valid access JWT is not required.

The endpoint:

1. reads `refreshToken` from the request cookie,
2. hashes the raw value,
3. finds a matching persisted token that has not expired and has not been revoked,
4. resolves the owning Identity user,
5. sets `RevokedAtUtc` on the used token,
6. creates and persists a replacement refresh-token hash,
7. replaces the browser cookie with the new raw refresh token,
8. returns a new access JWT and expiration.

Successful response:

```json
{
  "accessToken": "replacement-jwt-access-token",
  "expiresAtUtc": "2026-08-20T20:45:00Z"
}
```

### Responses

- `200 OK` — refresh succeeded and refresh-token rotation completed.
- `401 Unauthorized` — the cookie is missing/empty, the token does not exist, is expired/revoked, or its user cannot be resolved.

Each successful refresh invalidates the refresh token that was just used and makes the replacement token the active refresh credential.

---

## POST `/api/auth/logout`

Revokes the refresh token represented by the current cookie when a matching non-revoked record exists, deletes the `refreshToken` cookie and returns `204 No Content`.

The endpoint is intentionally idempotent. Missing cookies, unknown tokens and already-revoked tokens still result in `204 No Content` because the requested logged-out end state is already satisfied.

A valid access JWT is not required, so logout can still be attempted when the access token is expired.

### Response

- `204 No Content` — logout processing completed.

---

## POST `/api/auth/accept-documents`

Requires authorization. Accepts `termsAccepted`, `privacyPolicyAcknowledged` (both true), `termsVersion` and `privacyPolicyVersion` (both current). Returns 200 on success or 400 for invalid flags/versions or missing user. Server records UTC timestamps for missing/outdated acknowledgements and preserves already-current dates. Login and refresh responses also include boolean `termsAccepted` and `privacyPolicyAcknowledged` flags. Domain API enforcement remains outstanding.

## GET `/api/auth/me`

Returns the Identity user associated with the validated JWT.

### Response `200 OK`

```json
{
  "id": "6e40dbd4-6f8f-43bc-9522-a041fbe9138d",
  "email": "user@example.com"
}
```

Returns `401 Unauthorized` when the bearer token is missing, invalid or expired, or the authenticated user cannot be resolved.

---

# Exercises

All exercise endpoints require authorization.

An authenticated user may read:

```txt
IsSystem == true
OR
OwnerUserId == currentUser.UserId
```

System/private ownership is additionally protected by the database check constraint:

```txt
(IsSystem = 1 AND OwnerUserId IS NULL)
OR
(IsSystem = 0 AND OwnerUserId IS NOT NULL)
```

## GET `/api/exercises`

Returns system exercises and private exercises owned by the authenticated user.

### Response `200 OK`

```json
[
  {
    "id": "5f6c0e70-2f53-4cb4-9b20-29c9d7e48c0a",
    "name": "Bench Press",
    "muscleGroups": [1, 6],
    "muscleGroupLabels": ["Chest", "Triceps"],
    "isSystem": true
  }
]
```

---

## POST `/api/exercises`

Creates a new private exercise owned by the authenticated user.

### Request

```json
{
  "name": "Incline Dumbbell Press",
  "muscleGroups": [1, 6]
}
```

Validation rejects an empty name, an empty muscle-group collection and unknown enum values.

The endpoint does not accept `IsSystem`. Ownership is assigned by the backend:

```txt
OwnerUserId = currentUser.UserId
IsSystem = false
```

### Response `201 Created`

```json
{
  "id": "5f6c0e70-2f53-4cb4-9b20-29c9d7e48c0a",
  "name": "Incline Dumbbell Press",
  "muscleGroups": [1, 6],
  "muscleGroupLabels": ["Chest", "Triceps"],
  "isSystem": false
}
```

System exercises are not created through this normal user endpoint. The initial system catalog is seeded (100 exercises deployed); ongoing catalog maintenance/versioning is tracked in P2-11 in [todo.md](todo.md).

---

## PATCH `/api/exercises/{exerciseId}`

Updates a private exercise owned by the authenticated user.

### Request

```json
{
  "name": "Dumbbell Bench Press",
  "muscleGroups": [1, 6]
}
```

The endpoint does not accept `IsSystem` and does not change exercise ownership. It resolves the target only when:

```txt
Exercise.Id == exerciseId
AND Exercise.OwnerUserId == currentUser.UserId
AND Exercise.IsSystem == false
```

Returns `404 Not Found` when the exercise does not exist, is owned by another user, or is a system exercise.

---

## GET `/api/exercises/{exerciseId}/lastTraining`

Returns the current user's latest finished, non-discarded workout containing the accessible exercise, ordered by session StartedAt descending (session-exercise ID breaks ties). Sets are ordered by setNumber. Empty GUID returns 400; missing or inaccessible exercise returns 404.

Example 200 response:

```json
{"startedAt":"2026-12-16T10:00:00Z","sets":[{"id":"39a38b2d-b8de-43af-b39c-487aeacb7a37","reps":8,"weight":80,"setNumber":1}]}
```

No history returns 200 with `{"startedAt":null,"sets":[]}`. Weight and reps may be null.

## GET `/api/exercises/{exerciseId}/history`

Returns exercise history grouped by workout session.

The endpoint first verifies that the exercise is system-wide or owned by the authenticated user. It then returns only matching workout sessions where:

```txt
WorkoutSession.UserId == currentUser.UserId
WorkoutSession.FinishedAt != null
WorkoutSession.DiscardedAt == null
```

This means a shared system exercise can be visible to multiple users while each user sees only their own training history.

### Response `200 OK`

```json
{
  "name": "Bench Press",
  "id": "5f6c0e70-2f53-4cb4-9b20-29c9d7e48c0a",
  "workouts": [
    {
      "id": "ecfd3a0e-06d8-4e4b-97f6-9dfe5e28ad79",
      "workoutDate": "2026-08-09T10:00:00Z",
      "sets": [
        {
          "id": "39a38b2d-b8de-43af-b39c-487aeacb7a37",
          "reps": 8,
          "weight": 80,
          "setNumber": 1
        }
      ]
    }
  ]
}
```

Returns `404 Not Found` when the exercise does not exist or is not accessible to the current user.

---

# Muscle groups

## GET `/api/muscle-groups`

Requires authorization and returns the `MuscleGroup` enum as value/label pairs.

Current values:

| Value | Label |
| ----- | ----- |
| 1 | Chest |
| 2 | Back |
| 3 | Legs |
| 4 | Shoulders |
| 5 | Biceps |
| 6 | Triceps |
| 7 | Core |
| 8 | FullBody |

---

# Workout templates

Since `2875e5d`, free-text workout notes are not accepted as a supported request field or returned in template/session responses. The corresponding entity properties and database columns were removed on 21 December 2026 via `20261221162949_RemoveWorkoutNotes`. Notes are not part of the supported API contract.

All workout-template endpoints require authorization. A user can access only templates where:

```txt
WorkoutTemplate.UserId == currentUser.UserId
```

## GET `/api/workout-templates`

Returns templates owned by the authenticated user.

### Response `200 OK`

```json
[
  {
    "id": "4eb84d11-8f8d-4e3e-9f4c-94849f7a4c71",
    "title": "FBW A"
  }
]
```

---

## POST `/api/workout-templates`

Creates a template and assigns:

```txt
UserId = currentUser.UserId
```

The frontend does not provide the owner id.

### Request

```json
{
  "title": "FBW A",
  "exercises": [
    {
      "exerciseId": "5f6c0e70-2f53-4cb4-9b20-29c9d7e48c0a",
      "plannedSets": 3,
      "order": 1
    }
  ]
}
```

Referenced exercises must be system exercises or private exercises owned by the authenticated user. Duplicate exercise ids are rejected, and every exercise must have `plannedSets > 0`. Exercise order is normalized by the backend after sorting the request by `order`.

### Response `201 Created`

```json
{
  "id": "4eb84d11-8f8d-4e3e-9f4c-94849f7a4c71"
}
```

---

## GET `/api/workout-templates/{id}`

Returns template details only when the template belongs to the authenticated user.

### Response `200 OK`

```json
{
  "id": "4eb84d11-8f8d-4e3e-9f4c-94849f7a4c71",
  "title": "FBW A",
  "exercises": [
    {
      "exerciseId": "5f6c0e70-2f53-4cb4-9b20-29c9d7e48c0a",
      "exerciseName": "Bench Press",
      "plannedSets": 3,
      "order": 1
    }
  ]
}
```

Returns `404 Not Found` for a missing template or a template owned by another user.

---

## PATCH `/api/workout-templates/{id}`

Updates an owned template using the full requested exercise state.

Validation rejects:

- an empty title,
- an empty exercise list,
- duplicate exercises,
- `plannedSets <= 0`,
- exercises that are neither system-wide nor owned by the authenticated user.

Existing template exercises missing from the request are removed, existing entries are updated and new entries are added. Order is normalized by the backend.

### Response `204 No Content`

---

# Workout sessions

All workout-session endpoints require authorization.

A session is the ownership boundary for its nested `WorkoutSessionExercise` and `WorkoutSessionSet` records:

```txt
WorkoutSession
  -> WorkoutSessionExercise
      -> WorkoutSessionSet
```

Once a session has been resolved with `WorkoutSession.UserId == currentUser.UserId`, nested session exercises/sets are accessed through that owned session.

Each `WorkoutSessionExercise` stores `ExerciseNameSnapshot` so historical workout data remains readable after the source exercise name changes.

## GET `/api/workout-sessions`

Returns the authenticated user's finished sessions ordered by start date descending.

Only records with `FinishedAt != null && DiscardedAt == null` are returned.

### Response `200 OK`

```json
[
  {
    "id": "ecfd3a0e-06d8-4e4b-97f6-9dfe5e28ad79",
    "startedAt": "2026-08-09T10:00:00Z",
    "finishedAt": "2026-08-09T10:45:00Z",
    "exerciseCount": 4,
    "setCount": 16,
    "totalVolume": 8450,
    "durationMinutes": 45
  }
]
```

---

## POST `/api/workout-sessions`

Starts a workout session and assigns:

```txt
UserId = currentUser.UserId
```

If `workoutTemplateId` is provided, the template must belong to the authenticated user. Every exercise must be system-wide or owned by the authenticated user. An empty exercise list and duplicate exercise ids are rejected. The POST handler also rejects negative `reps` and `weight` values when provided. Both `0` and `null` are accepted, consistent with the session-set PATCH handler.

### Request

```json
{
  "workoutTemplateId": "4eb84d11-8f8d-4e3e-9f4c-94849f7a4c71",
  "exercises": [
    {
      "exerciseId": "5f6c0e70-2f53-4cb4-9b20-29c9d7e48c0a",
      "sets": [
        {
          "setNumber": 1,
          "weight": null,
          "reps": null
        }
      ],
      "sessionExerciseId": "00000000-0000-0000-0000-000000000000"
    }
  ]
}
```

The backend generates session, session-exercise and set ids and normalizes exercise/set order. `ExerciseNameSnapshot` is copied from the selected exercise. Validation failures return `400 Bad Request`, including a non-owned template and inaccessible exercises. When the user already has a session with `FinishedAt == null && DiscardedAt == null`, the endpoint returns `409 Conflict` instead of creating another active session.

### Response `201 Created`

```json
{
  "id": "ecfd3a0e-06d8-4e4b-97f6-9dfe5e28ad79"
}
```

---

## GET `/api/workout-sessions/active`

Returns the id of the authenticated user's session satisfying `FinishedAt == null && DiscardedAt == null`.

- `200 OK` — JSON GUID identifying the active workout.
- `204 No Content` — no active workout exists.
- `401 Unauthorized` — no valid access token.

The React start-workout page checks this endpoint before offering the choice of a template or empty workout. When an active session exists, the user can resume it or choose to discard it.

---

## POST `/api/workout-sessions/{sessionId}/discard`

Sets `DiscardedAt = DateTime.UtcNow` on an owned, unfinished session, preserving the record and its exercise data.

- `204 No Content` — discarded successfully, or the session was already discarded. A repeated discard does not replace the original timestamp.
- `400 Bad Request` — empty session id.
- `404 Not Found` — missing or non-owned session.
- `409 Conflict` — the session was already finished.

Discarded sessions are excluded from the active lookup, the completed-workout list and exercise history; exercise modifications and finishing are rejected.

---

## GET `/api/workout-sessions/{id}`

Returns exercises and sets together with `id`, `workoutTemplateId`, `startedAt` and nullable `finishedAt`, only when the session belongs to the authenticated user. The same details endpoint supplies active-session editing and the frontend summary view; there is no separate backend `/summary` endpoint.

Exercise names are returned from `ExerciseNameSnapshot`, not the current `Exercise.Name` value.

Returns `404 Not Found` when the session cannot be resolved for the current user.

---

## PATCH `/api/workout-sessions/{sessionId}/exercises/{sessionExerciseId}`

Updates the full set state for one exercise inside an owned session.

The request contains:

```json
{
  "sets": [
    {
      "id": "39a38b2d-b8de-43af-b39c-487aeacb7a37",
      "setNumber": 1,
      "reps": 8,
      "weight": 80
    }
  ]
}
```

Validation rejects:

- an empty set list,
- negative reps or weight,
- empty set ids,
- duplicate set ids.

Sets missing from the request are removed, existing sets are updated and new set ids are added. `SetNumber` is recalculated sequentially from request array order, regardless of the supplied `setNumber` values. The endpoint returns `200 OK` on success, `400 Bad Request` for the validation failures above, and `404 Not Found` if the owned session or its requested exercise cannot be found. Updating a finished or discarded session is rejected with `409 Conflict`.

---

## PATCH `/api/workout-sessions/{sessionId}/finish`

Finds the session using both `sessionId` and `currentUser.UserId` and sets:

```txt
FinishedAt = DateTime.UtcNow
```

Returns `400 Bad Request` for an empty id and `404 Not Found` when the session cannot be found by the current user (including a session owned by someone else). A successful finish returns `200 OK`. Repeated calls are idempotent: if `FinishedAt` is already set, the endpoint returns `200 OK` without saving or overwriting the original completion time. Discarded sessions cannot be finished (`409 Conflict`).

---

## POST `/api/workout-sessions/{sessionId}/exercises`

Adds an exercise to an owned workout session.

The selected source exercise must satisfy:

```txt
Exercise.IsSystem == true
OR
Exercise.OwnerUserId == currentUser.UserId
```

The endpoint rejects duplicate exercises in the same session (`409 Conflict`) and edits to finished or discarded sessions (`409 Conflict`). An empty session id or exercise id returns `400 Bad Request`; missing or non-owned sessions and missing/inaccessible exercises return `404 Not Found`. A new session exercise receives the next order value, an `ExerciseNameSnapshot` and one empty initial set. Success returns `200 OK` with the created `WorkoutSessionExerciseResponseDto`.

---

## DELETE `/api/workout-sessions/{sessionId}/exercises/{sessionExerciseId}`

Removes an exercise from an owned workout session.

The endpoint rejects deletion when:

- the session has already been finished or discarded,
- the session exercise does not exist,
- the exercise is the last remaining exercise in the session.

An empty session id or session-exercise id returns `400 Bad Request`; a missing/non-owned session or missing session exercise returns `404 Not Found`; deleting from a finished/discarded session or deleting the last exercise returns `409 Conflict`. After successful deletion, remaining exercise order values are recalculated sequentially and associated sets are deleted.

### Response `204 No Content`

---

# Frontend request flow

Protected domain requests use `frontend/src/api/fetchApi.ts`.

The wrapper preserves the caller's `RequestInit`, converts existing headers to a `Headers` object and attaches the current access token when available.

If the first request returns anything other than `401 Unauthorized`, that response is returned directly. On `401`, the wrapper first checks whether another request has already replaced the access token in `localStorage`. If so, it retries once with the newer token.

Otherwise all concurrent unauthorized requests share one module-level `refreshPromise`. The first request starts `refreshAccessToken()` and the others await the same promise. The refresh call uses native `fetch` with `credentials: "include"`, stores the new access token/expiration on success, and the original request is retried once with the replacement bearer token.

If refresh fails, stale local access-token data is removed and the original unauthorized response is returned. The refresh endpoint is never called through `fetchApi`, preventing recursive `401 -> refresh` loops.

`AuthProvider` also uses `fetchApi` for startup `/api/auth/me` validation. Therefore a page refresh can recover an authenticated session even when the access token is missing or stale, as long as the HttpOnly refresh cookie is still valid.

Registration uses the centralized API base URL but intentionally calls the public registration endpoint directly. On successful registration, the page reuses `AuthProvider.login()` rather than duplicating token/session setup logic.

---

# Current limitations

- Initial system exercise seeding is implemented; ongoing catalog maintenance is tracked in P2-11.
- Password reset and production SMTP verified; P0-01/03 closed. Email confirmation implemented with dedicated provider and tests; remaining production acceptance and frontend handling are tracked in P0-04.
- Auth integration tests cover registration, login and password recovery/reset, including refresh-token revocation. Refresh/logout edge cases and broader ownership and concurrency tests remain open (P1-03, P1-23, P0-09).
- Access JWTs remain in localStorage; storage review and offline logout hardening remain open (P1-04, P1-05).
- Global unexpected-error handling is implemented; expected error contracts remain heterogeneous (P1-20).
- Validation is currently in endpoint handlers and Identity. No commitment to FluentValidation or later major features is implied.

See [todo.md](todo.md) for the authoritative backlog and [ROADMAP.md](ROADMAP.md) for release gates.
