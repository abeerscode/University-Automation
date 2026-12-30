using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Finance;
using UA.Entities.Finance.Enums;
using UA.Facade.Implementation.Common;
using UA.Facade.Rules.Common;

namespace UA.Facade.Implementation.Finance;

/// <summary>The fees, free-studentships and refunds that an approval authorises. No amount of a student: that stays with the ledger (NFR-PRV-01).</summary>
internal sealed class FinanceApprovalUses(IRepository<FeeRate> rates, IRepository<Waiver> waivers, IRepository<Refund> refunds) : IApprovalUses
{
    public async Task<IReadOnlyList<string>> FindAsync(IReadOnlyCollection<int> recordIds, CancellationToken cancellationToken)
    {
        var fees = await rates.Query().AsNoTracking().Where(r => r.ApprovalRecordId != null && recordIds.Contains(r.ApprovalRecordId.Value)).OrderBy(r => r.Id)
            .Select(r => new { r.FeeType.Name, Department = r.Department!.Code, r.FromAdmissionYear, r.EffectiveFrom, r.Amount }).ToListAsync(cancellationToken);
        var given = await waivers.Query().AsNoTracking().Where(w => recordIds.Contains(w.ApprovalRecordId)).OrderBy(w => w.Id)
            .Select(w => new { w.LedgerAccount.StudentId, w.Share, w.AcademicTerm }).ToListAsync(cancellationToken);
        var taken = await waivers.Query().AsNoTracking().Where(w => w.RevocationApprovalRecordId != null && recordIds.Contains(w.RevocationApprovalRecordId.Value))
            .OrderBy(w => w.Id).Select(w => new { w.LedgerAccount.StudentId, w.AcademicTerm }).ToListAsync(cancellationToken);
        var returned = await refunds.Query().AsNoTracking().Where(r => recordIds.Contains(r.ApprovalRecordId)).OrderBy(r => r.Id)
            .Select(r => new { r.Payment.LedgerAccount.StudentId, r.Status }).ToListAsync(cancellationToken);
        return
        [
            .. fees.Select(f => $"{f.Name}{(f.Department is null ? "" : $" of {f.Department}")} from the batch of {f.FromAdmissionYear}: {LedgerView.Money(f.Amount)}, from {DateText.Show(f.EffectiveFrom)}"),
            .. given.Select(w => $"{(w.Share == WaiverShare.Full ? "Full" : "Half")} free-studentship of student {w.StudentId}, {LedgerView.TermText(w.AcademicTerm)}"),
            .. taken.Select(w => $"End of the free-studentship of student {w.StudentId}, {LedgerView.TermText(w.AcademicTerm)}"),
            .. returned.Select(r => $"Refund to student {r.StudentId}{(r.Status == RefundStatus.Cancelled ? ", cancelled" : "")}")
        ];
    }
}
