# GymAssistant — production workout observations, 8 December 2026

Owner's first full real workout on production: 77 minutes, six exercises, 17 sets. This is a manual owner smoke test, not independent beta feedback or proof of complete data integrity. Priorities are recorded in [todo.md](todo.md).

## Defects and observations

| Finding | Status / task |
| --- | --- |
| Muscle groups failed to load on first attempt to create private exercise | P1-29, intermittent; reproduce, inspect request, show retry/error/loading |
| Accidental finish possible | P1-30; confirm finish and deletion of exercises containing recorded sets |
| Third pull-up set recorded as 8 instead of intended 10 reps | P1-31; owner suspects input error, not confirmed; escalate if application-induced |
| Polish count label `1 serie` rather than `1 seria` | P3-29 |

## Training improvements

- Previous-workout results and copying loads/reps: P2-12, P2-22, P2-23.
- Rest timer and active-session exercise order: P2-24/25.
- Tracking types: P2-16, including isometric duration, bodyweight vs zero external load, total/per-side/per-dumbbell load semantics.
- Private exercise rename (e.g. Back Lever to Straddle Back Lever): P2-52; backend editing already exists according to technical docs, UI/semantics to verify.
- Correct sets in finished workouts: P2-53; design dedicated safe editing flow.
- Smaller cards, better screen use, completed exercise indicators, distinction between empty and done sets, compact history headers: P2-21/30/31/32. Destructive confirmations: P1-30/P2-33.

## Workout summary concept (P2-28)

Example supplied by owner, not a verified database export:

| Metric | Example |
| --- | ---: |
| Duration | 1 h 17 min |
| Exercises | 6 |
| Sets | 17 |
| Reps (excluding isometric seconds) | 144 (reported; not independently verified) |

| Exercise | Sets | Example display |
| --- | ---: | --- |
| Straddle Back Lever | 2 | 8 s |
| Pull-ups | 3 | +10 kg × 5 |
| Dips | 3 | +20 kg × 4 |
| Barbell bench press | 3 | 60 kg × 8 |
| Row | 3 | 30 kg × 8 / side |
| Lateral raises | 3 | 10 kg × 8 |

Use compact cards, elapsed time, drill-down into sets and correct measurement units. Decide whether the representative set is best, last or another metric; do not mix seconds/repetitions or incompatible load semantics. Coordinate with P2-16.

## Maintenance

Discarded-workout retention/cleanup and possible shared scheduled cleanup mechanism (P3-30), cascade verification (P1-09), unconfirmed accounts after seven days (P3-01), expired/revoked refresh tokens (P3-02). Manual test accounts may be recreated by the owner; never delete real accounts or linked data without checking ownership and intended disposition.

## Smoke-test outcomes

Owner reported successful password reset, login, starting a workout, adding system exercises, entering weights/reps, adding sets, navigation between exercises, finishing, viewing summary and exercise history. Muscle-group retrieval had a failure; exact consistency of all set values requires verification. No assertion that all P0-14 checks passed.

## Feedback and sequencing

Owner found the active workout generally usable; summary was not particularly informative. Investigate data consistency and muscle-group retrieval and protect accidental finish/deletion first, then previous results, tracking semantics, summary, timer and UI polish. Do not make all P2/P3 enhancements public-release blockers. Closed beta with independent users remains pending.
