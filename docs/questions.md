# Open questions for the product owner

Claude adds a question here when the requirements are unclear, contradictory or silent on something a
feature needs. Claude does not guess: it marks the item BLOCKED in `progress.md` and moves on.
The product owner answers in the Answer column; Claude then turns the answer into code (and, if it changes
behaviour, an ADR). Requirements files themselves are changed only by the product owner.

| ID | Date | Requirement IDs | Question | Claude's proposed answer | Answer (product owner) | Status |
|---|---|---|---|---|---|---|
| Q-01 | 2026-12-19 | SR-19, ADR-0009 | Which payment gateway (bank gateway, bKash, Nagad) will the university contract? | Build behind `IPaymentGateway` with a fake adapter until it is chosen | | Open |
| Q-02 | 2026-12-19 | SR-16, NFR-INT-07 | Which email and SMS providers will be used? | Build behind ports with a fake adapter that logs messages | | Open |
| Q-03 | 2026-12-19 | BR-37 | What are the fee amounts approved by the Syndicate? | Seed placeholder amounts marked as placeholders | | Open |
| Q-04 | 2026-12-19 | SR-21, ADR-0008 | `docs/architecture.md` section 5 stores timestamps as `datetime2`; `docs/database/schema.md` and the entity rules say `datetimeoffset(0)`. Which one holds? | `datetimeoffset(0)`, as the base entity now uses; correct section 5 of architecture.md to match | | Open |
| Q-05 | 2026-12-19 | FR-SEC-07, NFR-SEC-06, NFR-SEC-07, Section 3 | The audit log holds old and new marks and the System Administrator may read the whole log, but Section 3 says the System Administrator "sees no marks unless assigned", and semester-final marks are hidden until both examiners submit. Which rule wins? | The entry stays visible to the System Administrator (who, when, which record), but the mark values are masked. The Registrar and Controller see them, semester-final marks only after both examiners have submitted | | Open |
| Q-06 | 2026-12-19 | FR-SEC-08, FR-SEC-01, Section 13 | Parameter changes apply "from the next semester or batch". Does this also hold for the session timeout and lockout, which are security settings? | Let these two settings apply immediately; all others keep the rule. Until answered, they follow the rule as written | | Open |
