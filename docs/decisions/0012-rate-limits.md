# ADR-0012: Rate limits per address and user name

- Status: Proposed (the product owner agreed to the limits in Q-07)
- Date: 2026-12-20
- Requirement IDs: NFR-SEC-05, FR-SEC-01

## Context

NFR-SEC-05 limits sign-in, password reset, result search and document verification to 10 requests per minute per
address. A computer lab on the campus network shares one public address, so on registration day the eleventh student
in a minute would be refused.

## Decision

- Sign-in and the request for a reset link, which carry a user name: 10 requests per minute per address and user
  name together, and 300 per minute per address for all names.
- Setting the new password, the code at sign-in (FR-SEC-02), the result search and the document verification carry no user name and keep 10 requests
  per minute per address.
- The limits are constants in `UA.Web.UI/Infrastructure/RateLimiting/RateLimits.cs`.

## Consequences

- A lab can sign in at the same time. Someone who guesses passwords of many accounts from one address gets 300
  tries a minute instead of 10, but each account still locks after 5 failures (FR-SEC-01).
- The limiter reads the posted form before the action runs, so those two actions accept only small requests.
