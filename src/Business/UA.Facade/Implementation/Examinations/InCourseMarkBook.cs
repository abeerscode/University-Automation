using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Examinations;
using UA.Entities.Examinations.Enums;
using UA.Facade.Interface.Common;
using UA.Facade.Rules.Academics;
using UA.Facade.Rules.Examinations;
using UA.Framework.Constants;

namespace UA.Facade.Implementation.Examinations;

/// <summary>A part of a course that the teacher marks.</summary>
/// <param name="MaxMarks">In the mark scheme.</param>
/// <param name="Held">How many tests the course has; 1 for a part marked as a whole.</param>
/// <param name="Counted">How many of them count.</param>
internal sealed record CoursePart(MarkComponentType Component, decimal MaxMarks, int Held, int Counted)
{
    public bool HasTests => Component == MarkComponentType.ContinuousAssessment;
}

/// <summary>What entering, showing and making up in-course marks share (FR-EXM-12). It never saves.</summary>
internal sealed class InCourseMarkBook(IRepository<ResultSheet> sheets, IRepository<CalendarEvent> events, IConfigurationParameterService parameters)
{
    /// <summary>The parts of the scheme that the teacher marks, in the order of the scheme (BR-13, BR-14).</summary>
    /// <param name="offering">With the course, the components of the scheme, the semester and the batch.</param>
    public async Task<IReadOnlyList<CoursePart>> PartsOfAsync(Offering offering, CancellationToken cancellationToken)
    {
        var parts = new List<CoursePart>();
        foreach (var component in offering.MarkSchemeVersion.Components.Where(c => InCourseMarkRule.IsInCourse(offering.CurriculumCourse.CourseType, c.ComponentType)).OrderBy(c => c.SortOrder))
            parts.Add(component.ComponentType != MarkComponentType.ContinuousAssessment ? new CoursePart(component.ComponentType, component.MaxMarks, 1, 1)
                : offering.CurriculumCourse.Credits >= InCourseMarkRule.FullCourseCredits
                    ? new CoursePart(component.ComponentType, component.MaxMarks, await CountAsync(ParameterCodes.ClassTestsHeld), await CountAsync(ParameterCodes.ClassTestsCounted))
                    : new CoursePart(component.ComponentType, component.MaxMarks, await CountAsync(ParameterCodes.ClassTestsHeldSmallCourse), await CountAsync(ParameterCodes.ClassTestsCountedSmallCourse)));
        return parts;

        Task<int> CountAsync(string code) => parameters.GetIntAsync(code, offering.Section.Batch.Program.DepartmentId,
            AcademicCalendarRule.Semester(offering.AcademicTerm.CalendarYear, offering.AcademicTerm.SemesterNo).Start, cancellationToken);
    }

    /// <summary>The mark of a student in a part, on the scale of the scheme. Null while a mark is missing.</summary>
    /// <param name="part">The part.</param>
    /// <param name="own">The assessments of the part that are not taken out, with their marks.</param>
    /// <param name="studentId">The student.</param>
    public static decimal? MarkOf(CoursePart part, IEnumerable<InCourseAssessment> own, string studentId)
    {
        List<TestMark> marks = [.. own.SelectMany(a => a.Marks.Where(m => m.StudentId == studentId).Select(m => new TestMark(m.Marks ?? 0, a.MaxMarks)))];
        return part.HasTests ? InCourseMarkRule.BestOf(marks, part.Held, part.Counted, part.MaxMarks) : marks.Count == 0 ? null : InCourseMarkRule.Scale(marks[0], part.MaxMarks);
    }

    /// <summary>EXM1: the marks change until the committee submits the result of the semester final.</summary>
    /// <param name="offering">With the section.</param>
    public Task<bool> IsSubmittedAsync(Offering offering, CancellationToken cancellationToken)
    {
        var (batchId, termId) = (offering.Section.BatchId, offering.AcademicTermId);
        return sheets.Query().AnyAsync(s => s.ExamCommittee.BatchId == batchId && s.ExamCommittee.AcademicTermId == termId && s.ExamEvent.EventType == ExamEventType.SemesterFinal
            && (s.Status == ResultSheetStatus.Submitted || s.Status == ResultSheetStatus.Published), cancellationToken);
    }

    /// <summary>The first day of the examination period; null while the calendar has none.</summary>
    public Task<DateOnly?> FindFinalStartAsync(int termId, CancellationToken cancellationToken) => events.Query()
        .Where(e => e.AcademicTermId == termId && e.EventType == CalendarEventType.ExaminationPeriod && e.CancelledAt == null).Select(e => (DateOnly?)e.StartDate).FirstOrDefaultAsync(cancellationToken);

    public static string NameOf(InCourseAssessment assessment) => InCourseMarkRule.NameOf(assessment.ComponentType, assessment.Kind, assessment.AssessmentNo);
}
