---
name: finalize-ui
description: Turn the product owner's answers in docs/ui/ui-decision.md into clear UI requirements in docs/ui/ui-final.md and, once the owner has copied them to docs/requirements/ui.md, connect them to the automation. The user runs /finalize-ui.
disable-model-invocation: true
---

Files: `docs/ui/ui-decision.md` (the owner's answers; change nothing in it), `docs/ui/ui-final.md` (you write it),
`docs/requirements/ui.md` (read-only to you; the owner creates it). Never run the copy command of `ui-final.md`
yourself: copying is the owner's approval.

## 0. Choose the part

Run `git status`. If the owner's edits to `docs/ui/ui-decision.md` or `docs/requirements/ui.md` are uncommitted, commit
them unchanged with the message `Product owner: UI decisions`. Run `git add` and `git commit` as separate commands.
If the argument is `final` and `ui-decision.md` still has the temporary note, do part F first. Then read the status lines
of both files in `docs/ui/`:

- `ui-decision.md` is `Draft`: name the ★ questions without an answer, remind the owner to set `Status: Ready`, and stop.
- `ui-decision.md` is `Ready`, and `ui-final.md` is not `Ready to paste` or is older than the last change of the answers
  (`git log -1` on each): do part A.
- `ui-final.md` is `Ready to paste` and its part 2 is the same as `docs/requirements/ui.md`: do part B.
- `ui-final.md` is `Ready to paste` and `docs/requirements/ui.md` is missing or different: say so, show the copy command
  again, and stop.

## F. Leave the interim (`/finalize-ui final`)

The owner has answered the questions themselves. From now on their answers are the only source.

1. Before removing anything, note for each question its `- Implement now (interim):` line, whether it has an own answer,
   and its proposal.
2. In `ui-decision.md` remove: the temporary note (the quoted block that starts with "TEMPORARY NOTE"), every line
   `- Implement now (interim):`, and item 1 of "How to fill this in" (renumber the rest). Keep the box with the command at
   the top, the proposals, the owner's answers and the reference lines unchanged. Set `Status: Ready`.
3. The demos in `docs/ui/reference/` are no longer the main reference. Read them only where an answer or a reference line
   names them. Do not delete them.
4. Commit: `UI: temporary note removed`. Then do part A as usual: an empty answer takes its proposal, and part 1 gets a third
   table `D-nn | Interim value | Value now`, one row for each question whose result changes, so the owner sees every
   change. Remove the interim marks from `ui-final.md` and from part 2.
5. Continue with the normal flow: the owner copies part 2 and runs `/finalize-ui` again, which does part B and updates
   `ui.md`, `progress.md` and the connected files where the requirements changed.

## A. Write `ui-final.md`

0. **Temporary note.** If `ui-decision.md` starts with a temporary note from the product owner, it is the answer to every
   question that has no answer of its own. Mark `ui-final.md` and `ui.md` "Interim – based on the temporary note". Write
   what is decided for each question in its line `- Implement now (interim):`, so the owner sees the present state; that
   line and the note may be changed by you, the owner's answers never. When the note is gone, remove the interim lines
   and the interim marks.
1. Take every question D-nn. An own answer always wins over the temporary note. An empty answer accepts the proposal. An empty ★ answer also takes the proposal, and is listed
   in part 1.
   **References.** For each `- Reference website:` and `- Reference image:` line that is filled in, and for links or images named in an answer:
   - Open every image in `docs/ui/images/` with the Read tool and look at it. A file that is named but missing goes to part 1.
   - Read a link with the `web-fetch` agent. It returns text, not the look: take from it only what text can show (menu items,
     structure, wording). When the answer asks for its look and there is no image, list it in part 1 and ask for a screenshot.
   - Take only what the owner says they like, and write it as exact values: colour codes measured on the image, sizes,
     positions. A requirement never says only "like the reference". It may add "see `images/<file>`" for the overall feel.
   - Never use the logos, photos or texts of other sites. Only `images/logo.*` is used as it is: copy it to `wwwroot/images/`
     in the first UI task.
   - An image that shows personal data (real names, IDs, marks, phone numbers) goes to part 1 with a request to replace it.
     Do not repeat that data anywhere.
2. Correct the language, never the meaning. Make each answer exact: colour codes, sizes, which pages and which roles.
   If an answer can mean two things, choose nothing: list it in part 1 with both meanings and keep the proposal until it is
   answered.
3. Check each answer against:
   - `docs/requirements/nfr.md` (NFR-USA-01 to 04) and the rules on deleting and privacy in `00-business-rules.md` (BR-42);
   - readable colours: calculate the contrast of each text and background; normal text needs 4.5 to 1;
   - the other answers;
   - `docs/architecture.md` and `.claude/rules/web-ui.md` (Bootstrap 5, no JavaScript framework).
   An answer that does not pass is not changed silently: list it in part 1 with the reason and a suggestion.
4. Rewrite `ui-final.md`. Keep its headings, the flow and the copy command, and set `Status: Ready to paste`.
   - **Part 1:** a table `D-nn | What you wrote | What the requirement says | Why`, only for a changed meaning, a conflict or an
     unclear answer. Say "Nothing to check" when it is empty. Then a second table
     `D-nn | Reference | What was taken from it`, one row for each reference, so the owner sees how it was understood.
   - **Part 2:** the full text of `ui.md` between the lines `<!-- BEGIN ui.md -->` and `<!-- END ui.md -->`, each alone on its
     line, with no other HTML comment between them. Start with a heading and the note used by the other files in
     `docs/requirements/`. Group by topic, as tables `ID | Requirement | Pri`, with "shall" sentences and priorities M, S or C.
     D-nn becomes UI-nn, so an ID never changes its meaning. Wishes of D-70 get UI-71 and up. A requirement that is dropped
     later stays in the list, marked "Withdrawn".
   - **Part 3:** the lines for `docs/progress.md`, each a piece of work for one session, with the UI IDs it covers:
     1. theme, CSS files and the development page with every component;
     2. the shared layouts: public, sign-in and portal with header, menu and footer;
     3. the shared parts: table, filters, pages of a list, buttons, forms, boxes, labels, messages, confirmation;
     4. the existing pages (sign-in, notices, Administration) moved to them;
     5. the frame of the dashboard. Its boxes come with the modules and FR-SEC-11.
     On a later run, list only the work for IDs that are new or changed.
   - **Part 4:** keep the list of files.
5. A new library (icons, charts) needs an ADR from `docs/decisions/0000-template.md`. Its status is `Accepted` only when the
   answer in `ui-decision.md` clearly approves that library; otherwise `Proposed`.
6. Test the copy command with the scratchpad folder as its target, and check that the result is exactly part 2.
7. Commit: `UI: requirements for review`. Never push. Tell the owner in a few lines what to check in part 1, then give the
   copy command, and say: then run `/finalize-ui` again.

## B. Connect

1. `CLAUDE.md`, "Where things are": UI requirements are in `docs/requirements/ui.md` (IDs UI-nn), and every page follows them.
   Add `UI-` to the list of requirement IDs, and to the Definition of done: "Every page follows `docs/requirements/ui.md`".
2. `.claude/rules/web-ui.md`: read `docs/requirements/ui.md` before creating or changing a page; use the shared parts and CSS
   files; where CSS may be written (UI-65). Remove a line that the new requirements replace.
3. `.claude/skills/implement-requirement/SKILL.md`: step 2 reads `ui.md` when the item has a page; step 6 builds the page from
   the shared parts and adds the boxes of this module to the dashboard of each role.
4. `.claude/skills/continue-build/SKILL.md`: a `UI-nn` item uses `implement-requirement`, without the schema check and with no
   business rules; `spec-reviewer` checks the UI IDs.
5. `.claude/agents/spec-reviewer.md`: for `UI-` IDs, and for every changed page, check the page against `ui.md`. A
   difference from an M requirement is a gap, not a matter of style.
6. `docs/progress.md`: add the lines of part 3 as `- [ ] **UI-nn ...**` under the heading
   `### User interface — docs/requirements/ui.md`, directly before the first module that has no pages yet. Add a line only once.
7. On a later run, change only what is different. Set `ui-final.md` to `Status: Connected`.
8. Run `bash .claude/hooks/check-architecture.sh`. Commit: `UI: requirements connected to the automation`. Never push. Say that
   the next `/continue-build` starts with the first UI task.
