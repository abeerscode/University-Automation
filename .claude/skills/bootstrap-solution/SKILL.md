---
name: bootstrap-solution
description: One-time setup of the UA solution foundations (Phase 0 items B-02 to B-09 in docs/progress.md) before any module work.
disable-model-invocation: true
---

Do Phase 0 of `docs/progress.md`, item by item, directly on `main`. Read `docs/architecture.md` first.
When an item is done, tick it and make one local commit that includes the tick, with a message that starts
with its ID. Never push.

1. **Check the environment.** Run `dotnet --version` (needs .NET 10), `docker compose ps` (start the database
   with `docker compose up -d` if it is not running) and confirm `UNIVERSITYAUTOMATION_DB` is set. If .NET 10
   or Docker is missing, stop and tell the user exactly what to install.
2. **B-02 Test projects.** In both test projects: delete `Program.cs`, keep `OutputType` Exe (xUnit v3), add
   `xunit.v3`, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk`, and `NSubstitute` (Facade tests). The
   DataAccess tests use the running SQL Server, never a container of their own (ADR-0017). Add each version once to `src/Directory.Packages.props`, using the
   latest stable versions available from NuGet. Add one placeholder test per project and make `dotnet test` pass.
3. **B-03 Directory.Build.props** in `src/`: `Nullable` enable, `ImplicitUsings` enable, `LangVersion` latest,
   `AnalysisLevel` latest-recommended, `TreatWarningsAsErrors` true for Release only. Remove the duplicated
   properties from the csproj files. `dotnet build src/UA.slnx` must be clean.
4. **B-04 Framework.** `Time/IClock` + `DhakaClock` (Asia/Dhaka, with a fallback ID for Windows),
   `Exceptions/` (BusinessRuleException with RuleId, NotFoundException, ConcurrencyException,
   AccessDeniedException), `Security/ICurrentUser` (UserId, Roles, department IDs per role, acting role),
   `Security/Roles` (the 19 user classes in `docs/requirements/00-overview.md` section 3),
   `Constants/ModuleCodes`, `Common/PagedResult<T>`.
5. **B-05 Entities.** `Common/EntityBase` (int Id) and `Common/AuditableEntity` (CreatedAt, CreatedBy,
   UpdatedAt, UpdatedBy, RowVersion). No module entities yet: they wait for approved schemas.
6. **B-06 DataAccess.** `Interface/Common/IRepository<T>`, `IUnitOfWork` (SaveChangesAsync,
   ExecuteInTransactionAsync); `Implementation/Common/Repository<T>`, `UnitOfWork`; register them in
   `DependencyInjection.cs`; create `Data/Configurations/`; add the audit interceptor skeleton that sets the
   audit columns through `IClock` and `ICurrentUser` (audit-entry rows come with SEC1).
7. **B-07 Web.UI.** Cookie authentication (HttpOnly, Secure, SameSite=Lax, 30-minute sliding expiry,
   login path `/Account/Login`), add `app.UseAuthentication()` before `UseAuthorization()`, a global
   antiforgery filter, `Infrastructure/Security/CurrentUser` implementing `ICurrentUser` from claims,
   `Infrastructure/Authorization/Policies` (one policy per role group), `Infrastructure/Filters` for
   BusinessRuleException → ModelState and ConcurrencyException → message, and a layout whose navigation
   lists the eight areas (links hidden by role). The login page can be a stub until FR-SEC-01.
8. **B-08 EF tools.** `dotnet tool restore` (the manifest is in `.config/dotnet-tools.json`), then
   `dotnet ef dbcontext info --project src/Library/UA.DataAccess --startup-project src/Presentation/UA.Web.UI`
   must connect. Do not create a migration: there is no approved schema yet.
9. **B-09** Run `bash .claude/hooks/check-architecture.sh` and fix anything it reports.

Finish with a short report: what was created, the exact package versions chosen, and anything the user must do.
Then tell the user the next step is `SCHEMA SEC1` (run `/continue-build`).
