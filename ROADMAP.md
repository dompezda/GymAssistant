# GymAssistant — 1.X roadmap

Updated: 1 December 2026. This is a release-direction document, not a second backlog. [todo.md](todo.md) is authoritative for task IDs, priorities and completion counts. No fixed dates or commitments beyond 1.X.

## Current baseline — deployed, not publicly released

.NET 10 API, React frontend, Azure hosting, CI/CD, 100 seeded exercises, registration/login/refresh/logout, locally tested password reset, workout templates, active workout lifecycle and history are implemented. Global unexpected-error handling is committed. Deployment and production verification are distinct from implementation.

## Gate 1 — public-release blockers

Complete all open P0 tasks in the backlog, including promoted P1-12. Follow the near-term order in TODO: post-idle SQL verification, session recovery verification, production SMTP, Data Protection, password reset and email confirmation, abuse protection, security/ownership review, operational checks, privacy and smoke testing. Do not treat the initial successful Basic-tier login as closure of the SQL issue.

## Gate 2 — closed beta and public release

Run closed beta (P1-28) with 3–5 testers after critical safety and privacy requirements are met. Resolve critical findings before public release (P2-51). P1 items improve reliability; P2/P3 are not blanket prerequisites. Public release is not implied by the existing live deployment.

## Subsequent 1.X improvements

Prioritize account management, operational reliability, workout UX, exercise catalog and tracking types, history, accessibility and automated testing according to TODO. Preserve dependencies such as P2-12 before P2-22/P2-23. Assign specific minor versions only when scope is agreed; earlier v1.1 ideas are not a separate commitment.

## Documentation maintenance

Update TODO when a task changes status; close only when its acceptance checks are met. Keep README and technical references descriptive of current behavior, DEPLOYMENT focused on infrastructure and verification, and CHANGELOG historical. Avoid copying task lists into other files.
