---
name: create-migration
description: Turn an approved UAS schema key into entities, EF Core configurations, seed data, a migration and database tests. Use right after a key shows Approved in docs/database/approvals.md.
---

1. **Confirm approval.** Read `docs/database/approvals.md`. If the key is not `Approved`, stop and say so.
   Read the key's section in `docs/database/schema/<module>.md` and any notes in the approvals row.
2. **Entities** in `src/Library/UA.Entities/<Module>/` exactly as designed (names, types, nullability),
   following `.claude/rules/entities.md`.
3. **Configurations** in `src/Library/UA.DataAccess/Data/Configurations/<Module>/`: schema, table, key, lengths,
   precision, indexes, unique indexes, check constraints, relationships with `DeleteBehavior.NoAction`,
   `RowVersion` as concurrency token, enums as strings. Add the `DbSet`s to `UniversityAutomationDbContext`.
4. **Seed** the reference rows the design lists (`Data/Seed/`).
5. **Build**: `dotnet build src/UA.slnx`.
6. **Migration**:
   `dotnet ef migrations add <KEY>_<ShortName> --project src/Library/UA.DataAccess --startup-project src/Presentation/UA.Web.UI --output-dir Migrations`.
   Read the generated migration and compare it with the design: every table, column, type, index and
   constraint. If anything differs, fix the configuration, remove the migration with
   `dotnet ef migrations remove ...` (only while it is uncommitted) and generate it again.
7. **Apply** to the local Docker database: `dotnet ef database update --project src/Library/UA.DataAccess --startup-project src/Presentation/UA.Web.UI`.
8. **Tests** in `src/Tests/UA.DataAccess.Tests/<Module>/`: migrations apply on a new test database (ADR-0017); each table
   exists with its keys; one insert and read-back per aggregate; a unique index rejects a duplicate; a
   protected entity cannot be hard-deleted. Run `dotnet test src/Tests/UA.DataAccess.Tests`.
9. **Tick and commit.** Tick the `SCHEMA <KEY>` line in `docs/progress.md` and remove its "design ready" note.
   Then make one local commit on `main`, including the tick, with message
   `<KEY>: entities, configurations and migration`. Never push.

Never edit a migration that is already committed. A design change needs a new key and a new approval.
