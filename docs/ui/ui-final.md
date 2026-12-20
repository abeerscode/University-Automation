# UI final

Status: Waiting for decisions

Claude writes this file with `/finalize-ui` from the answers in `ui-decision.md`. Do not write answers here: the next run
replaces the file.

## The whole flow

| Step | Who | What | Status shown |
|---|---|---|---|
| 1 | You | Answer the questions in `docs/ui/ui-decision.md` and set `Status: Ready` there | Waiting for decisions |
| 2 | You | Run `/finalize-ui` | |
| 3 | Claude | Corrects the language, checks the answers against the other requirements, and writes parts 1 to 4 below | Ready to paste |
| 4 | You | Read part 1. If something is wrong, change it in `ui-decision.md` and go back to step 2 | |
| 5 | You | Copy part 2 into `docs/requirements/ui.md` with the command below. This is your approval: Claude cannot write there | |
| 6 | You | Run `/finalize-ui` again | |
| 7 | Claude | Checks the copy, connects the new file to the automation (part 4), adds the tasks (part 3) to `docs/progress.md` and commits | Connected |
| 8 | You | Run `/continue-build`, as for every other task | |

**Command for step 5** (in your own terminal, from the folder of the project). It replaces `docs/requirements/ui.md`:

```bash
sed -n '/^<!-- BEGIN ui.md -->$/,/^<!-- END ui.md -->$/{/^<!-- /!p;}' docs/ui/ui-final.md > docs/requirements/ui.md
```

**A change later:** change the answer in `ui-decision.md`, set `Status: Ready` again and start at step 2.

## Part 1. Please check

Not written yet. Claude lists here what it changed in the meaning of an answer, what does not fit another requirement, and
what is still unclear. A second table shows each reference link or image and what Claude took from it.

## Part 2. Text for `docs/requirements/ui.md`

Not written yet, so the command above must not be run now. Each answer becomes a requirement like this example:

| Your answer | Requirement |
|---|---|
| D-46: "delet buton red, others blue" | UI-46 (M): A button for a dangerous action (Delete, Deactivate, Revoke, Withdraw, Reject) shall be red (`#B42318`). The main button of a form shall be blue (`#1F4E79`). |

## Part 3. Tasks for `docs/progress.md`

Not written yet. Claude adds them itself in step 7.

## Part 4. Files that Claude connects in step 7

| File | Change |
|---|---|
| `CLAUDE.md` | Says where the UI requirements are and that every page follows them |
| `.claude/rules/web-ui.md` | Loads the UI requirements whenever a page is changed |
| `.claude/skills/implement-requirement/SKILL.md` | Reads them before a page is built and checks the page against them |
| `.claude/skills/continue-build/SKILL.md` | Knows what to do with a `UI-` task |
| `.claude/agents/spec-reviewer.md` | Also reviews pages against the `UI-` IDs |
