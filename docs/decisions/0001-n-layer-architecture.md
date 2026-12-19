# ADR-0001: N-layer solution with a Facade business layer

- Status: Accepted
- Date: 2026-12-19
- Requirement IDs: SR-01, SR-02, SR-04

## Context

The UAS is one web application with eight modules on one shared database (SR-01, SR-02). The product owner
provided a solution skeleton (`src/UA.slnx`) with Presentation, Business, Library and Tests folders.

## Decision

Keep the provided layering: UA.Web.UI → UA.Facade → UA.DataAccess → UA.Entities, with UA.Framework for
cross-cutting types and UA.Integration for adapters that implement ports defined in
`UA.Facade/Interface/Integration`. The allowed references are listed in `docs/architecture.md` section 1 and
are checked by `.claude/hooks/check-architecture.sh`.

## Consequences

- Business rules exist in one place (Facade/Rules), so every module applies them the same way (BR-01).
- Web.UI cannot reach the database directly, so every request passes the Facade's scope checks (SR-04).
- Adding an external service means adding a port in Facade and an adapter in Integration.
