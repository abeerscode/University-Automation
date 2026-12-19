---
paths:
  - "src/Library/UA.Entities/**"
---
# Rules for UA.Entities

- One class per approved table, in `<Module>/`, named as the table (singular PascalCase).
- Derive from `Common/AuditableEntity` (or `EntityBase` for tables the schema marks as not audited).
- Properties match the schema file exactly: names, nullability (`?` only where the column is nullable),
  types (`decimal` for money, marks and GPA; `DateOnly` for `date`; `DateTimeOffset` for timestamps).
- Navigation properties are allowed; collections are initialised (`= [];`).
- Enums live in `<Module>/Enums/` and are stored as strings (configured in DataAccess).
- No business logic, no services, no references to DataAccess or Facade. Data annotations only for
  `[MaxLength]` and `[Required]`; everything else is configured in DataAccess.
