---
paths:
  - "src/Tests/**"
---
# Rules for the test projects

- Framework: xUnit v3 with `Microsoft.NET.Test.Sdk`; fakes with NSubstitute (ADR-0005). Versions only in
  `src/Directory.Packages.props`.
- UA.Facade.Tests mirrors Facade folders: `Rules/<Module>/`, `Services/<Module>/`.
- Rule tests start with the rule ID: `BR18_Total_39_99_is_F`, `BR31_ThirdExaminer_when_difference_is_20_percent`.
  Cover every boundary and example the specification states, and the configurable thresholds at their defaults.
- Service tests check scope (`AccessDeniedException` for the wrong department or user), separation of duties,
  the approval reference, and that `SaveChangesAsync` is called once.
- Use a fixed fake `IClock`. Never depend on the real date.
- One SQL Server container only (ADR-0017): tests with a database use the running `uas-sqlserver`, in databases named
  `UasTest_*` from `src/Tests/Shared/TestSqlServer.cs`. Never start a container, never add Testcontainers, never build a
  connection string by hand in a test. A test that changes the server itself undoes the change.
- Run one test project at a time, and only the tests of the feature while you work (`--filter`). Run the full set once at the end.
- UA.DataAccess.Tests shares one `SqlServerFixture` per run, which applies all migrations. Do not mock the database here.
- A test never calls an external service.
