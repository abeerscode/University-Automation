# ADR-0004: Cookie authentication in one MVC host; no separate API project

- Status: Accepted
- Date: 2026-12-19
- Requirement IDs: FR-SEC-01, FR-SEC-03, FR-SEC-04, NFR-SEC-01, SR-19

## Context

The skeleton contained a UA.API minimal-API project. The product owner decided the UAS is a cookie-based web
application, and the API has no role in it.

## Decision

- UA.API was removed from the solution.
- UA.Web.UI is the only host. It uses ASP.NET Core cookie authentication against users stored in the UAS
  database. ASP.NET Core Identity's UI and tables are not used; the user tables follow the approved SEC1 schema.
- The payment gateway callback (SR-19, NFR-INT-01) is an anonymous MVC endpoint in the Finance area that
  verifies the gateway signature instead of an antiforgery token.
- Background jobs run as hosted services in the same process (ADR-0007).

## Consequences

- One deployment unit, one authentication scheme.
- A future mobile app would need a new API project; that is outside the current scope.
