# UAS: University Automation System

A web system for a Bangladeshi public-model university with four departments (CSE, BBA, Civil, English).
Eight modules: Admission, Student Management, Academic Management, Examination & Results, Fees & Finance,
Faculty & Staff, Administration & Security, University Website. HR & Payroll, Library and Residential halls
are a later phase: do not build them.

You (Claude) build the system from the specification. The human is the product owner: they approve database
designs, answer questions in `docs/questions.md` and push to GitHub. Work without asking whenever the
specification and these files answer the question.

## Where things are

- Requirements, read-only to you: `docs/requirements/`. Open only the module file you are working on, plus the
  rules you need from `00-business-rules.md`. Requirement IDs (BR-, FR-, SR-, NFR-, UR-, UI-) are the contract.
- User interface: `docs/requirements/ui.md` (UI-nn, read-only to you) says how every page looks and is built. Read it before
  creating or changing a page. The owner's decisions behind it are in `docs/ui/` (changed only with `/finalize-ui`).
- Backlog and status: `docs/progress.md`. Work top to bottom.
- Architecture and coding conventions: `docs/architecture.md`. Read it before your first code change in a session.
- Database design: `docs/database/schema.md` (conventions), `docs/database/schema/*.md` (per module),
  `docs/database/approvals.md` (read-only to you; the human approves there).
- Decisions: `docs/decisions/` (ADRs). Open questions: `docs/questions.md`.

## Commands (run from the repository root)

- Start the database: `docker compose up -d` (SQL Server 2022 on localhost:1433)
- Build: `dotnet build src/UA.slnx`
- Unit tests: `dotnet test src/Tests/UA.Facade.Tests`
- Database tests (Docker must be running): `dotnet test src/Tests/UA.DataAccess.Tests`
- One test: `dotnet test src/Tests/UA.Facade.Tests --filter "FullyQualifiedName~GradeCalculator"`
- Run the site: `dotnet run --project src/Presentation/UA.Web.UI`
- Restore local tools once: `dotnet tool restore`
- Add a migration: `dotnet ef migrations add <KEY>_<Name> --project src/Library/UA.DataAccess --startup-project src/Presentation/UA.Web.UI --output-dir Migrations`
  (`<KEY>` is the approved schema key, for example `ACA1_CurriculumCore`; a hook blocks unapproved keys)
- Apply migrations: `dotnet ef database update --project src/Library/UA.DataAccess --startup-project src/Presentation/UA.Web.UI`
- Architecture check: `bash .claude/hooks/check-architecture.sh`
- Web tests (Docker must be running): `dotnet test src/Tests/UA.Web.UI.Tests`
- Add the sample data to the local main database (tries it on a test database first, adds only what is missing; stop the site before):
  `dotnet test src/Tests/UA.Web.UI.Tests --filter "FullyQualifiedName~Fill_the_development_database" -- xUnit.Explicit=on`

The connection string comes from the `UNIVERSITYAUTOMATION_DB` environment variable (set in
`.claude/settings.local.json`). Never put a real password in `appsettings*.json`.

## One SQL Server container only (product owner's rule, ADR-0017)

The owner's computer is a MacBook Air M1 with 8 GB: every extra SQL Server overheats it.

- Tests use the running container `uas-sqlserver`, in databases named `UasTest_*` that are dropped after the run.
- Never start another container for a test, a check or a review: no `docker run`, no Testcontainers. Subagents follow this too.
- Never run two test projects at the same time, also not with `dotnet test src/UA.slnx`.
- While working, run only the tests of the feature (`--filter`). Run the full set once, when the item is finished.
- Something needs a scratch database? Create it in `uas-sqlserver` as `UasTest_<Name>`. The next test run removes it.

## Architecture in one screen

```
UA.Web.UI (MVC, cookie auth) ──► UA.Facade (business) ──► UA.DataAccess (EF Core, repositories) ──► UA.Entities
      │                              ▲                                                               │
      └──► UA.Integration ───────────┘ implements Facade/Interface/Integration ports                 ▼
UA.Framework: shared, references nothing                                                     UA.Framework
```

