using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Finance;
using UA.Entities.Finance.Enums;
using UA.Facade.DTO.Finance;
using UA.Facade.Implementation.Academics;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Interface.Finance;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Finance;

/// <summary>FR-FIN-15, BR-40: a free-studentship takes the whole or half of the semester fee off, for one semester.</summary>
internal sealed class WaiverService(
    IRepository<Waiver> waivers, IRepository<AcademicTerm> terms, LedgerBook book, RegistrationBook registrations, IApprovalReferenceService approvals, IAccessService access, IClock clock,
    IUnitOfWork unitOfWork) : IWaiverService
{
    private const string RuleId = "BR-40";

    public async Task<IReadOnlyList<WaiverTermDto>> GetTermsAsync(CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.WaiverManage, null, cancellationToken);
        return await Open(terms.Query()).OrderBy(t => t.CalendarYear).ThenBy(t => t.SemesterNo).Select(t => new WaiverTermDto(t.Id, t.CalendarYear, t.SemesterNo))
            .ToListAsync(cancellationToken);
    }

    public async Task RecordAsync(WaiverRequest request, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.WaiverManage, null, cancellationToken);
        if (!Enum.TryParse<WaiverShare>(request.Share, out var share))
            throw Refuse("Choose a full or a half free-studentship.");
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            if (!await Open(terms.Query()).AnyAsync(t => t.Id == request.TermId, cancellationToken))
                throw Refuse("A free-studentship is for the present semester or one to come. Choose it from the list.");
            var account = await book.OpenAsync(request.StudentId, cancellationToken);
            account.RequireVersion(request.RowVersion);
            if (await waivers.Query().AnyAsync(w => w.LedgerAccountId == account.Id && w.AcademicTermId == request.TermId && w.RevokedAt == null, cancellationToken))
                throw Refuse("The student has a free-studentship for this semester already. Take it back first, to replace it.");
            var waiver = new Waiver
            {
                LedgerAccount = account, LedgerAccountId = account.Id, AcademicTermId = request.TermId, Share = share,
                ApprovalRecordId = await approvals.RequireAsync(request.ApprovalReference, ApprovalTypeCodes.FreeStudentship, account.Student!.Section.Batch.Program.DepartmentId,
                    cancellationToken: cancellationToken)
            };
            await waivers.AddAsync(waiver, cancellationToken);
            var due = account.Dues.SingleOrDefault(d => d.FeeType.Code == FeeTypeCodes.Semester && d.AcademicTermId == request.TermId && d.Status != DueStatus.Cancelled);
            if (due is not null)
                await book.ApplyAsync(account, waiver, due, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            if (book.Finish())
                await unitOfWork.SaveChangesAsync(cancellationToken);
            await registrations.FollowLedgerAsync(account, cancellationToken); // FR-ACA-08: the transaction saves it
        }, cancellationToken);
    }

    public async Task RevokeAsync(RevokeWaiverRequest request, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.WaiverManage, null, cancellationToken);
        if (string.IsNullOrWhiteSpace(request.Reason))
            throw Refuse("The reason is missing. Say why the free-studentship ends.");
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var account = await book.OpenAsync(request.StudentId, cancellationToken);
            account.RequireVersion(request.RowVersion);
            var waiver = await waivers.Query().SingleOrDefaultAsync(w => w.Id == request.WaiverId && w.LedgerAccountId == account.Id && w.RevokedAt == null, cancellationToken)
                ?? throw Refuse("This free-studentship has ended already. Open the ledger again.");
            int? approvalId = string.IsNullOrWhiteSpace(request.ApprovalReference) ? null
                : await approvals.RequireAsync(request.ApprovalReference, ApprovalTypeCodes.FreeStudentship, account.Student!.Section.Batch.Program.DepartmentId, cancellationToken: cancellationToken);
            await book.RevokeAsync(account, waiver, request.Reason.Trim(), approvalId, cancellationToken);
            if (waiver.DueId is { } dueId)
                book.Reopen(account.FindDue(dueId), request.NewDueDate);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }, cancellationToken);
    }

    private IQueryable<AcademicTerm> Open(IQueryable<AcademicTerm> query)
    {
        var (year, semesterNo) = (clock.Today.Year, clock.Today.Month <= 6 ? 1 : 2);
        return query.Where(t => t.PublishedAt != null && (t.CalendarYear > year || (t.CalendarYear == year && t.SemesterNo >= semesterNo)));
    }

    private static BusinessRuleException Refuse(string message) => new(RuleId, message);
}
