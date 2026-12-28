# ADR-0017: All tests use the one SQL Server that is already running

- Status: Proposed (the product owner agreed to it in chat on 2026-12-29). Replaces the container part of ADR-0005 and ADR-0011.
- Date: 2026-12-29
- Requirement IDs: NFR-MNT-02, NFR-REL-01, NFR-DAT-01

## Context

ADR-0005 and ADR-0011 let Testcontainers start a new SQL Server for each run of the database tests and of the web tests. The
product owner works on a MacBook Air M1 with 8 GB of memory, of which Docker gets about 4 GB. SQL Server has no version for this
processor, so Docker emulates another one: each start is heavy, and each server needs more than 1 GB. The computer became very hot.

The options were: the server that already runs, a second permanent container for the tests, or a new container per run as before.

## Decision

- The tests use the SQL Server of `UNIVERSITYAUTOMATION_DB`, which is the container `uas-sqlserver`. They start no container.
  The package `Testcontainers.MsSql` is removed.
- `src/Tests/Shared/TestSqlServer.cs`, compiled into both test projects with a database, is the only way for a test to get a database:
  - Every test database has a name that starts with `UasTest_`. The class never opens or drops the development database.
  - It accepts only a server on this computer.
  - It holds a lock on the server, so a second test run waits (at most 10 minutes) until the first has ended.
  - It drops the test databases after the run, and before a run those that an interrupted run left behind.
- A test that changes the server itself (the backup tests: key, certificate, files, backup history) takes the change away again.
- The explicit test `Fill_the_development_database` stays the only one that writes to the development database.

## Consequences

- No extra SQL Server runs, and a test run starts faster.
- `UNIVERSITYAUTOMATION_DB` must be set and the container must run. Otherwise the tests stop with a message that says what to do.
- Tests share a server with the development data. A new test must therefore take its database from `TestSqlServer`, never from
  a connection string of its own.
