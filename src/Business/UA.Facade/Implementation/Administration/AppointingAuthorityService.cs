using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Entities.Common;
using UA.Facade.DTO.Administration;
using UA.Facade.DTO.Common;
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

internal sealed class AppointingAuthorityService(
    IRepository<AppointingAuthority> authorities, IRepository<AppointingAuthorityChange> changes, IRepository<ApprovalRecord> records,
    IRepository<ApprovingBody> bodies, IRepository<Role> roles, IRepository<UserRole> userRoles,
    IRepository<ActingAppointment> appointments, IApprovalReferenceService approvals, IUnitOfWork unitOfWork, IAccessService access,
    ICurrentUser currentUser, IClock clock) : IAppointingAuthorityService
{
    private const string RuleId = AppointingAuthorityRule.RuleId;
    private const int PageSize = ListPaging.PageSize;

    public async Task<AppointingAuthorityListDto> ListAsync(int pageNumber, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.UserView, departmentId: null, cancellationToken);
        var mayPropose = await MayProposeAsync(cancellationToken);
        var total = await authorities.Query().CountAsync(cancellationToken);
        pageNumber = ListPaging.PageFor(pageNumber, total);
        var page = await Detailed()
            .OrderBy(a => a.Changes.Any(c => c.Status == AuthorityChangeStatus.Pending) ? 0 : a.Status == AppointingAuthorityStatus.InForce ? 1 : 2)
            .ThenBy(a => a.AppointmentKind).ThenBy(a => a.Role.Name).ThenBy(a => a.ApprovingBody.Name).ThenByDescending(a => a.Id)
            .Skip((pageNumber - 1) * PageSize).Take(PageSize).ToListAsync(cancellationToken);

        var own = mayPropose ? await RolesOfAsync(currentUser.UserId, cancellationToken) : [];
        var inForce = await InForce().Select(a => new { a.AppointmentKind, a.RoleId }).ToListAsync(cancellationToken);
        return new AppointingAuthorityListDto(new PagedResult<AppointingAuthorityDto>(
            [.. page.Select(a => ToDto(a, mayPropose && FindEndProblem(a, own,
                inForce.Count(other => other.AppointmentKind == a.AppointmentKind && other.RoleId == a.RoleId) - 1) is null))],
            pageNumber, PageSize, total), mayPropose);
    }

    public async Task<AppointingAuthorityDetailsDto> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.UserView, departmentId: null, cancellationToken);
        var entry = await Detailed().Include(a => a.Changes).ThenInclude(c => c.ApprovalRecord)
            .Include(a => a.Changes).ThenInclude(c => c.RequestedBy).Include(a => a.Changes).ThenInclude(c => c.DecidedBy)
            .SingleOrDefaultAsync(a => a.Id == id, cancellationToken) ?? throw EntryNotFound();
        var pending = entry.Changes.SingleOrDefault(c => c.Status == AuthorityChangeStatus.Pending);

        bool mayEnd = false, mayDecide = false, mayWithdraw = false;
        string? whyNot = null;
        if (await MayProposeAsync(cancellationToken))
        {
            var own = await RolesOfAsync(currentUser.UserId, cancellationToken);
            if (pending is not null)
            {
                mayWithdraw = pending.RequestedById == currentUser.UserId;
                whyNot = mayWithdraw ? null : FindDeciderProblem(pending, entry, own);
                mayDecide = !mayWithdraw && whyNot is null;
            }
            else if (entry.Status == AppointingAuthorityStatus.InForce)
            {
                whyNot = FindEndProblem(entry, own, await CountOthersInForceAsync(entry, cancellationToken));
                mayEnd = whyNot is null;
            }
        }

        return new AppointingAuthorityDetailsDto(ToDto(entry, mayEnd),
            [.. entry.Changes.OrderByDescending(c => c.RequestedAt).ThenByDescending(c => c.Id).Select(c => new AuthorityChangeDto(
                c.Id, c.ChangeType.ToString(), c.Status.ToString(), c.Reason, c.ApprovalRecordId, c.ApprovalRecord.ReferenceNo,
                c.ApprovalRecord.Subject, c.ApprovalRecord.DecisionDate, c.ApprovalRecord.IsCurrent, c.RequestedBy.DisplayName, c.RequestedAt,
                c.DecidedBy?.DisplayName, c.DecidedAt, c.DecisionNote))],
            mayDecide, mayWithdraw, whyNot);
    }

    public async Task<AuthorityChoicesDto> GetChoicesAsync(CancellationToken cancellationToken = default)
    {
        await RequireManageAsync(cancellationToken);
        return new AuthorityChoicesDto(
            await roles.Query().AsNoTracking().Where(r => (r.CanBeActing || r.NeedsAuthorization) && r.Code != Roles.SystemAdministrator)
                .OrderBy(r => r.Name).Select(r => new RoleDto(r.Code, r.Name, r.ScopeType == RoleScopeType.Department)).ToListAsync(cancellationToken),
            await bodies.Query().AsNoTracking().OrderBy(b => b.Name)
                .Select(b => new ApprovingBodyDto(b.Code, b.Name, b.IsDepartmental)).ToListAsync(cancellationToken));
    }

    public async Task<int> ProposeAsync(NewAppointingAuthority request, CancellationToken cancellationToken = default)
    {
        await RequireManageAsync(cancellationToken);
        if (!Enum.TryParse<AppointmentKind>(request.Kind, out var kind) || !Enum.IsDefined(kind))
            throw new NotFoundException("Choose whether the entry is for acting or for permanent appointments.");
        var role = await roles.Query().AsNoTracking().SingleOrDefaultAsync(r => r.Code == request.RoleCode, cancellationToken)
            ?? throw new NotFoundException("This role does not exist. Choose one from the list.");
        var body = await bodies.Query().AsNoTracking().Include(b => b.OfficeRole).SingleOrDefaultAsync(b => b.Code == request.BodyCode, cancellationToken)
            ?? throw new NotFoundException("This body or office does not exist. Choose one from the list.");

        Refuse(RuleId, AppointingAuthorityRule.FindEntryProblem(kind, role, body));
        var live = await authorities.Query().AsNoTracking().SingleOrDefaultAsync(a => a.AppointmentKind == kind && a.RoleId == role.Id
            && a.ApprovingBodyId == body.Id && (a.Status == AppointingAuthorityStatus.Proposed || a.Status == AppointingAuthorityStatus.InForce), cancellationToken);
        if (live is not null)
            throw new BusinessRuleException(RuleId, live.Status == AppointingAuthorityStatus.InForce
                ? $"The {body.Name} may order the appointment of {AppointingAuthorityRule.Describe(kind, role.Name)} already. Nothing needs to be done."
                : "The same entry waits for confirmation already. Open it in the list.");
        Refuse(SeparationOfDuties.RuleId, AppointingAuthorityRule.FindInterestProblem(
            await RolesOfAsync(currentUser.UserId, cancellationToken), role, body.OfficeRole));

        var entry = new AppointingAuthority
        {
            AppointmentKind = kind, RoleId = role.Id, ApprovingBodyId = body.Id, Status = AppointingAuthorityStatus.Proposed
        };
        entry.Changes.Add(await NewChangeAsync(AuthorityChangeType.Add, request.ReferenceNo, request.Reason, cancellationToken));
        await authorities.AddAsync(entry, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken); // the entry and its change together (SR-12)
        return entry.Id;
    }

    public async Task ProposeEndAsync(int id, string referenceNo, string reason, CancellationToken cancellationToken = default)
    {
        await RequireManageAsync(cancellationToken);
        var entry = await Detailed().SingleOrDefaultAsync(a => a.Id == id, cancellationToken) ?? throw EntryNotFound();
        if (entry.Status != AppointingAuthorityStatus.InForce)
            throw new BusinessRuleException(RuleId, "This entry is not in force, so there is nothing to end. Open the list again.");
        if (entry.Changes.Any(c => c.Status == AuthorityChangeStatus.Pending))
            throw new BusinessRuleException(RuleId, "The end of this entry waits for confirmation already.");
        Refuse(RuleId, AppointingAuthorityRule.FindFixedRoleProblem(entry.Role));
        Refuse(SeparationOfDuties.RuleId, AppointingAuthorityRule.FindInterestProblem(
            await RolesOfAsync(currentUser.UserId, cancellationToken), entry.Role, entry.ApprovingBody.OfficeRole));
        Refuse(RuleId, AppointingAuthorityRule.FindLastEntryProblem(
            entry.AppointmentKind, entry.Role, await CountOthersInForceAsync(entry, cancellationToken)));

        var change = await NewChangeAsync(AuthorityChangeType.End, referenceNo, reason, cancellationToken);
        change.AppointingAuthorityId = entry.Id;
        await changes.AddAsync(change, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task DecideAsync(int changeId, bool confirm, string? note, CancellationToken cancellationToken = default)
    {
        await RequireManageAsync(cancellationToken);
        var change = await FindPendingAsync(changeId, cancellationToken);
        var entry = change.AppointingAuthority;
        Refuse(SeparationOfDuties.RuleId, FindDeciderProblem(change, entry, await RolesOfAsync(currentUser.UserId, cancellationToken)));

        note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        if (confirm)
            await ConfirmAsync(change, entry, cancellationToken);
        else if (note is null)
            throw new BusinessRuleException(RuleId, "Enter the reason in the note, so that the person who entered the change knows what is wrong.");
        else if (change.ChangeType == AuthorityChangeType.Add)
            entry.Status = AppointingAuthorityStatus.NotAdopted;

        Close(change, confirm ? AuthorityChangeStatus.Confirmed : AuthorityChangeStatus.Rejected, note);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task WithdrawAsync(int changeId, string reason, CancellationToken cancellationToken = default)
    {
        await RequireManageAsync(cancellationToken);
        var change = await FindPendingAsync(changeId, cancellationToken);
        if (change.RequestedById != currentUser.UserId)
            throw new BusinessRuleException(SeparationOfDuties.RuleId, "Only the person who entered this change may withdraw it. You can reject it instead.");

        if (change.ChangeType == AuthorityChangeType.Add)
            change.AppointingAuthority.Status = AppointingAuthorityStatus.NotAdopted;
        Close(change, AuthorityChangeStatus.Withdrawn, reason.Trim());
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Everything that was true when the change was entered must still be true (SEC1c, open points 7 and 8).</summary>
    private async Task ConfirmAsync(AppointingAuthorityChange change, AppointingAuthority entry, CancellationToken cancellationToken)
    {
        if (entry.Status != (change.ChangeType == AuthorityChangeType.Add ? AppointingAuthorityStatus.Proposed : AppointingAuthorityStatus.InForce))
            throw new BusinessRuleException(RuleId, "The entry has changed since this change was entered, so the change cannot be confirmed. Reject it, or ask the person who entered it to withdraw it.");
        if (!change.ApprovalRecord.IsCurrent)
            throw new BusinessRuleException(RuleId,
                $"The decision {change.ApprovalRecord.ReferenceNo} was corrected after this change was entered, so the change cannot be confirmed. The person who entered it must withdraw it and enter it again with the newer record.");
        Refuse(SeparationOfDuties.RuleId, AppointingAuthorityRule.FindInterestProblem(
            await RolesOfAsync(change.RequestedById, cancellationToken), entry.Role, entry.ApprovingBody.OfficeRole, isRequester: true));

        if (change.ChangeType == AuthorityChangeType.Add)
        {
            Refuse(RuleId, AppointingAuthorityRule.FindEntryProblem(entry.AppointmentKind, entry.Role, entry.ApprovingBody));
            entry.Status = AppointingAuthorityStatus.InForce;
            entry.InForceFrom = clock.Now;
            Hold(change.ApprovalRecord);
            return;
        }

        Refuse(RuleId, AppointingAuthorityRule.FindFixedRoleProblem(entry.Role));
        var others = await authorities.Query().Where(a => a.Id != entry.Id && a.AppointmentKind == entry.AppointmentKind
            && a.RoleId == entry.RoleId && a.Status == AppointingAuthorityStatus.InForce).ToListAsync(cancellationToken);
        Refuse(RuleId, AppointingAuthorityRule.FindLastEntryProblem(entry.AppointmentKind, entry.Role, others.Count));

        entry.Status = AppointingAuthorityStatus.Ended;
        entry.EndedAt = clock.Now;
        Hold(change.ApprovalRecord);
        foreach (var other in others) // so that the last two entries of a role cannot both end at the same moment
            Hold(other);
    }

    /// <summary>
    /// SR-12: saves a row that this confirmation relies on, although nothing in it changes. Somebody who changes that row at the
    /// same moment meets a changed RowVersion: one of the two is refused.
    /// </summary>
    private void Hold(AuditableEntity row) => row.UpdatedAt = clock.Now;

    private void Close(AppointingAuthorityChange change, AuthorityChangeStatus status, string? note)
    {
        change.Status = status;
        change.DecidedById = currentUser.UserId;
        change.DecidedAt = clock.Now;
        change.DecisionNote = note;
    }

    private async Task<AppointingAuthorityChange> NewChangeAsync(
        AuthorityChangeType type, string referenceNo, string reason, CancellationToken cancellationToken)
    {
        var recordId = await approvals.RequireAsync(
            referenceNo, ApprovalTypeCodes.AppointingAuthority, departmentId: null, ApprovingBodyCodes.Syndicate, cancellationToken);
        var recordedBy = await records.Query().Where(r => r.Id == recordId).Select(r => r.CreatedBy).SingleAsync(cancellationToken);
        Refuse(SeparationOfDuties.RuleId, AppointingAuthorityRule.FindRecorderProblem(recordedBy, deciderId: null));
        return new AppointingAuthorityChange
        {
            ChangeType = type,
            ApprovalRecordId = recordId,
            Reason = reason.Trim(),
            RequestedById = currentUser.UserId ?? throw new AccessDeniedException("Sign in again to change this list."),
            RequestedAt = clock.Now,
            Status = AuthorityChangeStatus.Pending
        };
    }

    /// <summary>Whether this user may confirm or reject the change (BR-43, Q-22).</summary>
    private string? FindDeciderProblem(AppointingAuthorityChange change, AppointingAuthority entry, IReadOnlyCollection<string> ownRoles) =>
        SeparationOfDuties.FindApprovalProblem(currentUser.UserId, change.RequestedById)
        ?? AppointingAuthorityRule.FindRecorderProblem(change.ApprovalRecord.CreatedBy, currentUser.UserId)
        ?? AppointingAuthorityRule.FindInterestProblem(ownRoles, entry.Role, entry.ApprovingBody.OfficeRole);

    /// <summary>Whether this user may propose to end the entry, to show only the buttons that work.</summary>
    private static string? FindEndProblem(AppointingAuthority entry, IReadOnlyCollection<string> ownRoles, int othersInForce) =>
        entry.Status != AppointingAuthorityStatus.InForce || entry.Changes.Any(c => c.Status == AuthorityChangeStatus.Pending)
            ? "Nothing to end."
            : AppointingAuthorityRule.FindFixedRoleProblem(entry.Role)
                ?? AppointingAuthorityRule.FindInterestProblem(ownRoles, entry.Role, entry.ApprovingBody.OfficeRole)
                ?? AppointingAuthorityRule.FindLastEntryProblem(entry.AppointmentKind, entry.Role, othersInForce);

    private async Task<AppointingAuthorityChange> FindPendingAsync(int changeId, CancellationToken cancellationToken)
    {
        var change = await changes.Query().Include(c => c.ApprovalRecord)
            .Include(c => c.AppointingAuthority).ThenInclude(a => a.Role)
            .Include(c => c.AppointingAuthority).ThenInclude(a => a.ApprovingBody).ThenInclude(b => b.OfficeRole)
            .SingleOrDefaultAsync(c => c.Id == changeId, cancellationToken)
            ?? throw new NotFoundException("This change does not exist. Open the list again.");
        return change.Status == AuthorityChangeStatus.Pending
            ? change
            : throw new BusinessRuleException(RuleId, "This change does not wait any more: somebody has decided on it or withdrawn it. Open the entry again.");
    }

    private Task<int> CountOthersInForceAsync(AppointingAuthority entry, CancellationToken cancellationToken) =>
        InForce().CountAsync(a => a.Id != entry.Id && a.AppointmentKind == entry.AppointmentKind && a.RoleId == entry.RoleId, cancellationToken);

    private IQueryable<AppointingAuthority> InForce() =>
        authorities.Query().AsNoTracking().Where(a => a.Status == AppointingAuthorityStatus.InForce);

    private IQueryable<AppointingAuthority> Detailed() => authorities.Query().AsNoTracking().AsSplitQuery()
        .Include(a => a.Role).Include(a => a.ApprovingBody).ThenInclude(b => b.OfficeRole).Include(a => a.Changes);

    private Task<List<string>> RolesOfAsync(int? userId, CancellationToken cancellationToken) =>
        RolesOfPerson.FindAsync(userRoles, appointments, userId, clock.Today, cancellationToken);

    private Task RequireManageAsync(CancellationToken cancellationToken) =>
        access.RequireForAsync(Permissions.AppointingAuthorityManage, departmentId: null, cancellationToken);

    private async Task<bool> MayProposeAsync(CancellationToken cancellationToken) =>
        (await access.FindScopeAsync(Permissions.AppointingAuthorityManage, cancellationToken)).IsUniversityWide;

    private static void Refuse(string ruleId, string? problem)
    {
        if (problem is not null)
            throw new BusinessRuleException(ruleId, problem);
    }

    private static AppointingAuthorityDto ToDto(AppointingAuthority a, bool mayEnd) => new(
        a.Id, a.AppointmentKind.ToString(), a.Role.Name, a.ApprovingBody.Name,
        a.Status switch
        {
            AppointingAuthorityStatus.InForce => "In force",
            AppointingAuthorityStatus.NotAdopted => "Not adopted",
            _ => a.Status.ToString()
        },
        a.InForceFrom, a.EndedAt, a.Changes.SingleOrDefault(c => c.Status == AuthorityChangeStatus.Pending)?.ChangeType.ToString(), mayEnd);

    private static NotFoundException EntryNotFound() => new("This entry does not exist. Open the list again.");
}
