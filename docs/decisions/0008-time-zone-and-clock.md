# ADR-0008: One clock, Asia/Dhaka

- Status: Accepted
- Date: 2026-12-19
- Requirement IDs: SR-21, BR-02, BR-09, NFR-MNT-02

## Context

Deadlines (registration windows, due dates, the 7-year limit, result deadlines) are dates in Bangladesh time.
Tests must be able to fix "now".

## Decision

- `UA.Framework/Time/IClock` with `Now` (Asia/Dhaka `DateTimeOffset`) and `Today` (`DateOnly`).
- Only `DhakaClock` reads the system clock. `DateTime.Now`, `DateTime.UtcNow` and `DateTimeOffset.Now`
  anywhere else fail `.claude/hooks/check-architecture.sh`.
- Tests use a fixed fake clock.

## Consequences

- Date rules are deterministic in tests.
