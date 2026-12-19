# ADR-0007: Background jobs as hosted services in the Web.UI process

- Status: Accepted
- Date: 2026-12-19
- Requirement IDs: SR-15, SR-16, NFR-INT-03, NFR-INT-07

## Context

Long jobs (seat plans, result processing, bulk registration, imports), the notification queue and payment
status polling must run in the background (SR-15). With UA.API removed there is no separate worker host.

## Decision

- Jobs are `BackgroundService` classes in `UA.Integration/BackgroundJobs`, registered by
  `AddUniversityAutomationIntegration()` and hosted by UA.Web.UI.
- Facade enqueues work through the `IJobQueue` port; job state (queued, running, completed, failed,
  percentage) is stored in the database so the UI can show it and a restart can resume it.
- Notification sending retries after 5, 15 and 60 minutes (NFR-INT-07) and never blocks the business action
  (NFR-INT-08).

## Consequences

- One process to deploy. If load later requires it, the same job classes can move to a worker host.
