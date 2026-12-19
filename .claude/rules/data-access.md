---
paths:
  - "src/Library/UA.DataAccess/**"
---
# Rules for UA.DataAccess

- Build only tables that are `Approved` in `docs/database/approvals.md`, exactly as designed in
  `docs/database/schema/<module>.md`. A difference needed in code means a new schema key and a new approval.
- Configuration: one `IEntityTypeConfiguration<T>` per entity in `Data/Configurations/<Module>/`. Set the
  database schema (`aca`, `exm`, ...), table name, key, lengths, precision, required, indexes, unique indexes,
  check constraints, relationships and `DeleteBehavior.NoAction` there.
- Repositories: generic `IRepository<T>`/`Repository<T>` in `Interface/Common`/`Implementation/Common`.
  A module repository exists only for queries the generic one cannot express cleanly.
- No business rules here: no grade calculation, eligibility, fee logic or status decisions.
- Reads use `AsNoTracking()`. No lazy loading. Load related data explicitly with `Include` or projection.
- Interceptors in `Data/Interceptors/`: audit (sets Created/Updated fields, writes audit entries for audited
  entities) and no-hard-delete for protected entities (BR-42).
- Seed reference data (departments, grading scale, attendance scale, configuration defaults) in `Data/Seed/`
  through `HasData` or an idempotent seeder, as the schema file says.
- Migrations: created only with `dotnet ef migrations add <KEY>_<Name>` (the hook checks the key). Never edit a
  committed migration; never hand-write a migration file; never call `EnsureCreated`.
- Every new configuration gets a test in UA.DataAccess.Tests that applies migrations to the container and
  checks the table, keys and one round-trip insert.
