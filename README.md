# UAS: University Automation System

This repository is set up so that **Claude Code builds the UAS** from the specification in `docs/requirements/`,
inside your n-layer .NET 10 solution in `src/`. You act as product owner: you approve database designs,
answer questions and push to GitHub.

## What is where

| Path | What it is | Who changes it |
|---|---|---|
| `CLAUDE.md` | Project brief Claude reads at the start of every session | You (rarely) |
| `CLAUDE.local.md` | Your personal notes for Claude; not committed | You |
| `docs/requirements/` | The specification, split per module | You only (Claude is blocked) |
| `docs/architecture.md` | Layers, folders, conventions | You; Claude proposes changes |
| `docs/progress.md` | The build backlog: Phase 0, then four releases, every requirement ID | Claude ticks items |
| `docs/questions.md` | Questions Claude could not answer from the specification | Claude asks, you answer |
| `docs/database/schema/` | Table designs per module, written by Claude | Claude |
| `docs/database/approvals.md` | Your approval of each schema key | You only (Claude is blocked) |
| `docs/decisions/` | Architecture decision records (ADRs) | Claude proposes, you accept |
| `.claude/settings.json` | Permissions and hooks (enforced rules) | You only (Claude is blocked) |
| `.claude/hooks/` | Scripts the hooks run | You only (Claude is blocked) |
| `.claude/rules/` | Rules that load only when Claude works in a given folder | You |
| `.claude/skills/` | Step-by-step procedures (`/continue-build`, `/bootstrap-solution`, ...) | You |
| `.claude/agents/` | Independent reviewers (spec, architecture, schema) | You |
| `src/` | Your solution (UA.API removed: the UAS is cookie-based MVC) | Claude |

## What is enforced, not just asked

| Guardrail | How |
|---|---|
| Claude cannot finish while the build, tests or architecture check fail | `Stop` hook → `verify.sh` |
| No migration for a schema you have not approved | `PreToolUse` hook → `guard-bash.sh` reads `approvals.md` |
| Specification, approvals and guardrail files are read-only to Claude | deny rules + `guard-files.sh` |
| Committed migrations are never edited | `guard-files.sh` |
| Claude never pushes, creates branches, rebases, amends or drops the database | `guard-bash.sh` + deny rules |
| Layer rules (Web.UI → Facade → DataAccess → Entities) and `IClock` instead of `DateTime.Now` | `check-architecture.sh` (run by the Stop hook) |
| Each session starts knowing the uncommitted changes, database status, approvals and the next items | `SessionStart` hook |

## First-time setup (about 15 minutes)

1. Install the .NET 10 SDK, Docker Desktop, Git, VS Code and the Claude Code extension for VS Code
   (search "Claude Code" in Extensions, then sign in with your Claude account).
2. Put this folder where you keep projects, open a terminal in it and run:
   ```
   git init
   git add .
   git commit -m "UAS: specification, Claude setup and solution skeleton"
   ```
3. Copy `.env.example` to `.env` and choose an SA password. Then run `docker compose up -d`.
   (Already running SQL Server in your own container on port 1433? Skip this step and use it.)
4. Copy `.claude/settings.local.json.example` to `.claude/settings.local.json` and put the same password in
   the connection string.
5. Open the folder in VS Code, open the Claude panel, and type `/hooks` to see the four hooks are loaded.
   Type `/context` to see that `CLAUDE.md` and the rules were found.
6. Type `/bootstrap-solution`. Claude sets up the test projects, base classes, unit of work, cookie
   authentication and EF tools (Phase 0), with one commit per item on `main`. Read its report, then run
   `git push` when you want.

## Daily workflow

Everything happens on `main`: Claude commits locally, you push.

1. Open Docker and VS Code.
2. Start a new Claude conversation and type `/continue-build`. Claude works through `docs/progress.md` and makes
   one commit per finished item: a Phase 0 item, a schema design, a migration or a group of FRs.
3. When Claude stops, read its short report and do what it is waiting for:
   - **a design to approve**: read it in `docs/database/schema/`, then type `Approved` and the date on the key's
     row in `docs/database/approvals.md`. If it is not right, type `Changes requested` and what to change.
   - **a question to answer**: write your answer under "Answer (product owner)" in `docs/questions.md`.

   Just save the file. The next `/continue-build` commits your edits for you.
4. Run `git push` whenever you want your work on GitHub.
5. Repeat from step 2. A new conversation each time keeps Claude's context clean.

To undo the latest item, tell Claude "revert the last commit". Each item is one commit, so this undoes exactly
one item.

## Tips from experience

- Keep `CLAUDE.md` short. If Claude keeps missing a rule, move it into a hook instead of making the text louder.
- Approve schemas carefully: they are the one thing that is expensive to change later.
- Ask for evidence: "show me the test output" is faster than rerunning things yourself.
- If a session goes wrong, stop it, tell Claude to "revert the last commit" if the bad work was committed, and
  improve the instruction that misled it.
- Run Claude unattended only after the first module goes smoothly, and still read the commits before you push.

## Requirements of your machine for the hooks

The hooks are bash scripts that use `perl` and `git` (both come with macOS and with Git for Windows).
On Windows, Claude Code runs hooks through Git Bash, so install Git for Windows.
