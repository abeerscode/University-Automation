# UAS architecture and coding conventions

The UAS is an n-layer ASP.NET Core MVC application on .NET 10 with EF Core 10 and SQL Server.
It is database-centred: the schema is designed first, approved by the product owner, and then built
code-first with EF Core migrations. Authentication is cookie-based. There is no public REST API.

## 1. Solution map

| Project | Folder | Role | May reference |
|---|---|---|---|
| UA.Web.UI | `src/Presentation/UA.Web.UI` | MVC host: areas, controllers, views, view models, cookie auth, authorization policies, filters, middleware, payment callback endpoint | UA.Facade, UA.Integration, UA.Framework |
| UA.Facade | `src/Business/UA.Facade` | Business layer: use-case services, DTOs, business rules, ports to the outside world | UA.DataAccess, UA.Entities, UA.Framework |
| UA.DataAccess | `src/Library/UA.DataAccess` | EF Core: DbContext, configurations, repositories, unit of work, interceptors, seed, migrations | UA.Entities, UA.Framework |
| UA.Entities | `src/Library/UA.Entities` | Persistent classes (one per table) and their enums | UA.Framework |
| UA.Integration | `src/Library/UA.Integration` | Adapters that implement Facade ports: email/SMS, file storage, PDF/Excel, import, password hashing, payment gateway, background jobs | UA.Facade, UA.Framework |
| UA.Framework | `src/Library/UA.Framework` | Cross-cutting types: clock, exceptions, current-user contract, constants, options, common helpers | nothing |
| UA.Facade.Tests | `src/Tests/UA.Facade.Tests` | Unit tests of rules and services (repositories faked) | UA.Facade, UA.Integration |
| UA.DataAccess.Tests | `src/Tests/UA.DataAccess.Tests` | Database tests against the local SQL Server, in test databases (ADR-0017) | UA.DataAccess |
| UA.Web.UI.Tests | `src/Tests/UA.Web.UI.Tests` | Tests through the running web host, with a test database of its own (ADR-0011, ADR-0017) | UA.Web.UI, UA.Facade, UA.Integration, UA.Framework |

These references are checked by `.claude/hooks/check-architecture.sh`. Do not add a project reference
that this table does not allow. In particular Web.UI must not reference DataAccess or Entities, and
Facade must not reference Integration or ASP.NET Core.

## 2. Request flow

```
Browser ─► Area controller (Web.UI)
            [Authorize(Policy = ...)]        ← coarse check: role and department claim
            validates the view model (format only)
            maps view model ─► Request DTO
         ─► I<Use>Service (Facade/Interface/<Module>)
            ICurrentUser scope check          ← fine check: department, assignment, ownership (SR-04)
            Rules/<Module>/...                 ← business rules (BR-xx), pure and unit-tested
            repositories (DataAccess/Interface/<Module>) + IUnitOfWork
            ports (Facade/Interface/Integration) for email, files, PDF, payment
            IUnitOfWork.SaveChangesAsync()     ← one use case, one save; audit interceptor runs here
         ◄─ Result DTO
         ◄─ controller maps DTO ─► view model, Post/Redirect/Get
```

Business rule violations are thrown as `BusinessRuleException(ruleId, message)` from UA.Framework.
A Web.UI filter turns them into ModelState errors that name the cause and the fix (NFR-USA-04).

## 3. Folder conventions per project

### UA.Facade

```
Interface/<Module>/I<Name>Service.cs        use-case contracts consumed by Web.UI
Interface/Integration/I<Port>.cs            ports implemented by UA.Integration (IEmailSender, IFileStore, IPdfRenderer, IPaymentGateway, IJobQueue ...)
Implementation/<Module>/<Name>Service.cs    use-case implementations (internal sealed)
DTO/<Module>/<Name>Request.cs, <Name>Dto.cs records; no entities leave the Facade
Rules/<Module>/<Name>.cs                    business rules: pure functions or small classes, no I/O
DependencyInjection.cs                      registers every service; called by Web.UI
```

Module folder names: `Admission`, `Students`, `Academics`, `Examinations`, `Finance`, `Faculty`,
`Administration`, `Website`, plus `Common` for shared use cases (configuration parameters, approvals,
notifications, documents).

- One service per cohesive use-case group, e.g. `IRegistrationService`, `IAttendanceService`.
- Services return DTOs. Lists are paged (`PagedResult<T>` in UA.Framework/Common).
- A rule that needs data receives it as arguments; the service loads the data and calls the rule.
- Configurable values (Section 13 of the specification) are read through `IConfigurationParameterService`,
  never hard-coded.