- Web.UI talks only to Facade interfaces. It never uses DbContext, repositories or entities.
- Facade owns every business rule. It reaches data only through DataAccess repository interfaces and
  `IUnitOfWork`, and reaches the outside world only through ports in `Facade/Interface/Integration`.
- DataAccess holds the DbContext, entity configurations, repositories, interceptors, seed data and migrations.
  No business rules.
- Entities are plain classes with no logic beyond invariants. Framework holds cross-cutting types only.
- `.claude/hooks/check-architecture.sh` enforces these references on every stop.

## How to work

1. Read the next unticked items in `docs/progress.md` (the session-start hook prints them).
2. A `SCHEMA <KEY>` item: use the `design-schema` skill, then stop and tell the human the key is ready for
   approval. Never start that group's FR items or migration before the key shows `Approved`.
3. An `FR-...` item: use the `implement-requirement` skill. Take one item, or a few closely related items
   from the same module, per session.
4. Something unclear, contradictory or missing in the requirements: add it to `docs/questions.md`
   (`Q-nn`, the IDs involved, your proposed answer), mark the item BLOCKED in progress.md, and continue with
   the next item. Never invent a business rule.
5. Finish: after each finished item (a Phase 0 item, a schema design, a migration, or a group of FRs), update
   its line in progress.md and make ONE local commit on `main` that includes that update. The message starts
   with the IDs. A `SCHEMA` line is marked "design ready" by the design and ticked by its migration.

## Definition of done (every FR item)

- Each BR the FR uses lives once, in `Facade/Rules/<Module>/`, with a unit test whose name starts with the BR ID.
- Authorization is enforced on the server: a policy on the controller AND a scope check in the Facade (SR-04).
- Sensitive actions write an audit entry (FR-SEC-07); paper decisions store an approval reference (BR-41).
- Multi-step actions run in one transaction (SR-12); concurrent edits are detected through RowVersion.
- The page is reachable from the area's navigation, works at 360 px width, and shows the cause and fix on errors.
- Every page follows `docs/requirements/ui.md`: shared layouts and parts, CSS only in the shared files (UI-65 to UI-67).
- `dotnet build` and both test projects pass (the Stop hook enforces this), and the architecture check passes.
- The `spec-reviewer` agent finds no gap that affects correctness for the IDs you implemented.
- Sample data (product owner's rule): once the tests of a feature pass, its sample data is also in the owner's local main database.
  Add it as a step in `src/Tests/UA.Web.UI.Tests/DemoData/`, realistic and human (Bangladeshi names, Bangla where it fits, `example.com`
  addresses, no real person), then run the sample data command above and report what was added. Only on this computer, never on a live system.
  Every sample account, also a new one (a student, an applicant), gets the one password in the environment
  variable `UAS_SAMPLE_PASSWORD` (set in `.claude/settings.local.json`). Never write that password in a file of the project.
- progress.md ticked; commit message starts with the IDs, e.g. `FR-ACA-08, FR-ACA-09: registration window`.

## Stop and ask the human (do not decide alone)

- Approving a database design (only the human edits `approvals.md`).
- Adding a NuGet package that no ADR names: write the ADR as `Proposed` and ask.
- Changing a default from Section 13 of the specification, or any behaviour the requirements state.
- Deleting data, dropping a database, or rewriting a committed migration.

## Conventions that are easy to get wrong

- Time: inject `IClock` (Asia/Dhaka). `DateTime.Now`/`UtcNow` outside `UA.Framework/Time` fails the check.
- Money `decimal(18,2)` in Taka; marks `decimal(5,2)`; GPA and CGPA `decimal(3,2)`. Never `float` or `double`.
- All text columns `nvarchar` (Bangla names). The interface language is English.
- Academic and financial history is never deleted (BR-42): use statuses, versions and reversing entries.
- Every value listed in Section 13 of the specification is a configuration parameter read through Facade,
  never a hard-coded constant. Defaults are seeded.
- Student ID format and roll rules: BR-04. Grade intervals: BR-18 (lower bound inclusive).
- Git: work directly on `main`, one local commit per finished item. Never create branches, rebase or amend.
  Never push: the product owner pushes.
