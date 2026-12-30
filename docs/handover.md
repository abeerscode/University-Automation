# Handover: where the work stopped (2026-12-31)

For the next session, on any computer. Delete this file when FR-EXM-07 is finished.

## State

- 93 of 180 items are done. The last finished ones are FR-EXM-06 and FR-EXM-12 (`62abc61`). On that commit all tests passed: 1,849 Facade, 267 DataAccess, 103 web.
- The tests owed for the part built without them (27% to 50%) are written. Every new item is built with its tests, as CLAUDE.md says.
- FR-EXM-07 (clashes and make-up days) is half built and committed as work in progress. It compiles and its Facade tests pass, but nothing uses it yet. It has had no review and no page test.

## FR-EXM-07: what is left

Files: `ExamClash*`, `ExamMakeUpBook.cs`, `Views/ExamClashes/`.

1. Register `ExamMakeUpBook` and `IExamClashService` in the Facade `DependencyInjection.cs`. Until then `/Examinations/ExamClashes` fails; no page links to it.
2. Link "Clashes and make-up days" from `Views/ExamRoutines/Details.cshtml`, for the examination office only.
3. Q-35: call `ExamMakeUpBook.FollowCalendarAsync` in `AcademicCalendarService` after `KeepMakeUpDaysAsync`, when a holiday is added or changed in a published calendar. The constructor in `AcademicCalendarServiceTests` changes too.
4. Show the make-up date of a paper on the student's form (`MyExamEntryService`). Remove the `TODO FR-EXM-07` in `ExamRoutineService`.
5. Page test, sample data (a clash needs a student with a retake), `spec-reviewer`, tick, commit, sample data command.

Then: FR-EXM-08 (seat plans), FR-EXM-09, FR-EXM-05 (admit card), and the next items of an approved key.

## Not tried on the pages yet

- Uploading an Excel file of in-course marks through the form.
- Approving a make-up test or an excused absence through the form.

## Waiting for the product owner

- Designs without approval, not to be built: SEC1b, SEC1d, SEC1e, STU2, ACA3, ADM1, WEB1.
- Open questions in `docs/questions.md`; Q-91 and Q-92 concern the newest items.

## Good to know

- After ticking an item, run `bash tools/progress-bar.sh`.
- `tools/backup-database.sh` and `tools/restore-database.sh` carry the main database to another computer.
- From 2027-01-01 the present semester of the sample data is 2027, Semester 1.
- The database file alone is not enough: the site keeps its keys (NID numbers, uploaded files) and the uploaded files in the folder `UAS`
  of the user's local data (macOS `~/Library/Application Support/UAS`, Windows `%LOCALAPPDATA%\UAS`, Linux `~/.local/share/UAS`). Copy that
  folder with the database, never into git.
