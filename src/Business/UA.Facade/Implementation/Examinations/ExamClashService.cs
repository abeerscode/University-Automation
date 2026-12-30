using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Examinations;
using UA.Facade.DTO.Examinations;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Examinations;
using UA.Facade.Rules.Common;
using UA.Facade.Rules.Examinations;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Examinations;

/// <summary>FR-EXM-07, BR-34, Q-35. As the routine: every change writes the examination, whose RowVersion finds a second person (SR-12).</summary>
internal sealed class ExamClashService(
    IRepository<ExamEvent> events, IRepository<Room> rooms, ExamMakeUpBook book, IAccessService access, IClock clock, IUnitOfWork unitOfWork) : IExamClashService
{
    public async Task<ExamClashesDto> GetAsync(int examEventId, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.ExamScheduleManage, null, cancellationToken);
        var exam = await events.Query().AsNoTracking().SingleOrDefaultAsync(e => e.Id == examEventId, cancellationToken) ?? throw NotFound();
        var at = await LoadAsync(exam, cancellationToken);
        var publishes = (await access.FindScopeAsync(Permissions.ExamSchedulePublish, cancellationToken)).IsUniversityWide;
        var closed = FindClosedProblem(exam, at);
        var mayChange = closed is null && (exam.RoutinePublishedAt is null || publishes);
        return new ExamClashesDto(exam.Id, exam.Name, Convert.ToBase64String(exam.RowVersion), exam.RoutinePublishedAt is not null, at.Days,
            [
                .. at.Clashes.GroupBy(c => (c.Moves.ExamCourseId, c.Moves.Date, c.Moves.Time)).OrderBy(g => g.Key.Date).ThenBy(g => g.Key.Time.Start).ThenBy(g => g.First().Moves.Code, StringComparer.Ordinal)
                    .Select(g => new PaperClashDto(g.Key.ExamCourseId, g.First().Moves.Code, TitleOf(at, g.Key.ExamCourseId), g.Key.Date, ToDto(g.Key.Time),
                        [.. g.Select(c => new ClashStudentDto(c.Moves.StudentId, NameOf(at, c.Moves.StudentId), c.Stays.Code)).OrderBy(s => s.StudentId, StringComparer.Ordinal)]))
            ],
            [
                .. at.MakeUps.GroupBy(l => l.MakeUpSitting!).OrderBy(g => g.Key.ExamSlot.ExamDate).ThenBy(g => g.Key.ExamSlot.StartTime).ThenBy(g => g.Key.Id).Select(g =>
                {
                    var (slot, course) = (g.Key.ExamSlot, g.First().ExamCourse);
                    return new MakeUpPaperDto(g.Key.Id, course.Id, course.CurriculumCourse.Course.Code, course.CurriculumCourse.Title, slot.ExamDate, new ExamTimeDto(slot.StartTime, slot.EndTime),
                        [.. g.DistinctBy(l => l.ExamEntryForm.StudentId).Select(l => new ClashStudentDto(l.ExamEntryForm.StudentId, l.ExamEntryForm.Student.NameEnglish, null)).OrderBy(s => s.StudentId, StringComparer.Ordinal)],
                        FindReturnClashes(at, [.. g]).Count > 0, at.Days.Contains(slot.ExamDate) ? null : "This is no make-up day of the calendar now. Choose another day.", mayChange && slot.ExamDate > clock.Today);
                })
            ], mayChange, closed);
    }

    public Task PlaceAsync(MakeUpPaperRequest request, CancellationToken cancellationToken = default) => ChangeAsync(request.ExamEventId, request.RowVersion, async (exam, at) =>
    {
        var time = new SittingTime(request.Time.Start, request.Time.End);
        if (ExamRoutineRule.FindTimesProblem([time]) is { } wrong)
            throw Refuse(wrong);
        if (request.Date <= clock.Today)
            throw Refuse("This day has come already. Choose a later day.");
        if (!at.Days.Contains(request.Date))
            throw Refuse($"The make-up days are {string.Join(", ", at.Days.Select(d => DateText.Show(d)))}. Choose one of them.");
        var lines = request.SittingId is { } sittingId ? FindMakeUp(at, sittingId) : FindClashing(at, request.ExamCourseId);
        List<string> students = [.. lines.Select(l => l.ExamEntryForm.StudentId).Distinct()];
        if (lines[0].MakeUpSitting is { CancelledAt: null, ExamSlot: { } now } && now.ExamDate == request.Date && now.StartTime == time.Start && now.EndTime == time.End && lines.TrueForAll(l => l.MakeUpSitting == lines[0].MakeUpSitting))
            throw Refuse("The paper is there already. Choose another day or time, or go back.");
        if (ExamClashRule.FindMakeUpProblem(students, lines[0].ExamCourseId, request.Date, time, at.Sittings, at.Seats) is { } problem)
            throw Refuse(problem);
        await book.PutAsync(exam.Id, lines, request.Date, time, cancellationToken);
        return lines;
    }, cancellationToken);

    public Task ReturnAsync(int examEventId, int sittingId, string rowVersion, CancellationToken cancellationToken = default) => ChangeAsync(examEventId, rowVersion, async (_, at) =>
    {
        var lines = FindMakeUp(at, sittingId);
        if (lines[0].ExamCourse.Sittings.SingleOrDefault(s => s.CancelledAt is null && !s.IsMakeUp) is not { } ordinary)
            throw Refuse("The paper has no ordinary day now. Give it one in the routine first.");
        if (ordinary.ExamSlot.ExamDate <= clock.Today)
            throw Refuse($"The ordinary day of the paper was {DateText.Show(ordinary.ExamSlot.ExamDate)}. Keep it on the make-up day.");
        if (FindReturnClashes(at, lines) is [var clash, ..])
            throw Refuse($"{clash.Moves.StudentId} would sit {clash.Stays.Code} and {clash.Moves.Code} at the same time again. Keep it on the make-up day.");
        await book.ReturnAsync(lines, cancellationToken);
        return lines;
    }, cancellationToken);

    private Task ChangeAsync(int examEventId, string rowVersion, Func<ExamEvent, Situation, Task<List<ExamEntryCourse>>> change, CancellationToken cancellationToken) => unitOfWork.ExecuteInTransactionAsync(async () =>
    {
        await access.RequireForAsync(Permissions.ExamScheduleManage, null, cancellationToken);
        var exam = await events.Query().SingleOrDefaultAsync(e => e.Id == examEventId, cancellationToken) ?? throw NotFound();
        if (exam.RoutinePublishedAt is not null)
            await access.RequireForAsync(Permissions.ExamSchedulePublish, null, cancellationToken); // students see each change at once
        if (Convert.ToBase64String(exam.RowVersion) != rowVersion)
            throw new ConcurrencyException();
        events.Update(exam); // before anything else is loaded, so that only this row counts as changed
        var at = await LoadAsync(exam, cancellationToken);
        if (FindClosedProblem(exam, at) is { } closed)
            throw Refuse(closed);
        await book.TellAsync(exam, await change(exam, at), cancellationToken);
    }, cancellationToken);

    private async Task<Situation> LoadAsync(ExamEvent exam, CancellationToken cancellationToken)
    {
        var all = await book.FindEntriesAsync(exam.Id, cancellationToken);
        List<StudentSitting> sat = [.. all.Select(l => ExamMakeUpBook.ToSitting(l, ExamMakeUpBook.SittingOf(l))).OfType<StudentSitting>()];
        var own = all.FindAll(l => l.ExamEventId == exam.Id);
        var ids = own.Select(l => l.Id).ToHashSet();
        var halls = await rooms.Query().AsNoTracking().Where(r => r.IsActive && r.SeatRows > 0 && r.SeatColumns > 0).Select(r => new { r.SeatRows, r.SeatColumns, r.Capacity }).ToListAsync(cancellationToken);
        return new Situation(own, sat, [.. ExamClashRule.FindClashes(sat).Where(c => ids.Contains(c.Moves.EntryId))], own.FindAll(l => l.MakeUpSitting is { CancelledAt: null }),
            await book.FindDaysAsync(exam.AcademicTermId, cancellationToken), halls.Sum(h => ExamRoutineRule.SeatsOf(h.SeatRows!.Value, h.SeatColumns!.Value, h.Capacity)));
    }

    /// <summary>Every line of the students whose paper clashes: two old courses can lead to one paper.</summary>
    private static List<ExamEntryCourse> FindClashing(Situation at, int examCourseId)
    {
        var students = at.Clashes.Where(c => c.Moves.ExamCourseId == examCourseId).Select(c => c.Moves.StudentId).ToHashSet();
        var lines = at.Own.FindAll(l => l.ExamCourseId == examCourseId && students.Contains(l.ExamEntryForm.StudentId));
        return lines.Count > 0 ? lines : throw Refuse("No student has a clash with this paper any more. Look at the list again.");
    }

    private static List<ExamEntryCourse> FindMakeUp(Situation at, int sittingId)
    {
        var lines = at.MakeUps.FindAll(l => l.MakeUpSitting!.Id == sittingId);
        return lines.Count > 0 ? lines : throw new NotFoundException("This make-up paper does not exist any more. Look at the list again.");
    }

    /// <summary>The clashes of these students if they sat the paper at its ordinary time.</summary>
    private static IReadOnlyList<ExamClash> FindReturnClashes(Situation at, List<ExamEntryCourse> lines)
    {
        var (ids, students) = (lines.Select(l => l.Id).ToHashSet(), lines.Select(l => l.ExamEntryForm.StudentId).ToHashSet());
        var ordinary = lines.Select(l => ExamMakeUpBook.ToSitting(l, l.ExamCourse.Sittings.SingleOrDefault(s => s.CancelledAt is null && !s.IsMakeUp))).OfType<StudentSitting>();
        return [.. ExamClashRule.FindClashes([.. at.Sittings.Where(s => students.Contains(s.StudentId) && !ids.Contains(s.EntryId)), .. ordinary])
            .Where(c => c.Moves.ExamCourseId == lines[0].ExamCourseId || c.Stays.ExamCourseId == lines[0].ExamCourseId)];
    }

    private string? FindClosedProblem(ExamEvent exam, Situation at) =>
        exam.CancelledAt is not null ? "This examination is cancelled."
        : at.Days.Count == 0 ? "The academic calendar has no make-up days for this examination. The Registrar enters them first."
        : clock.Today >= at.Days[^1] ? "The make-up days are over." : null;

    private static string TitleOf(Situation at, int examCourseId) => at.Own.Find(l => l.ExamCourseId == examCourseId)!.ExamCourse.CurriculumCourse.Title;

    private static string NameOf(Situation at, string studentId) => at.Own.Find(l => l.ExamEntryForm.StudentId == studentId)!.ExamEntryForm.Student.NameEnglish;

    private static ExamTimeDto ToDto(SittingTime time) => new(time.Start, time.End);

    private static BusinessRuleException Refuse(string message) => new(ExamClashRule.RuleId, message);

    private static NotFoundException NotFound() => new("This examination does not exist. Choose one from the list.");

    /// <param name="Own">The lines of this examination.</param>
    /// <param name="Sittings">Where every student of it sits, also in another examination.</param>
    /// <param name="Clashes">Those whose second paper is one of this examination.</param>
    private sealed record Situation(
        List<ExamEntryCourse> Own, List<StudentSitting> Sittings, IReadOnlyList<ExamClash> Clashes, List<ExamEntryCourse> MakeUps, IReadOnlyList<DateOnly> Days, int Seats);
}
