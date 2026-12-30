using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Administration;
using UA.Entities.Faculty;
using UA.Facade.DTO.Administration;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Rules.Administration;
using UA.Facade.Rules.Common;
using UA.Framework.Common;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Administration;

internal sealed class ActingAppointmentService(
    IRepository<ActingAppointment> appointments, IRepository<UserAccount> accounts, IRepository<Role> roles,
    IRepository<Department> departments, IRepository<ExternalExaminer> externals, IApprovalReferenceService approvals, IUnitOfWork unitOfWork, IAccessService access,
    ICurrentUser currentUser, IClock clock) : IActingAppointmentService
{
    private const string RuleId = "FR-SEC-05";
    private const int PageSize = ListPaging.PageSize;

    public async Task<PagedResult<ActingAppointmentDto>> ListAsync(int pageNumber, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.ActingAppointmentManage, departmentId: null, cancellationToken);
        var total = await appointments.Query().CountAsync(cancellationToken);
        pageNumber = ListPaging.PageFor(pageNumber, total);
        var page = await Detailed().OrderByDescending(a => a.StartDate).ThenByDescending(a => a.Id)
            .Skip((pageNumber - 1) * PageSize).Take(PageSize).ToListAsync(cancellationToken);
        return new PagedResult<ActingAppointmentDto>([.. page.Select(ToDto)], pageNumber, PageSize, total);
    }

    public async Task<ActingAppointmentDto> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.ActingAppointmentManage, departmentId: null, cancellationToken);
        return ToDto(await Detailed().SingleOrDefaultAsync(a => a.Id == id, cancellationToken) ?? throw NotFound());
    }

    public async Task RecordAsync(NewActingAppointment request, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.ActingAppointmentManage, departmentId: null, cancellationToken);
        var userName = request.UserName.Trim();

        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var account = await accounts.Query().SingleOrDefaultAsync(a => a.UserName == userName, cancellationToken)
                ?? throw new BusinessRuleException(RuleId, $"There is no account with the user name {userName}. Check it in the list of users.");
            if (SeparationOfDuties.FindOwnAccessProblem(currentUser.UserId, account.Id) is { } ownAccess)
                throw new BusinessRuleException(SeparationOfDuties.RuleId, ownAccess);
            if (await externals.Query().AnyAsync(e => e.UserAccountId == account.Id, cancellationToken))
                throw new BusinessRuleException("FR-FAC-06", "This account belongs to an external examiner, who opens only the assigned scripts and committees. Make another account for the other work.");
            if (!AccountStanding.IsUsable(account, request.EndDate))
                throw new BusinessRuleException(RuleId,
                    "The account of this person is not active until the last day of the appointment. Reactivate it or change its last day first.");

            var role = await roles.Query().AsNoTracking().SingleOrDefaultAsync(r => r.Code == request.RoleCode, cancellationToken)
                ?? throw new NotFoundException("This role does not exist. Choose one from the list.");
            var existing = await appointments.Query().AsNoTracking().Where(a => a.UserAccountId == account.Id).ToListAsync(cancellationToken);
            if (ActingAppointmentRule.FindProblem(role, request.DepartmentId, request.StartDate, request.EndDate, clock.Today, existing) is { } problem)
                throw new BusinessRuleException(RuleId, problem);
            if (request.DepartmentId is { } departmentId
                && !await departments.Query().AnyAsync(d => d.Id == departmentId && d.IsActive, cancellationToken))
                throw new NotFoundException("This department does not exist or is not active. Choose one from the list.");

            await appointments.AddAsync(new ActingAppointment
            {
                UserAccountId = account.Id,
                RoleId = role.Id,
                DepartmentId = request.DepartmentId,
                StartDate = request.StartDate,
                EndDate = request.EndDate,
                ApprovalRecordId = await approvals.RequireActingOrderAsync(
                    request.ReferenceNo, account.Id, role.Id, request.DepartmentId, cancellationToken)
            }, cancellationToken);
            account.SecurityStamp = Guid.NewGuid(); // the roles change; two records at the same moment conflict (SR-12)
        }, cancellationToken);
    }

    public async Task RevokeAsync(int id, string reason, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.ActingAppointmentManage, departmentId: null, cancellationToken);
        var appointment = await appointments.Query().SingleOrDefaultAsync(a => a.Id == id, cancellationToken) ?? throw NotFound();
        if (!ActingAppointmentRule.StateOn(clock.Today, appointment).CanBeRevoked)
            throw new BusinessRuleException(RuleId, "This appointment has ended already. Nothing needs to be done.");

        appointment.RevokedAt = clock.Now;
        appointment.RevocationReason = reason.Trim();
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private IQueryable<ActingAppointment> Detailed() => appointments.Query().AsNoTracking()
        .Include(a => a.UserAccount).Include(a => a.Role).Include(a => a.Department).Include(a => a.ApprovalRecord);

    private ActingAppointmentDto ToDto(ActingAppointment a)
    {
        var (state, canBeRevoked) = ActingAppointmentRule.StateOn(clock.Today, a);
        return new ActingAppointmentDto(a.Id, a.UserAccountId, a.UserAccount.DisplayName, a.Role.Name, a.Department?.Name, a.StartDate,
            a.EndDate, a.ApprovalRecordId, a.ApprovalRecord.ReferenceNo, state, canBeRevoked, a.RevocationReason);
    }

    private static NotFoundException NotFound() => new("This appointment does not exist. Open the list again.");
}
