---
paths:
  - "docs/database/**"
---
# Rules for the database design documents

- Follow `docs/database/schema.md` for naming, types and required columns, and `schema/TEMPLATE.md` for layout.
- Every table names the requirement IDs it serves; every requirement of the schema key is served by a table
  or is listed under "Open points" with the reason.
- `docs/database/approvals.md` belongs to the product owner. You cannot edit it; ask for approval in chat.
- Once a key is Approved, its tables in the design file are frozen. A change goes in a new section with a new
  key (for example `ACA1a`), marked Draft.
