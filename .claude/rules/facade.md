---
paths:
  - "src/Business/**"
---
# Rules for UA.Facade (business layer)

- Layout: `Interface/<Module>/I<Name>Service.cs`, `Implementation/<Module>/<Name>Service.cs`,
  `DTO/<Module>/`, `Rules/<Module>/`, ports in `Interface/Integration/`. Register everything in
  `DependencyInjection.cs`.
- No reference to ASP.NET Core, `HttpContext`, `UA.Integration` or `UniversityAutomationDbContext`.
  Data comes through `UA.DataAccess.Interface` repositories and `IUnitOfWork`; the outside world through ports.
- Every business rule (BR-xx) is implemented once in `Rules/<Module>/`, as a pure function or a small class
  with no I/O. The class or method summary names the rule ID. Services load data, call the rule, save.
- Values the specification calls configurable (Section 13) are read from configuration parameters through
  the parameter service, by department and effective term, never hard-coded.
- Every service method that changes data:
  1. checks the caller's scope through `ICurrentUser` (role, department, assignment, own record) and throws
     `AccessDeniedException` otherwise (SR-04);
  2. checks separation of duties where BR-43 applies;
  3. requires an approval reference when the action records a paper decision (BR-41);
  4. saves once through `IUnitOfWork`, or runs inside `ExecuteInTransactionAsync` when several aggregates
     change together (SR-12).
- Rule violations throw `BusinessRuleException("BR-xx", "<cause>. <what to do>")`.
- DTOs are records. Entities never leave the Facade. Mapping is hand-written.
- Never call `DateTime.Now`/`UtcNow`; inject `IClock`.
- Never delete protected history (BR-42); change status, add a version, or add a reversing entry.
- Messages, PDFs, files, payments and jobs go through ports; a port failure must not roll back the business
  action when NFR-INT-08 says so.
