using System.Globalization;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Examinations;
using UA.Facade.Implementation.Common;
using UA.Facade.Rules.Common;

namespace UA.Facade.Implementation.Examinations;

/// <summary>The committees, their new members, the grading scales and the make-up tests that an approval authorises (FR-SEC-09).</summary>
internal sealed class ExaminationsApprovalUses(IRepository<ExamCommittee> committees, IRepository<ExamCommitteeMember> members, IRepository<GradingScale> scales, IRepository<MakeUpTest> makeUps) : IApprovalUses
{
    public async Task<IReadOnlyList<string>> FindAsync(IReadOnlyCollection<int> recordIds, CancellationToken cancellationToken)
    {
        var formed = await committees.Query().AsNoTracking().Where(c => recordIds.Contains(c.ApprovalRecordId)).OrderBy(c => c.Id)
            .Select(c => new { c.Batch.Program.Code, c.Batch.AdmissionYear, c.AcademicTerm.CalendarYear, c.AcademicTerm.SemesterNo }).ToListAsync(cancellationToken);
        var named = await members.Query().AsNoTracking().Where(m => m.ApprovalRecordId != null && recordIds.Contains(m.ApprovalRecordId.Value)).OrderBy(m => m.Id)
            .Select(m => new
            {
                Name = m.Faculty != null ? m.Faculty.Employee.NameEnglish : m.ExternalExaminer!.NameEnglish, m.ExamCommittee.Batch.Program.Code, m.ExamCommittee.Batch.AdmissionYear,
                m.ExamCommittee.AcademicTerm.CalendarYear, m.ExamCommittee.AcademicTerm.SemesterNo
            }).ToListAsync(cancellationToken);
        var changed = await scales.Query().AsNoTracking().Where(s => s.ApprovalRecordId != null && recordIds.Contains(s.ApprovalRecordId.Value)).OrderBy(s => s.Id)
            .Select(s => new { s.Department.Code, s.EffectiveFrom }).ToListAsync(cancellationToken);
        var madeUp = await makeUps.Query().AsNoTracking().Where(m => m.ApprovalRecordId != null && recordIds.Contains(m.ApprovalRecordId.Value)).OrderBy(m => m.Id)
            .Select(m => new { m.StudentId, m.InCourseAssessment.Offering.CurriculumCourse.Course.Code }).ToListAsync(cancellationToken);
        return
        [
            .. formed.Select(c => string.Create(CultureInfo.InvariantCulture, $"Examination committee of {c.Code} {c.AdmissionYear}, {c.CalendarYear}, Semester {c.SemesterNo}")),
            .. named.Select(m => string.Create(CultureInfo.InvariantCulture, $"{m.Name} as a new member of the examination committee of {m.Code} {m.AdmissionYear}, {m.CalendarYear}, Semester {m.SemesterNo}")),
            .. changed.Select(s => $"Grading scale of {s.Code} from {DateText.Show(s.EffectiveFrom)}"),
            .. madeUp.Select(m => $"Make-up test of student {m.StudentId} in {m.Code}")
        ];
    }
}