- Mapping between entities and DTOs is written by hand (extension methods next to the DTO). No AutoMapper.

### UA.DataAccess

```
Data/UniversityAutomationDbContext.cs        DbSets; applies configurations from this assembly
Data/Configurations/<Module>/<Entity>Configuration.cs   IEntityTypeConfiguration<T>: table, keys, indexes, precision, FKs
Data/Interceptors/AuditInterceptor.cs        writes audit entries on SaveChanges
Data/Interceptors/NoHardDeleteInterceptor.cs blocks deletes of protected entities (BR-42)
Data/Seed/<Module>Seed.cs                    reference data (departments, grading scale, parameters)
Interface/Common/IRepository.cs, IUnitOfWork.cs
Implementation/Common/Repository.cs, UnitOfWork.cs
Interface/<Module>/I<Entity>Repository.cs    only when a module needs queries beyond the generic repository
Implementation/<Module>/<Entity>Repository.cs
Migrations/                                  generated by dotnet ef; named <KEY>_<Name>
```

- `IRepository<T>`: `GetByIdAsync`, `Query()` returning `IQueryable<T>` for the Facade to shape, `AddAsync`,
  `Update`. No `Delete` on protected entities.
- Read queries use `AsNoTracking()` and project to DTOs in the Facade.
- `IUnitOfWork`: `SaveChangesAsync`, `ExecuteInTransactionAsync(Func<Task>)` for multi-step actions (SR-12).
- Fluent configuration in DataAccess is the single place for keys, indexes, lengths, precision and
  relationships. Entities may use data annotations only for `[MaxLength]` and `[Required]`.

### UA.Entities

```
Common/EntityBase.cs          Id (int identity unless the schema says otherwise)
Common/AuditableEntity.cs     CreatedAt, CreatedBy, UpdatedAt, UpdatedBy, RowVersion
Common/IAuditable.cs          the same columns for a table with its own key (stu.Student)
<Module>/<Entity>.cs          one class per table in the approved schema
<Module>/Enums/<Name>.cs      enums stored as strings (nvarchar) unless the schema says otherwise
```

### UA.Integration

```
Messaging/        email and SMS senders, the notification queue dispatcher
Storage/          file store for photos, signatures, documents (type and size limits, SR-20)
Reporting/        PDF and Excel generation, QR codes for issued documents
Import/           Excel/CSV import with validation report (SR-18)
Backups/          the backup files: second copy, size, removal (FR-SEC-13)
Security/         password hashing (NFR-SEC-02), verification codes
Payments/         payment gateway adapter (SR-19)
BackgroundJobs/   hosted services: notification queue, payment status polling, long jobs (SR-15)
DependencyInjection.cs
```

Background jobs are hosted services registered by `AddUniversityAutomationIntegration()` and run inside the
Web.UI process. There is no separate worker or API project.

### UA.Framework

```
Time/IClock.cs, DhakaClock.cs           the only place that reads the system clock
Exceptions/                             BusinessRuleException, NotFoundException, ConcurrencyException, AccessDeniedException
Security/ICurrentUser.cs, Roles.cs, Permissions.cs
Constants/ModuleCodes.cs                ADM, STU, ACA, EXM, FIN, FAC, SEC, WEB
Options/                                strongly typed options classes
Common/PagedResult.cs, Money helpers
```

### UA.Web.UI

```
Areas/<Area>/Controllers, Views, Models (view models)
Areas: Admission, Students, Academics, Examinations, Finance, Faculty, Administration, Website (CMS management)
Controllers/ (root)                    the public website: home, programs, notices, circular, result search, document verification
Infrastructure/Security/               cookie authentication setup, CurrentUser (implements ICurrentUser from claims)
Infrastructure/Authorization/          policies, department-scope requirement handlers
Infrastructure/Filters/                BusinessRuleException and ConcurrencyException filters
Infrastructure/Middleware/             request logging, security headers
```

- Controllers are thin: validate the view model, call one Facade method, map, redirect.
- Every non-public controller carries `[Authorize(Policy = ...)]`. Public pages carry `[AllowAnonymous]`.
- Every POST uses the antiforgery token, except the payment gateway callback, which verifies the gateway's
  signature instead (NFR-INT-01).
- UI: Bootstrap 5 (already in wwwroot/lib), jQuery validation. Pages work at 360 px width (NFR-USA-01).

## 4. Security model

