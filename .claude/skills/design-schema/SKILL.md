---
name: design-schema
description: Design the database tables for one schema key (SEC1, ACA1, FIN1 ...) of the UAS and request the product owner's approval. Use for every "SCHEMA <KEY>" item in docs/progress.md.
---

Goal: a complete, reviewable table design for one schema key, written to
`docs/database/schema/<module>.md`. You do not write code or migrations in this skill.

1. **Collect the scope.** From `docs/progress.md`, take the FR IDs listed under this key's heading. Read those
   FRs in `docs/requirements/<module>.md`, every BR they cite in `docs/requirements/00-business-rules.md`, the
   module's entities in `docs/database/entities.md`, and the relevant parameters in Section 13 (in
   `00-business-rules.md`). Read the already approved design files this module references.
2. **Design.** Follow `docs/database/schema.md` exactly (schemas, naming, types, audit columns, RowVersion,
   versioning, approval references, ledger and status-history patterns). For every table, list the
   requirement IDs it serves. Prefer one table per real-world thing; no JSON blobs for data that is filtered,
   reported or joined.
3. **Check coverage.** Walk every FR and BR of the key: each must be served by a column, constraint, table or
   seed row, or appear under "Open points" with the reason. Check each list screen in the FRs and each report
   in `docs/requirements/reports-notifications.md` for this module has the indexes it needs.
4. **Write** the design with `docs/database/schema/TEMPLATE.md` (create the module file if it does not exist;
   otherwise add a new section for this key). Include the Mermaid ER summary.
5. **Review.** Run the `schema-reviewer` agent on the new section. Fix every finding that affects correctness;
   record the rest under "Open points".
6. **Commit and stop.** In `docs/progress.md`, add `(design ready, waiting for approval)` to the end of the
   `SCHEMA <KEY>` line, but leave the box unticked: `create-migration` ticks it once the tables exist. Make one
   local commit on `main` with message `<KEY>: schema design for review`. Never push. Then tell
   the user, in two or three lines: the key, the file, the number of tables, and the open points they must
   answer. Ask them to set the key to `Approved` (or `Changes requested` with notes) in `docs/database/approvals.md`.

When the user has approved, the next step is the `create-migration` skill.
