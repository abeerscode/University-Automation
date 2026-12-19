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
