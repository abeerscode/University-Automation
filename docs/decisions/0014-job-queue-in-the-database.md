# ADR-0014: Jobs are queued in the database by the Facade

- Status: Proposed (changes one point of ADR-0007)
- Date: 2026-12-20
- Requirement IDs: SR-12, SR-15, FR-SEC-13

## Context

ADR-0007 says that the Facade queues work through a port `IJobQueue`, which UA.Integration would implement. But the queue is
the table `sec.BackgroundJob`, and UA.Integration may not use UA.DataAccess. A port would therefore have to call back into the Facade.

## Decision

- A Facade service adds the row of `sec.BackgroundJob` itself, through the repository, in the same save as its other changes.
  The job is queued exactly when the action is saved.
- The hosted services of UA.Integration call a Facade service that takes the next job. The rest of ADR-0007 stays.
- There is no `IJobQueue`.

## Consequences

- The backups (FR-SEC-13) work this way already. If this decision is refused, only `BackupService` and `BackupJobService` change.
- A queue outside the database would need a port after all.
