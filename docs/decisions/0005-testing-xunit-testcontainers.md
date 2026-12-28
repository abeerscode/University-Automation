# ADR-0005: xUnit v3 with Testcontainers for SQL Server

- Status: Accepted. The container part is replaced by ADR-0017.
- Date: 2026-12-19
- Requirement IDs: NFR-MNT-02, NFR-REL-01, NFR-DAT-01

## Context

The skeleton's two test projects are empty console apps. The product owner runs SQL Server in Docker and
had no preference for a test framework.

## Decision

- Both test projects use xUnit v3 (`xunit.v3`, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk`).
- UA.Facade.Tests: unit tests of rules and services; repositories and ports are faked with NSubstitute.
- UA.DataAccess.Tests: tests against a real SQL Server 2022 container started by `Testcontainers.MsSql`
  once per test run; the fixture applies all migrations first.
- Package versions live in `src/Directory.Packages.props` (central package management).
- Rule tests are named after their rule (`BR18_...`) so coverage of every business rule is searchable.

## Consequences

- Docker must be running for UA.DataAccess.Tests. The Stop hook runs them only when Docker is reachable,
  and says so when it is not.
- NFR-MNT-02 (80% line coverage of calculation logic) is measured on UA.Facade.
