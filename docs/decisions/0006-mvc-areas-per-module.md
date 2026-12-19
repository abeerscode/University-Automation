# ADR-0006: One MVC area per module; public website at the root

- Status: Accepted
- Date: 2026-12-19
- Requirement IDs: FR-WEB-01, SR-04, NFR-USA-01

## Context

`Program.cs` already maps the route `{area:exists}/{controller}/{action}/{id?}`. The UAS has eight modules
and a public website that needs no sign-in.

## Decision

- Areas: `Admission`, `Students`, `Academics`, `Examinations`, `Finance`, `Faculty`, `Administration`,
  `Website` (CMS management for editors).
- The public website (home, programs, notices, admission circular, result search, document verification)
  uses the root `Controllers/` with `[AllowAnonymous]`.
- Each area has its own `_ViewStart`/navigation partial; the shared layout shows only the areas the
  signed-in user's roles allow.
- Applicants and students see portal pages inside the Admission and Students areas, filtered to their own data.

## Consequences

- Module code stays together in Web.UI just as it does in Facade and DataAccess.
