---
name: continue-build
description: Pick the next unfinished item in docs/progress.md and carry it out with the right skill. The user runs /continue-build to keep the UAS build moving.
disable-model-invocation: true
---

1. Run `git status`. If the only uncommitted changes are the product owner's edits to
   `docs/database/approvals.md`, `docs/questions.md` or `docs/ui/ui-decision.md`, commit them first with the message
   `Product owner: approvals and answers`. Run `git add` and `git commit` as separate commands: the guard hook
   can mistake the two together for a change to a protected file. If there are other uncommitted changes from
   an earlier session, finish or commit them first (or ask the user if their purpose is unclear).
2. Read `docs/progress.md` from the top and find the first unticked item that is not `BLOCKED`.
   Read `docs/questions.md`: if the product owner answered a question that unblocks an earlier item, take that
   item first and remove its BLOCKED note.
3. Act on the item:
   - `B-..` items: use the `bootstrap-solution` steps.
   - `SCHEMA <KEY>`: if `docs/database/approvals.md` shows the key `Approved`, use `create-migration`.
     If it shows `Changes requested`, revise the design with `design-schema`. If it shows `Pending` and the
     design file already has the key's section, the key is waiting for the product owner: skip to the next
     item that does not depend on it. Otherwise, use `design-schema`.
   - `FR-...`: use `implement-requirement`. Group it with the next one to four unticked FRs of the same
     module when they share data and screens.
   - `IMPORT-n`: implement that part of FR-SEC-14 with `implement-requirement`.
   - `UI-nn`: use `implement-requirement` without the schema check (step 1) and without business rules (step 4).
     The requirements are in `docs/requirements/ui.md`; `spec-reviewer` checks the page against the UI IDs.
4. Each finished item is one local commit on `main`, made by the skill that did it. Never create branches,
   rebase, amend or push.
5. Continue with the following items until you reach one that waits for the product owner, or the session's
   context is getting full. Then stop with a short report: items done (with commit hashes), items waiting
   for approval or answers, the next item, and that the commits are ready for the product owner to push.