- Cookie authentication: HttpOnly, Secure, SameSite=Lax, 30-minute sliding expiry (FR-SEC-01), and an end 8 hours after the
  sign-in even for an active user (`SEC.SessionLimitHours`, Q-25). The moment of the sign-in is kept in the cookie's properties.
- Users and roles live in the UAS database (FR-SEC-03/04); passwords are hashed by the Integration
  security adapter (NFR-SEC-02). ASP.NET Core Identity UI is not used.
- The cookie only identifies the user. Every request reads the account and its roles again, so a new password, a
  deactivated account or a role that starts or ends takes effect at once.
- The first System Administrator is made at start-up from the environment variables
  `FirstAdministrator__UserName`, `FirstAdministrator__Password`, `FirstAdministrator__Email` and, optionally,
  `FirstAdministrator__DisplayName`, when no System Administrator exists. Remove them afterwards. If the account exists
  already without any address, the same settings give it the email address.
- Second step (FR-SEC-02): a person with a role whose `sec.Role.RequiresMfa` is set gets a code of 6 digits by email or SMS
  after the password. Until the code is right, only the cookie `UAS.PendingSignIn` exists, which opens no page. Wrong codes
  count as failed sign-ins. A session opened without a code ends when such a role starts. Outside development these people
  cannot sign in until an email or SMS provider is set up (Q-02).
- `Site:BaseUrl` is the address used in links inside messages. The site does not start without it.
- `Site:TrustedProxies` lists the addresses or networks of the reverse proxies in front of the site. Forwarded
  addresses are believed only from them. Leave it empty when there is no proxy or the site runs in IIS (Q-08).
- Rate limits are described in ADR-0012.
- Claims: user ID and the roles held, each with its department and acting appointment.
- The permission matrix (`sec.RolePermission`, FR-SEC-03) says what each role may do. A controller names the permission
  as its policy: `[Authorize(Policy = Permissions.UserView)]`. The Facade service then calls
  `IAccessService.RequireForAsync(permission, departmentId)`, or `RequireAsync` to filter a list by the scope it returns.
  A role for assigned work or own data covers no department: the service checks the assignment or the owner itself
  through `ICurrentUser`. Never rely on a hidden field or a route value to prove ownership.
- A new permission is a constant in `Permissions`, a row in its module's seed and, for a page, a link in `AreaNavigation`.
- The audit log (FR-SEC-07) is written by `AuditInterceptor` for the tables listed in `AuditedTables`, in the transaction of
  the change. A service adds only what the row does not show, through `AuditContext` (for example the reason). Personal data
  and secrets are logged as "(not shown)".
- An action that changes nothing but must be logged, such as opening a personal document, uses `IAuditLogWriter`.
- Every Excel, CSV or PDF export goes through `Exporter` (FR-SEC-12): `CheckAsync` with the list's export permission (a
  permission with `IsExport`, seeded by its module) before the rows are loaded, then `WriteAsync`, which logs an export of
  personal data with its filters and row count and saves before the file leaves. The file is made by the port
  `IExportFileWriter` (ClosedXML, ADR-0013; PDF with SkiaSharp, ADR-0016). The page shows the shared part `_ExportButtons` only to a
  role with that permission; the action is a POST.
- A service that needs a paper decision (BR-41) calls `IApprovalReferenceService.RequireAsync`, which
  checks the number, the type, the department of the action (Q-11) and, where the rule names one, the approving body. It stores
  the ID it returns, and adds its records to the uses that `ApprovalRecordService.GetAsync` lists.
- Which body may order which appointment is the list `sec.AppointingAuthority` (Q-12, Q-23, SEC1c), never a constant.
  `ApprovalRecordService` checks it when an order (ROLE or ACT) is recorded and when it is used. The list changes only through
  `AppointingAuthorityService`: a decision of the Syndicate (type AUTH), then the confirmation of a second System Administrator.
  The rules are in `AppointingAuthorityRule`.
- An import (FR-SEC-14, SR-18) goes through `ImportService`: the port `IImportFileReader` turns the Excel or CSV file into rows,
  `ImportTable` checks the headings, and the `IImportHandler` of each kind names its columns, checks the rows and saves them.
  The file is checked at the upload and again when it is saved, and it is saved with all rows or not at all. The audit log gets
  one entry for the import, not one for each row. A new kind is a new `IImportHandler` in the implementation folder of its
  module. The empty template holds no data, so it is no export.
