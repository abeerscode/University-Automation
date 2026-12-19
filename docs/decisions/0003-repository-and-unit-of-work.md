# ADR-0003: Repositories and a unit of work in UA.DataAccess

- Status: Accepted
- Date: 2026-12-19
- Requirement IDs: SR-12, NFR-REL-01, NFR-DAT-01

## Context

The provided skeleton has `UA.DataAccess/Interface/Common` and `UA.DataAccess/Implementation/Common`,
and UA.Facade references UA.DataAccess. The product owner asked to follow that structure.

## Decision

- `Interface/Common`: `IRepository<T>` and `IUnitOfWork`. `Implementation/Common`: `Repository<T>` and
  `UnitOfWork` over `UniversityAutomationDbContext`.
- Module repositories (`Interface/<Module>/I<Entity>Repository`, `Implementation/<Module>/...`) exist only
  when a module needs queries that the generic repository cannot express cleanly.
- Facade services depend on these interfaces and never on `UniversityAutomationDbContext`.
- One use case calls `IUnitOfWork.SaveChangesAsync()` once. Multi-step operations (admission closure,
  readmission, result publication) use `IUnitOfWork.ExecuteInTransactionAsync` (SR-12).

## Consequences

- Facade services are unit-testable with faked repositories.
- Transactions and audit happen in one place.
