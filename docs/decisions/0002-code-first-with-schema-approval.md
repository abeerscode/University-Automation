# ADR-0002: Code-first EF Core migrations behind a schema approval gate

- Status: Accepted
- Date: 2026-12-19
- Requirement IDs: SR-25, NFR-DAT-01, NFR-DAT-02, BR-42

## Context

The UAS is database-centred and its data must last for decades (academic records are permanent). The product
owner wants to approve every table design before it reaches the database.

## Decision

1. For each schema key in `docs/progress.md` (SEC1, ACA1, ...), Claude writes the tables in
   `docs/database/schema/<module>.md` using the `design-schema` skill and stops.
2. The product owner reviews and sets the key to `Approved` in `docs/database/approvals.md`. Only the
   product owner edits that file; a hook blocks Claude from editing it.
3. Claude then creates entities, configurations and a migration named `<KEY>_<Name>` with the
   `create-migration` skill. A hook blocks `dotnet ef migrations add` for any key that is not approved.
4. A committed migration is never edited. A later change to an approved design goes through a new key
   (for example `ACA1a`) and a new approval.

## Consequences

- No table reaches the database without a human decision.
- Claude cannot run ahead into a module whose schema is pending; it continues with other approved work.
