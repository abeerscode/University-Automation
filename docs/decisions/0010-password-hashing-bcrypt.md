# ADR-0010: BCrypt.Net-Next for password hashing

- Status: Accepted (2026-12-19; the product owner approved the package and left the final decision to Claude)
- Date: 2026-12-19
- Requirement IDs: NFR-SEC-02, FR-SEC-01

## Context

Passwords may be stored only as salted hashes from a slow algorithm, bcrypt or Argon2 (NFR-SEC-02). .NET has
neither built in. ADR-0009 names two candidates: BCrypt.Net-Next and Konscious.Security.Cryptography.Argon2.
With Argon2 we would have to choose memory, iterations and parallelism, and define how they are stored with the
hash. A bcrypt hash already holds its salt and cost.

## Decision

- Use `BCrypt.Net-Next` 4.2.1 (MIT licence, no dependencies on .NET 10), only in `UA.Integration/Security`.
- The Facade uses the port `IPasswordHasher` and never sees the library.
- Use the enhanced mode with SHA-384. Plain bcrypt ignores everything after 72 bytes, which is only 24 Bangla
  characters.
- Work factor 12. It is stored in each hash, so raising it later keeps existing passwords valid.

## Consequences

- Hashing is slow on purpose, so the sign-in rate limit (NFR-SEC-05) also protects the server.
- A hash can only be checked with the same mode. Changing the mode or the algorithm needs a new ADR and a way to
  move existing hashes over.
