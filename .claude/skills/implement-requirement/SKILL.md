---
name: implement-requirement
description: Implement one or a few related UAS functional requirements (FR-XXX-nn) end to end across Facade, Web.UI and tests, then verify against the specification. Use for every FR item in docs/progress.md.
---

Input: one FR ID, or a few closely related FR IDs of the same module (at most about five).

1. **Prepare.** Check that the module's schema key is ticked in `docs/progress.md` (tables exist). If not,
   do that key first. Work directly on `main`. Note the start commit for the review in step 8:
   `git rev-parse --short HEAD`.
2. **Understand.** Read the FRs in `docs/requirements/<module>.md`, every BR, SR and NFR they cite
   (`00-business-rules.md`, `nfr.md`), the user requirements they serve, and the module's tables in
   `docs/database/schema/<module>.md`. Note the users (roles) and the scope each has. When the item has a page,
   also read `docs/requirements/ui.md`.
   If something needed is unclear or missing, add it to `docs/questions.md`, mark the FR `BLOCKED` in
   progress.md, and move to the next item.
3. **Plan** in a few lines: Facade services and methods, rules, DTOs, controllers and views, tests. Reuse what
   exists; do not duplicate a rule that another module already implements.
4. **Rules first.** Implement each business rule in `Facade/Rules/<Module>/` and write its tests in
   `UA.Facade.Tests/Rules/<Module>/` named after the BR ID, covering every boundary and example in the
   specification. Run them.
5. **Facade service.** Interface, implementation, DTOs, registration. Scope checks through `ICurrentUser`
   (SR-04), separation of duties (BR-43), approval references (BR-41), one save or one transaction (SR-12),
   configuration parameters instead of constants, `IClock` for time. Tests: happy path, wrong scope,
   rule violation, concurrency where relevant.
6. **Web.UI.** Area controller with policy, view models, views built from the shared layouts and parts of
   `docs/requirements/ui.md` (no inline CSS, UI-65 to UI-67), navigation link in the side menu for the roles that may use it
   (UI-18), PRG, paging for lists. Once the dashboard frame exists, add this module's boxes to the dashboard of
   each role it serves (UI-26 to UI-35). Reports and notifications this FR mentions are
   implemented or, if their FR comes later, left as a clearly named TODO that cites that FR ID.
7. **Verify.** `dotnet build src/UA.slnx`, `dotnet test src/Tests/UA.Facade.Tests`, the DataAccess tests if
   you touched persistence, and `bash .claude/hooks/check-architecture.sh`. Fix until all pass; show the
   commands and their output.
8. **Review.** Run the `spec-reviewer` agent with the FR IDs (and the UI IDs, for a UI item) and the range `<start>..HEAD` plus uncommitted
   changes. Fix every gap that affects correctness. Run the `architecture-reviewer` agent with the same range
   if you added a project reference, a port or an area.
9. **Finish.** Tick the FRs in `docs/progress.md`, then make one local commit on `main` for the whole group,
   including the ticks, with a message that starts with the IDs. Never push. Report in a few
   lines: what works now, how to see it (URL and role), tests added, anything left in `questions.md`.
