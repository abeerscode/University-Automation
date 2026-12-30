using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Administration;
using UA.Entities.Examinations;
using UA.Entities.Examinations.Enums;
using UA.Entities.Faculty;
using UA.Framework.Security;

namespace UA.Facade.Implementation.Administration;

/// <summary>
/// The roles that nobody gives by hand: they are held while an assignment is current (SEC1, FR-FAC-10, FR-EXM-02, FR-EXM-03). They carry no
/// department, because each page checks the assignment itself (SR-04).
/// </summary>
internal sealed class AssignedRoles(
    IRepository<MentorAssignment> mentors, IRepository<ExamCommitteeMember> seats, IRepository<ExamDuty> duties, IRepository<Role> roles)
{
    public async Task<IReadOnlyList<Role>> FindAsync(int accountId, CancellationToken cancellationToken)
    {
        List<string> codes = [];
        if (await mentors.Query().AnyAsync(m => m.EndedAt == null && m.Faculty.Employee.UserAccountId == accountId, cancellationToken))
            codes.Add(Roles.Mentor);
        foreach (var seat in await seats.Query().Where(m => m.EndedAt == null && (m.Faculty!.Employee.UserAccountId == accountId || m.ExternalExaminer!.UserAccountId == accountId))
            .Select(m => m.MemberRole).Distinct().ToListAsync(cancellationToken))
            codes.Add(seat == CommitteeRole.Chairman ? Roles.ExaminationCommitteeChairman : Roles.ExaminationCommitteeMember);
        // A question setter from outside also needs a way in; the role opens only the own duties, and each page of marks asks for the duty itself.
        foreach (var duty in await duties.Query().Where(d => d.EndedAt == null && (d.Faculty!.Employee.UserAccountId == accountId || d.ExternalExaminer!.UserAccountId == accountId))
            .Select(d => d.DutyType).Distinct().ToListAsync(cancellationToken))
            codes.Add(duty == ExamDutyType.Tabulator ? Roles.Tabulator : Roles.Examiner);
        var held = codes.Distinct().ToList();
        return held.Count == 0 ? [] : await roles.Query().AsNoTracking().Where(r => held.Contains(r.Code)).ToListAsync(cancellationToken);
    }
}
