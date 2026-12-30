using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Facade.Implementation.Common;
using UA.Facade.Rules.Common;

namespace UA.Facade.Implementation.Academics;

/// <summary>The excused absences that an approval authorises (FR-SEC-09).</summary>
internal sealed class AcademicsApprovalUses(IRepository<ExcusedAbsence> excuses) : IApprovalUses
{
    public async Task<IReadOnlyList<string>> FindAsync(IReadOnlyCollection<int> recordIds, CancellationToken cancellationToken) =>
        [
            .. (await excuses.Query().AsNoTracking().Where(e => e.ApprovalRecordId != null && recordIds.Contains(e.ApprovalRecordId.Value)).OrderBy(e => e.Id)
                .Select(e => new { e.Registration.StudentId, e.FromDate, e.ToDate, e.Status }).ToListAsync(cancellationToken))
                .Select(e => $"Excused absence of student {e.StudentId}, {DateText.Show(e.FromDate)} to {DateText.Show(e.ToDate)}{(e.Status == ExcusedAbsenceStatus.Revoked ? ", taken back" : "")}")
        ];
}
