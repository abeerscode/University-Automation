using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Examinations;
using UA.Entities.Examinations.Enums;
using UA.Facade.Rules.Examinations;
using UA.Framework.Exceptions;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Examinations;

/// <summary>
/// EXM1: an examination has a course for every course with an active offering in the semester, under the committee of the batch. Both must exist first, so the
/// courses are taken over when the second of the two is made, and again when the committee asks for it. It never saves.
/// TODO FR-EXM-20, FR-EXM-21: the courses of a special examination and the separate papers of old courses.
/// </summary>
internal sealed class ExamCourseBook(
    IRepository<ExamEvent> events, IRepository<ExamCommittee> committees, IRepository<ExamCourse> courses, IRepository<Offering> offerings, ExamRoutineBook routine, IClock clock)
{
    private const string NoLongerOffered = "The course is no longer offered in this semester.";

    /// <summary>The semester-final examination of a semester; null while the Controller has not created it.</summary>
    public Task<ExamEvent?> FindFinalAsync(int termId, CancellationToken cancellationToken) => events.Query().AsNoTracking()
        .SingleOrDefaultAsync(e => e.AcademicTermId == termId && e.EventType == ExamEventType.SemesterFinal && e.CancelledAt == null, cancellationToken);

    /// <summary>After the Controller created an examination: the courses of every committee of the semester.</summary>
    public async Task TakeOverAllAsync(ExamEvent exam, CancellationToken cancellationToken)
    {
        if (exam.EventType != ExamEventType.SemesterFinal)
            return;
        foreach (var committee in await committees.Query().AsNoTracking().Where(c => c.AcademicTermId == exam.AcademicTermId).OrderBy(c => c.Id).ToListAsync(cancellationToken))
            await RefreshAsync(committee.Id, committee.BatchId, exam, cancellationToken);
    }

    public async Task<bool> IsChangedAsync(int committeeId, int batchId, ExamEvent exam, CancellationToken cancellationToken)
    {
        var wanted = await FindWantedAsync(batchId, exam.AcademicTermId, cancellationToken);
        var present = await FindPresentAsync(committeeId, exam.Id, cancellationToken);
        var taken = await FindOfOthersAsync(committeeId, exam.Id, cancellationToken);
        return wanted.Exists(w => !taken.Contains(w.CurriculumCourseId) && !present.Exists(c => c.CurriculumCourseId == w.CurriculumCourseId && c.HasTwoParts == w.HasTwoParts))
            || present.Exists(c => CanGo(c) && !wanted.Exists(w => w.CurriculumCourseId == c.CurriculumCourseId));
    }

    public async Task RefreshAsync(int committeeId, int batchId, ExamEvent exam, CancellationToken cancellationToken)
    {
        var wanted = await FindWantedAsync(batchId, exam.AcademicTermId, cancellationToken);
        var present = await FindPresentAsync(committeeId, exam.Id, cancellationToken);
        var taken = await FindOfOthersAsync(committeeId, exam.Id, cancellationToken);
        foreach (var course in wanted.Where(w => !taken.Contains(w.CurriculumCourseId)))
        {
            if (present.Find(c => c.CurriculumCourseId == course.CurriculumCourseId) is not { } row)
            {
                await courses.AddAsync(new ExamCourse
                {
                    ExamEventId = exam.Id, ExamCommitteeId = committeeId, CurriculumCourseId = course.CurriculumCourseId, MarkSchemeVersionId = course.MarkSchemeVersionId, HasTwoParts = course.HasTwoParts
                }, cancellationToken);
                continue;
            }

            if (row.HasTwoParts != course.HasTwoParts)
            {
                if (row.Duties.Any(d => d.EndedAt is null))
                    throw new BusinessRuleException(ExamDutyRule.ExamineRuleId, course.HasTwoParts
                        ? $"{row.CurriculumCourse.Course.Code} has two teachers now, so its paper has Part A and Part B. End its present duties first; then assign them for each part."
                        : $"{row.CurriculumCourse.Course.Code} has one teacher now, so its paper has no parts any more. End its present duties first; then assign them for the whole paper.");
                row.HasTwoParts = course.HasTwoParts;
            }
        }

        foreach (var gone in present.Where(c => CanGo(c) && !wanted.Exists(w => w.CurriculumCourseId == c.CurriculumCourseId)))
        {
            Cancel(gone, NoLongerOffered);
            await routine.DropAsync(exam, gone, cancellationToken);
        }
    }

    /// <summary>Takes a course off its examination and ends the duties for it.</summary>
    public void Cancel(ExamCourse course, string reason)
    {
        course.CancelledAt = clock.Now;
        foreach (var duty in course.Duties.Where(d => d.EndedAt is null))
            (duty.EndedAt, duty.EndReason) = (clock.Now, reason);
    }

    private static bool CanGo(ExamCourse course) => !course.IsSeparatePaper && !course.Entries.Any(e => e.RemovedAt is null);

    /// <summary>A paper has two parts as soon as two teachers of a section share it (BR-31, FAC2).</summary>
    private async Task<List<WantedCourse>> FindWantedAsync(int batchId, int termId, CancellationToken cancellationToken) =>
        [.. (await offerings.Query().AsNoTracking().Where(o => o.AcademicTermId == termId && o.Section.BatchId == batchId && o.Status == OfferingStatus.Active)
                .OrderBy(o => o.CurriculumCourse.Course.Code).ThenBy(o => o.Section.RollFrom)
                .Select(o => new
                {
                    o.CurriculumCourseId, o.MarkSchemeVersionId,
                    HasParts = o.CurriculumCourse.CourseType == CourseType.Theory && o.Teachers.Any(t => t.EndedAt == null && t.Duties.Any(d => d.EndedAt == null && d.PaperPart != null))
                }).ToListAsync(cancellationToken))
            .GroupBy(o => o.CurriculumCourseId).Select(g => new WantedCourse(g.Key, g.First().MarkSchemeVersionId, g.Any(o => o.HasParts)))];

    private Task<List<ExamCourse>> FindPresentAsync(int committeeId, int eventId, CancellationToken cancellationToken) =>
        courses.Query().Include(c => c.Duties).Include(c => c.Entries).Include(c => c.Sittings).Include(c => c.CurriculumCourse).ThenInclude(c => c.Course).AsSplitQuery()
            .Where(c => c.ExamEventId == eventId && c.ExamCommitteeId == committeeId && c.CancelledAt == null).ToListAsync(cancellationToken);

    /// <summary>A course is examined once per examination, also when two batches take it: the committee that came first examines it.</summary>
    private Task<List<int>> FindOfOthersAsync(int committeeId, int eventId, CancellationToken cancellationToken) =>
        courses.Query().Where(c => c.ExamEventId == eventId && c.ExamCommitteeId != committeeId && c.CancelledAt == null).Select(c => c.CurriculumCourseId).ToListAsync(cancellationToken);

    private sealed record WantedCourse(int CurriculumCourseId, int MarkSchemeVersionId, bool HasTwoParts);
}
