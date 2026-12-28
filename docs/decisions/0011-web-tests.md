# ADR-0011: A test project for the web host

- Status: Accepted (product owner, questions.md Q-09). The container part is replaced by ADR-0017.
- Date: 2026-12-19
- Requirement IDs: FR-SEC-01, NFR-SEC-01, NFR-SEC-05, NFR-INT-01

## Context

Some requirements can only be tested through the running web host: the rate limit (NFR-SEC-05, whose verification
is "Automated test"), the cookie flags and timeout, the end of a session after a new password, and later the
payment callback. Section 6 of `docs/architecture.md` plans WebApplicationFactory tests for them, but no test project
may reference UA.Web.UI and no ADR names the package they need. Until now these points were checked by hand.

## Decision

- Add `src/Tests/UA.Web.UI.Tests` (xUnit v3), which references UA.Web.UI.
- Add the package `Microsoft.AspNetCore.Mvc.Testing` (MIT licence, part of ASP.NET Core, version 10.0.x).
- Use Testcontainers for its database, as in ADR-0005.
- Test only sign-in, session, rate limit, access by role and the payment callback there. Rules stay in
  UA.Facade.Tests.

## Consequences

- The product owner accepts this ADR and adds `UA.Web.UI.Tests` to the architecture check script, which Claude may
  not edit. Claude then adds the project to the table in `docs/architecture.md`.
- The test run takes longer, because the site starts against its own database container.
