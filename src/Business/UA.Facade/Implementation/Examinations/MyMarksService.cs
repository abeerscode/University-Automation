using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Examinations;
using UA.Entities.Students;
using UA.Facade.DTO.Academics;
using UA.Facade.DTO.Examinations;
using UA.Facade.Implementation.Academics;
using UA.Facade.Interface.Examinations;
using UA.Facade.Rules.Examinations;
using UA.Framework.Security;

namespace UA.Facade.Implementation.Examinations;

/// <summary>FR-EXM-12, UR-10, SR-04: the own marks of the signed-in student and of nobody else, as soon as they are entered.</summary>
internal sealed class MyMarksService(
    IRepository<Student> students, IRepository<Registration> registrations, IRepository<RegistrationCourse> lines, IRepository<InCourseAssessment> assessments, InCourseMarkBook book,
    AttendanceBook attendance, ICurrentUser currentUser) : IMyMarksService
{
    public async Task<MyMarksDto?> GetAsync(int? termId, CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId;
        if (userId is null || await students.Query().Where(s => s.UserAccountId == userId).Select(s => s.StudentId).SingleOrDefaultAsync(cancellationToken) is not { } studentId)
            return null;
        var inTerms = await registrations.Query().Where(r => r.StudentId == studentId && r.Status != RegistrationStatus.Cancelled).Select(r => r.AcademicTermId).ToListAsync(cancellationToken);
        var (all, _) = await attendance.FindTermsAsync(null, cancellationToken);
        List<OfferingTermDto> choices = [.. all.Where(t => inTerms.Contains(t.Id))];
        var chosen = choices.Find(t => t.Id == termId) ?? choices.Find(t => t.IsPresent) ?? choices.FirstOrDefault();
        if (chosen is null || await attendance.FindTermAsync(chosen.Id, cancellationToken) is not { } term)
            return new MyMarksDto(choices, chosen, []);

        var id = chosen.Id;
        var own = await lines.Query().AsNoTracking().AsSplitQuery().Include(l => l.Offering).ThenInclude(o => o.AcademicTerm).Include(l => l.Offering).ThenInclude(o => o.CurriculumCourse).ThenInclude(c => c.Course)
            .Include(l => l.Offering).ThenInclude(o => o.Section).ThenInclude(s => s.Batch).ThenInclude(b => b.Program)
            .Include(l => l.Offering).ThenInclude(o => o.MarkSchemeVersion).ThenInclude(v => v.Components)
            .Where(l => l.Registration.StudentId == studentId && l.Registration.AcademicTermId == id).Where(attendance.OnClassList(term)).ToListAsync(cancellationToken);
        var ids = own.ConvertAll(l => l.OfferingId);
        var tests = (await assessments.Query().AsNoTracking().Include(a => a.Marks.Where(m => m.StudentId == studentId)).Where(a => ids.Contains(a.OfferingId) && a.CancelledAt == null)
            .ToListAsync(cancellationToken)).ToLookup(a => a.OfferingId);
        var courses = new List<MyCourseMarksDto>();
        foreach (var offering in own.Select(l => l.Offering).OrderBy(o => o.CurriculumCourse.Course.Code, StringComparer.Ordinal))
            if (await book.PartsOfAsync(offering, cancellationToken) is { Count: > 0 } parts)
                courses.Add(new MyCourseMarksDto(offering.CurriculumCourse.Course.Code, offering.CurriculumCourse.Title,
                [
                    .. parts.Select(p =>
                    {
                        List<InCourseAssessment> of = [.. tests[offering.Id].Where(a => a.ComponentType == p.Component).OrderBy(a => a.AssessmentNo)];
                        return new MyPartMarksDto(InCourseMarkRule.NameOf(p.Component), p.MaxMarks, p.HasTests, p.Held, p.Counted, InCourseMarkBook.MarkOf(p, of, studentId),
                            [
                                .. of.Select(a => new MyTestMarkDto(InCourseMarkBook.NameOf(a), a.HeldOn, a.MaxMarks,
                                    a.Marks.SingleOrDefault(m => m.StudentId == studentId) is { } mark ? new MarkCellDto(mark.Marks, mark.IsAbsent, mark.MakeUpTestId is not null) : null))
                            ]);
                    })
                ]));
        return new MyMarksDto(choices, chosen, courses);
    }
}
