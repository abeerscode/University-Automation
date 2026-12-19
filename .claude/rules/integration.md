---
paths:
  - "src/Library/UA.Integration/**"
---
# Rules for UA.Integration

- This project implements ports declared in `UA.Facade/Interface/Integration`. Each adapter lives in its
  folder: `Messaging/`, `Storage/`, `Reporting/`, `Import/`, `Security/`, `Payments/`, `BackgroundJobs/`.
- No business rules: adapters move bytes and call services; decisions stay in the Facade.
- A third-party library is added only when an Accepted ADR names it (ADR-0009). Until then, implement a fake
  adapter (for example `LoggingEmailSender`, `FakePaymentGateway`) registered for Development.
- Secrets (SMTP, SMS, gateway keys) come from configuration or environment variables, never from code or
  committed `appsettings*.json`.
- Messaging: queue first, send in a background job, retry after 5, 15, 60 minutes, then mark Failed
  (NFR-INT-07); never send the same event twice to one recipient (NFR-INT-09); no marks, grades or amounts
  by SMS (NFR-PRV-04).
- Payments: verify every callback's signature, identify by gateway transaction ID, make repeats idempotent,
  hold amount mismatches (NFR-INT-01 to NFR-INT-06). Store no card data.
- Background jobs (ADR-0007) store their state and progress in the database and survive a restart.
- Storage: enforce file type and size limits; files are never served from a public folder without a check.