- Files go through `IDocumentService`, which checks size and type (SR-20) and logs the opening of personal data. The service
  that owns the record checks first who may open it. The files are encrypted with AES-256-GCM in `FileStore__Folder`, with the
  key `FileStore__Key` (32 random bytes in Base64). Outside development the site does not start without both. Back up the
  folder, and keep the key apart from it: without the key no file can be read.
- The NID and birth registration numbers (NFR-PRV-02) are encrypted by the port `IPersonalDataCipher` (AES-256-GCM) with the key
  `PersonalData__Key`, set like `FileStore__Key` but another one, and `PersonalData__KeyVersion` (1 when not set). The owner of the
  number, for example the student ID, is bound to it, so it cannot be copied to another record. In development a key is made in the
  user's local data folder. Only the Registrar's office may see a number (`PermissionMatrix` refuses the permission to every other
  role), and each view is logged before it is shown.
- The student record changes only through `StudentRecordService`. A change needs an approval (type RECO); filling a gap of an
  imported student needs none (`StudentRecordRule`). A query for the students of a department uses `DepartmentStudents`. The audit
  log shows the personal values of a student only to those who may see them (`StudentPersonalData`).
- `Student.Status` and `Student.SectionId` change only through `StudentStatusService` and `StudentSectionService`, together with the
  row of the history. `StudentHistory` says which rows stand after corrections, `StudentStatusRule` which change is allowed and by
  which office, and `SectionSeatKeeper` checks the seats and writes the batch, so that two changes cannot take the last seat.
- Backups (FR-SEC-13) are made by SQL Server through `IDatabaseBackup`; the files are copied and removed through the port
  `IBackupFiles`. Nothing runs until `Backup__Folder` and `Backup__Certificate` are set. How to set them up and how to recover is in
  `docs/operations/backup-and-restore.md`.
- A job that a person asked for calls `AuditContext.RunAs`, so that its rows and audit entries carry that person.
- Separation of duties (BR-43) is checked in the Facade with `SeparationOfDuties`: before an approval, and before a change that
  gives someone more access.

## 5. Data rules

- Code-first EF Core migrations, one migration set per approved schema key (`<KEY>_<Name>`).
- A committed migration is never edited; a change is a new migration.
- Protected history (BR-42): students, results, attendance, payments, ledger entries, approvals and audit
  entries are never deleted. Corrections are new versions or reversing entries.
  `NoHardDeleteInterceptor` refuses every delete except of an `ITemporaryRecord`, and of an `IDraftLine` (a line of a
  curriculum version or an equivalence table, ACA1) while its version or table is still a Draft. The Facade removes such a
  line only through `IDraftLineRepository<T>`; `IRepository<T>` has no delete.
- Concurrency: `RowVersion` on every aggregate root; a conflict becomes `ConcurrencyException` with a
  "someone else changed this record" message (SR-12).
- Time zone: `IClock` returns Asia/Dhaka time with its offset; every timestamp is stored as `datetimeoffset(0)`
  (Q-04), and a date without a time as `date`.

## 6. Testing strategy

- Business rules: exhaustive unit tests in UA.Facade.Tests, named `BR18_...`, `BR31_...`, covering every
  boundary in the specification (for example 39.99 is F and 40.00 is D).
- Facade services: unit tests with faked repositories and ports (NSubstitute).
- Database for tests: the SQL Server container that already runs, never a new one (ADR-0017). `TestSqlServer` in `src/Tests/Shared`
  gives databases named `UasTest_*`, lets one test run at a time use the server, and drops them afterwards.
- DataAccess: tests against real SQL Server: migrations apply,
  configurations map, indexes and constraints exist, interceptors write audit rows.
- Web.UI: authorization is covered by Facade scope tests; add WebApplicationFactory tests (UA.Web.UI.Tests, ADR-0011) only for
  authentication flows, the session, the rate limits, access by role and the payment callback. They share one site
  (`UasSite`), whose time stands still until a test moves it, and they run one after the other. A `Visitor` is one browser with an
  address of its own; `NewPersonAsync` makes an account through the pages. The rate limiter alone uses the real time.
  A page that needs many records to show anything is tested with `DemoSite`, the same site on a database with the sample data.
- Sample data: `DemoData/` in UA.Web.UI.Tests holds one demo university. `DemoDataFiller` adds what is missing through the Facade
  services, as the person whose work it is, so every rule, order and audit entry holds. Each web test run tries it on a test database;
  the explicit test `Fill_the_development_database` then adds the same data to the database of `UNIVERSITYAUTOMATION_DB`, and refuses
  any server that is not this computer. The tests themselves never use that database.
