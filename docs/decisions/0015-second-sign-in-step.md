# ADR-0015: A second cookie between the password and the code

- Status: Proposed
- Date: 2026-12-21
- Requirement IDs: FR-SEC-02, FR-SEC-01, NFR-SEC-01

## Context

FR-SEC-02 asks some roles for a second step at sign-in. SEC1 settled the method: a code of 6 digits by email or SMS.
Between the password and the code the site must remember who gave the right password, without signing them in.
ADR-0004 speaks of one authentication scheme.

## Decision

- A second cookie scheme, `UAS.PendingSignIn`, carries only the user ID and the security stamp for at most 15 minutes. It is
  encrypted, HttpOnly, Secure and SameSite=Lax, like the main cookie.
- It is never the default scheme and no policy names it, so it opens no protected page. The main cookie of ADR-0004 stays
  the only one that signs a person in.
- The code is stored only as a bcrypt hash, because a fast hash of 6 digits could be reversed at once.
- Wrong codes count as failed sign-ins (FR-SEC-01), also across new codes.

## Consequences

- This changes one point of ADR-0004: there are now two cookie schemes, but still one kind of session.
- Nobody with such a role can sign in while no message can be sent. An email or SMS provider (Q-02) must be set up before
  the first deployment.
