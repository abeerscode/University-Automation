using System.Globalization;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Entities.Examinations;
using UA.Entities.Faculty;
using UA.Entities.Faculty.Enums;
using UA.Entities.Students;
using UA.Facade.DTO.Common;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Rules.Administration;
using UA.Facade.Rules.Common;
using UA.Facade.Rules.Students;
using UA.Framework.Common;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Common;

internal sealed class ApprovalRecordService(
    IRepository<ApprovalRecord> records, IRepository<ApprovalType> types, IRepository<ApprovingBody> bodies,
    IRepository<Department> departments, IRepository<UserAccount> accounts, IRepository<ActingAppointment> appointments,
    IRepository<ConfigurationParameterValue> parameterValues, IRepository<Role> roles, IRepository<UserRole> userRoles,
    IRepository<CurriculumVersion> curricula, IRepository<CurriculumEquivalence> equivalences,
    IRepository<EmployeeStatusHistory> employeeStatuses, IRepository<AppointingAuthority> authorities,
    IRepository<AppointingAuthorityChange> authorityChanges, IRepository<StudentStatusHistory> studentStatuses,
    IRepository<StudentPlacement> placements, IRepository<StudentRecordChange> studentChanges,
    IRepository<MarkSchemeVersion> markSchemes, IReferenceDataService reference, IDocumentService documents,
    IUnitOfWork unitOfWork, IAccessService access, ICurrentUser currentUser, IClock clock, IEnumerable<IApprovalUses> modules)
    : IApprovalRecordService, IApprovalReferenceService
{
    private const string RuleId = "BR-41";
    private const int PageSize = ListPaging.PageSize;

    public async Task<PagedResult<ApprovalListItemDto>> SearchAsync(
        ApprovalSearchRequest request, CancellationToken cancellationToken = default)
    {
        var scope = await access.RequireAsync(Permissions.ApprovalView, cancellationToken);

        var query = records.Query().AsNoTracking();
        if (!scope.IsUniversityWide)
            query = query.Where(r => r.DepartmentId != null && scope.DepartmentIds.Contains(r.DepartmentId.Value));
        if (!string.IsNullOrWhiteSpace(request.Text))
        {
            var text = request.Text.Trim();
            query = query.Where(r => r.ReferenceNo.Contains(text) || r.Subject.Contains(text) || r.ApproverName!.Contains(text));
        }

        if (!string.IsNullOrWhiteSpace(request.TypeCode))
            query = query.Where(r => r.ApprovalType.Code == request.TypeCode);

        var total = await query.CountAsync(cancellationToken);
        var pageNumber = ListPaging.PageFor(request.PageNumber, total);
        var page = await Detailed(query).OrderByDescending(r => r.DecisionDate).ThenByDescending(r => r.Id)
            .Skip((pageNumber - 1) * PageSize).Take(PageSize).ToListAsync(cancellationToken);
        return new PagedResult<ApprovalListItemDto>([.. page.Select(ToListItem)], pageNumber, PageSize, total);
    }

    public async Task<ApprovalDetailsDto> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        var record = await FindAsync(id, Permissions.ApprovalView, cancellationToken);
        var recordedBy = await accounts.Query().Where(a => a.Id == record.CreatedBy).Select(a => a.DisplayName).SingleOrDefaultAsync(cancellationToken);
        var replacedBy = await records.Query().Where(r => r.SupersedesId == id)
            .Select(r => new ApprovalLinkDto(r.Id, r.ReferenceNo)).SingleOrDefaultAsync(cancellationToken);
        var replaces = await records.Query().Where(r => r.Id == record.SupersedesId)
            .Select(r => new ApprovalLinkDto(r.Id, r.ReferenceNo)).SingleOrDefaultAsync(cancellationToken);

        // Whatever was linked to a wrong record stays linked to it, so the newer records show it as well.
        var ids = await ChainAsync(record, cancellationToken);

        // Each module adds the records that its approvals authorise (FR-SEC-09).
        var uses = await appointments.Query().AsNoTracking().Where(a => ids.Contains(a.ApprovalRecordId))
            .Select(a => new { a.UserAccount.DisplayName, a.Role.Name, a.StartDate, a.EndDate }).ToListAsync(cancellationToken);
        var parameters = await parameterValues.Query().AsNoTracking()
            .Where(v => v.ApprovalRecordId != null && ids.Contains(v.ApprovalRecordId.Value))
            .Select(v => new { v.ConfigurationParameter.Name, v.Value, v.EffectiveFrom }).ToListAsync(cancellationToken);
        var curriculumUses = await curricula.Query().AsNoTracking()
            .Where(v => v.ApprovalRecordId != null && ids.Contains(v.ApprovalRecordId.Value))
            .Select(v => new { v.Program.Code, v.VersionNo, v.EffectiveFromYear }).ToListAsync(cancellationToken);
        var equivalenceUses = await equivalences.Query().AsNoTracking()
            .Where(e => e.ApprovalRecordId != null && ids.Contains(e.ApprovalRecordId.Value))
            .Select(e => new
            {
                e.OldCurriculumVersion.Program.Code, OldVersionNo = e.OldCurriculumVersion.VersionNo,
                NewVersionNo = e.NewCurriculumVersion.VersionNo, e.VersionNo
            }).ToListAsync(cancellationToken);
        var corrections = employeeStatuses.Query().Where(c => c.CorrectsId != null).Select(c => c.CorrectsId!.Value);
        var statusUses = await employeeStatuses.Query().AsNoTracking()
            .Where(h => h.ApprovalRecordId != null && ids.Contains(h.ApprovalRecordId.Value) && !corrections.Contains(h.Id))
            .Select(h => new { h.Employee.NameEnglish, h.NewStatus, h.EffectiveDate }).ToListAsync(cancellationToken);
        var authorityUses = await authorityChanges.Query().AsNoTracking().Where(c => ids.Contains(c.ApprovalRecordId)).OrderBy(c => c.Id)
            .Select(c => new
            {
                Body = c.AppointingAuthority.ApprovingBody.Name, Role = c.AppointingAuthority.Role.Name,
                c.AppointingAuthority.AppointmentKind, c.ChangeType, c.Status
            }).ToListAsync(cancellationToken);
        // The page names each student of the decision; the reason of the change stays with the student record (NFR-PRV-01).
        var studentStatusUses = await studentStatuses.Query().AsNoTracking().Where(h => h.ApprovalRecordId != null && ids.Contains(h.ApprovalRecordId.Value))
            .OrderBy(h => h.Id).Select(h => new { h.StudentId, h.NewStatus, h.EffectiveDate }).ToListAsync(cancellationToken);
        var placementUses = await placements.Query().AsNoTracking().Where(p => p.ApprovalRecordId != null && ids.Contains(p.ApprovalRecordId.Value))
            .OrderBy(p => p.Id).Select(p => new { p.StudentId, p.Section.Batch.AdmissionYear, p.Section.Name, p.StartDate }).ToListAsync(cancellationToken);
        var recordUses = await studentChanges.Query().AsNoTracking().Where(c => ids.Contains(c.ApprovalRecordId))
            .OrderBy(c => c.Id).Select(c => new { c.StudentId, c.CreatedAt }).ToListAsync(cancellationToken);
        var schemeUses = await markSchemes.Query().AsNoTracking().Where(v => v.ApprovalRecordId != null && ids.Contains(v.ApprovalRecordId.Value))
            .OrderBy(v => v.Id).Select(v => new { v.MarkScheme.Name, v.MarkScheme.Department.Code, v.VersionNo, v.EffectiveFrom }).ToListAsync(cancellationToken);
        List<string> moduleUses = [];
        foreach (var module in modules)
            moduleUses.AddRange(await module.FindAsync(ids, cancellationToken));
        var given = await userRoles.Query().AsNoTracking()
            .Where(r => r.ApprovalRecordRoleId != null && ids.Contains(r.ApprovalRecordRole!.ApprovalRecordId))
            .Select(r => new { r.ApprovalRecordRole!.UserAccountId, r.RoleId, r.DepartmentId, r.StartDate, r.RevokedAt })
            .ToListAsync(cancellationToken);

        return new ApprovalDetailsDto(ToListItem(record), record.ApprovalType.Code, record.ApprovingBody.Code, record.DepartmentId,
            record.ApproverName, record.CorrectionReason, record.ScannedDocumentId is not null, recordedBy ?? "System", record.CreatedAt,
            replaces, replacedBy,
            [.. uses.Select(a => $"Acting {a.Name}: {a.DisplayName}, {Show(a.StartDate)} to {Show(a.EndDate)}"),
                .. parameters.Select(v => $"{v.Name}: {v.Value}, from {Show(v.EffectiveFrom)}"),
                .. schemeUses.Select(v => $"Mark scheme {v.Name} of {v.Code}, version {v.VersionNo}, from {Show(v.EffectiveFrom)}"),
                .. curriculumUses.Select(v => $"Curriculum {v.Code}, version {v.VersionNo}, from the batch of {v.EffectiveFromYear}"),
                .. equivalenceUses.Select(e => $"Course equivalences {e.Code}, version {e.OldVersionNo} to version {e.NewVersionNo}, table {e.VersionNo}"),
                .. statusUses.Select(h => $"Status of {h.NameEnglish}: {StatusText(h.NewStatus)}, from {Show(h.EffectiveDate)}"),
                .. studentStatusUses.Select(h => $"Status of student {h.StudentId}: {StudentStatusText.Of(h.NewStatus)}, from {Show(h.EffectiveDate)}"),
                .. placementUses.Select(p => $"Student {p.StudentId}: batch {p.AdmissionYear}, section {p.Name}, from {Show(p.StartDate)}"),
                .. recordUses.Select(c => $"Record of student {c.StudentId} changed on {Show(DateOnly.FromDateTime(c.CreatedAt.Date))}"),
                .. moduleUses,
                .. authorityUses.Select(c => $"Who may order appointments: {(c.ChangeType == AuthorityChangeType.Add ? "add" : "end")} the {c.Body} for {AppointingAuthorityRule.Describe(c.AppointmentKind, c.Role)}, {(c.Status == AuthorityChangeStatus.Pending ? "waiting" : c.Status.ToString().ToLowerInvariant())}")],
            record.Scope?.ToString(), ScopeText(record), [.. record.Departments.Select(d => d.DepartmentId)],
            [.. record.Roles.OrderBy(l => l.UserAccount.DisplayName).Select(l => new ApprovalLineDto(
                l.UserAccount.UserName, l.UserAccount.DisplayName, l.Role.Code, l.Role.Name, l.DepartmentId, l.Department?.Name,
                given.Where(g => g.UserAccountId == l.UserAccountId && g.RoleId == l.RoleId && g.DepartmentId == l.DepartmentId)
                    .Select(g => g.RevokedAt is null ? $"Given from {Show(g.StartDate)}" : $"Given from {Show(g.StartDate)}, revoked")
                    .DefaultIfEmpty("Not used yet").Last()))]);

        static string Show(DateOnly date) => date.ToString("d MMM yyyy", CultureInfo.InvariantCulture);
        static string StatusText(EmployeeStatus status) => status == EmployeeStatus.OnLeave ? "On leave" : status.ToString();
    }

    public async Task<ApprovalChoicesDto> GetChoicesAsync(CancellationToken cancellationToken = default)
    {
        var scope = await access.RequireAsync(Permissions.ApprovalRecord, cancellationToken);
        var allDepartments = await reference.GetDepartmentsAsync(cancellationToken);
        var allBodies = await bodies.Query().AsNoTracking().OrderBy(b => b.Name)
            .Select(b => new ApprovingBodyDto(b.Code, b.Name, b.IsDepartmental)).ToListAsync(cancellationToken);
        var orderRoles = await roles.Query().AsNoTracking().Where(r => r.NeedsAuthorization || r.CanBeActing).OrderBy(r => r.Name)
            .Select(r => new RoleDto(r.Code, r.Name, r.ScopeType == RoleScopeType.Department)).ToListAsync(cancellationToken);
        return new ApprovalChoicesDto(
            await reference.GetApprovalTypesAsync(cancellationToken),
            [.. allBodies.Where(b => scope.IsUniversityWide || b.IsDepartmental)],
            [.. allDepartments.Where(d => scope.IsUniversityWide || scope.DepartmentIds.Contains(d.Id))],
            orderRoles);
    }

    public async Task<int> RecordAsync(ApprovalRequest request, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.ApprovalRecord, request.DepartmentId, cancellationToken);
        var record = await NewRecordAsync(request, corrects: null, cancellationToken);
        if (await records.Query().AnyAsync(r => r.ReferenceNo == record.ReferenceNo && r.IsCurrent, cancellationToken))
            throw InUse(record.ReferenceNo);

        await SaveWithScanAsync(request.Scan, async document =>
        {
            record.ScannedDocument = document;
            await records.AddAsync(record, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }, cancellationToken);
        return record.Id;
    }

    public async Task<int> CorrectAsync(int id, string reason, ApprovalRequest request, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.ApprovalRecord, request.DepartmentId, cancellationToken);
        var corrects = await FindAsync(id, Permissions.ApprovalRecord, cancellationToken);
        var record = await NewRecordAsync(request, corrects, cancellationToken);
        if (await records.Query().AnyAsync(r => r.ReferenceNo == record.ReferenceNo && r.IsCurrent && r.Id != id, cancellationToken))
            throw InUse(record.ReferenceNo);

        record.SupersedesId = id;
        record.CorrectionReason = reason.Trim();
        await SaveWithScanAsync(request.Scan, document => unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var wrong = await records.Query().SingleAsync(r => r.Id == id, cancellationToken);
            if (!wrong.IsCurrent)
                throw new BusinessRuleException(RuleId, "This record has been corrected already. Open the newer record and correct that one.");
            await RequireLinesInForceAsync(wrong, record, request.TypeCode, cancellationToken);

            wrong.IsCurrent = false;
            await unitOfWork.SaveChangesAsync(cancellationToken); // only one record with this number may be current

            record.ScannedDocument = document;
            if (document is null)
                record.ScannedDocumentId = wrong.ScannedDocumentId;
            await records.AddAsync(record, cancellationToken);
        }, cancellationToken), cancellationToken);
        return record.Id;
    }

    public async Task<FileDownload> OpenScanAsync(int id, CancellationToken cancellationToken = default)
    {
        var record = await FindAsync(id, Permissions.ApprovalView, cancellationToken);
        return record.ScannedDocumentId is { } documentId
            ? await documents.OpenAsync(documentId, $"Scanned copy of {record.ReferenceNo}", cancellationToken)
            : throw new NotFoundException("This record has no scanned copy.");
    }

    public async Task<int> RequireAsync(
        string referenceNo, string typeCode, int? departmentId, string? bodyCode = null, CancellationToken cancellationToken = default)
    {
        var found = await FindCurrentAsync(referenceNo, typeCode, cancellationToken);
        if (bodyCode is not null && found.ApprovingBody.Code != bodyCode)
            throw new BusinessRuleException(RuleId, $"The approval record {found.ReferenceNo} is a decision of the {found.ApprovingBody.Name}, but this step needs one of another body ({bodyCode}). Use the right reference.");
        if (ApprovalReference.FindCoverProblem(found.Scope, found.DepartmentId, [.. found.Departments.Select(d => d.DepartmentId)],
                departmentId, DepartmentNames(found)) is { } problem)
            throw new BusinessRuleException(RuleId, problem);
        return found.Id;
    }

    public async Task<int> RequireRoleOrderAsync(
        string referenceNo, int userAccountId, Role role, int? departmentId, CancellationToken cancellationToken = default)
    {
        var order = await FindCurrentAsync(referenceNo, ApprovalTypeCodes.RoleAssignment, cancellationToken);
        var line = FindLine(order, userAccountId, role.Id, departmentId, role.Name);
        if (RoleOrder.FindLineProblem(ApprovalTypeCodes.RoleAssignment, role, departmentId) is { } wrongLine)
            throw new BusinessRuleException(RuleId, wrongLine);
        if (await FindBodyProblemAsync(ApprovalTypeCodes.RoleAssignment, order.ApprovingBody, role, cancellationToken) is { } wrongBody)
            throw new BusinessRuleException(RuleId, wrongBody);

        var isFirstRegistrar = role.Code == Roles.Registrar
            && !await userRoles.Query().AnyAsync(r => r.Role.Code == Roles.Registrar, cancellationToken);
        if (RoleOrder.FindRecorderProblem(order.CreatedBy, currentUser.UserId, order.Roles.Select(l => l.UserAccountId), isFirstRegistrar) is { } recorder)
            throw new BusinessRuleException(SeparationOfDuties.RuleId, recorder);

        // A line used through an earlier version of a corrected order counts as used in the correction too.
        var ids = await ChainAsync(order, cancellationToken);
        var uses = await userRoles.Query().AsNoTracking()
            .Where(r => r.ApprovalRecordRoleId != null && ids.Contains(r.ApprovalRecordRole!.ApprovalRecordId)
                && r.ApprovalRecordRole.UserAccountId == userAccountId && r.ApprovalRecordRole.RoleId == role.Id
                && r.ApprovalRecordRole.DepartmentId == departmentId)
            .ToListAsync(cancellationToken);
        if (!RoleOrder.IsFree(uses))
            throw new BusinessRuleException(RuleId,
                $"The order {order.ReferenceNo} has given this role to this person already. A role that was lost needs a new order.");
        await HoldAsync(order.Id, cancellationToken);
        return line.Id;
    }

    public async Task<int> RequireActingOrderAsync(
        string referenceNo, int userAccountId, int roleId, int? departmentId, CancellationToken cancellationToken = default)
    {
        var id = await RequireAsync(referenceNo, ApprovalTypeCodes.ActingAppointment, departmentId, cancellationToken: cancellationToken);
        var order = await records.Query().AsNoTracking().Include(r => r.Roles).Include(r => r.ApprovingBody)
            .SingleAsync(r => r.Id == id, cancellationToken);
        if (order.Roles.Count == 0)
            throw new BusinessRuleException(RuleId,
                $"The order {order.ReferenceNo} was recorded before the system asked whom an order names. Correct the record and add the person, the office and the department.");
        var role = await roles.Query().AsNoTracking().SingleAsync(r => r.Id == roleId, cancellationToken);
        FindLine(order, userAccountId, roleId, departmentId, $"acting {role.Name}");
        if (await FindBodyProblemAsync(ApprovalTypeCodes.ActingAppointment, order.ApprovingBody, role, cancellationToken) is { } wrongBody)
            throw new BusinessRuleException(RuleId, wrongBody);
        if (RoleOrder.FindRecorderProblem(order.CreatedBy, currentUser.UserId, order.Roles.Select(l => l.UserAccountId), isFirstRegistrar: false) is { } recorder)
            throw new BusinessRuleException(SeparationOfDuties.RuleId, recorder);
        await HoldAsync(id, cancellationToken);
        return id;
    }

    /// <summary>
    /// SR-12: the order is saved together with the role or appointment it supports, so that a correction made at the same
    /// moment, which may leave out this line, and this use of the line cannot both succeed: the second save meets a
    /// changed RowVersion and is refused.
    /// </summary>
    private async Task HoldAsync(int recordId, CancellationToken cancellationToken)
    {
        var order = await records.Query().SingleOrDefaultAsync(r => r.Id == recordId && r.IsCurrent, cancellationToken)
            ?? throw new ConcurrencyException();
        order.UpdatedAt = clock.Now;
    }

    private async Task<ApprovalRecord> FindCurrentAsync(string referenceNo, string typeCode, CancellationToken cancellationToken)
    {
        referenceNo = ApprovalReference.Normalize(referenceNo);
        var found = await records.Query().AsNoTracking().AsSplitQuery()
            .Include(r => r.ApprovalType).Include(r => r.ApprovingBody).Include(r => r.Department)
            .Include(r => r.Departments).ThenInclude(d => d.Department).Include(r => r.Roles)
            .SingleOrDefaultAsync(r => r.ReferenceNo == referenceNo && r.IsCurrent, cancellationToken)
            ?? throw new BusinessRuleException(RuleId, $"There is no approval record {referenceNo}. Record the paper decision first, under Approval records.");
        return found.ApprovalType.Code == typeCode
            ? found
            : throw new BusinessRuleException(RuleId, $"The approval record {referenceNo} is of the type {found.ApprovalType.Code}, but this step needs the type {typeCode}. Use the right reference.");
    }

    private static ApprovalRecordRole FindLine(ApprovalRecord order, int userAccountId, int roleId, int? departmentId, string what) =>
        order.Roles.SingleOrDefault(l => l.UserAccountId == userAccountId && l.RoleId == roleId && l.DepartmentId == departmentId)
        ?? throw new BusinessRuleException(RuleId,
            $"The order {order.ReferenceNo} does not name this person as {what}{(departmentId is null ? "" : " of this department")}. Check the person, the role and the department, or correct the order.");

    /// <summary>The record and the wrong records it corrects, newest first.</summary>
    private async Task<List<int>> ChainAsync(ApprovalRecord record, CancellationToken cancellationToken)
    {
        List<int> ids = [record.Id];
        for (var previousId = record.SupersedesId; previousId is { } wrongId;
            previousId = await records.Query().Where(r => r.Id == wrongId).Select(r => r.SupersedesId).SingleAsync(cancellationToken))
            ids.Add(wrongId);
        return ids;
    }

    /// <summary>
    /// SEC1a: a correction keeps every line whose role or acting appointment is in force or still to come; otherwise that
    /// role must be ended first, so that nobody keeps a role that only a wrong order supports.
    /// </summary>
    private async Task RequireLinesInForceAsync(ApprovalRecord wrong, ApprovalRecord correction, string typeCode, CancellationToken cancellationToken)
    {
        var ids = await ChainAsync(wrong, cancellationToken);
        var today = clock.Today;
        var held = await userRoles.Query().AsNoTracking()
            .Where(r => r.ApprovalRecordRoleId != null && ids.Contains(r.ApprovalRecordRole!.ApprovalRecordId)
                && r.RevokedAt == null && (r.EndDate == null || r.EndDate >= today))
            .Select(r => new { r.UserAccountId, r.RoleId, r.DepartmentId, Person = r.UserAccount.DisplayName, Role = r.Role.Name, Type = ApprovalTypeCodes.RoleAssignment })
            .ToListAsync(cancellationToken);
        var acting = await appointments.Query().AsNoTracking()
            .Where(a => ids.Contains(a.ApprovalRecordId) && a.RevokedAt == null && a.EndDate >= today)
            .Select(a => new { a.UserAccountId, a.RoleId, a.DepartmentId, Person = a.UserAccount.DisplayName, Role = "acting " + a.Role.Name, Type = ApprovalTypeCodes.ActingAppointment })
            .ToListAsync(cancellationToken);

        var missing = held.Concat(acting).FirstOrDefault(g => g.Type != typeCode || !correction.Roles.Any(l =>
            l.UserAccountId == g.UserAccountId && l.RoleId == g.RoleId && l.DepartmentId == g.DepartmentId));
        if (missing is not null)
            throw new BusinessRuleException(RuleId,
                $"{missing.Person} holds the role {missing.Role} on this order. Keep that line in the correction, or revoke the role first.");
    }

    /// <summary>
    /// SEC1c: the body is on the list, in force now, for this kind of appointment and this role. Checked when the order is
    /// recorded and when it is used; an appointment made earlier is never checked again (Q-23).
    /// </summary>
    private async Task<string?> FindBodyProblemAsync(string typeCode, ApprovingBody body, Role role, CancellationToken cancellationToken)
    {
        var kind = AppointingAuthorityRule.KindOf(typeCode);
        var inForce = await authorities.Query().AsNoTracking()
            .Where(a => a.AppointmentKind == kind && a.RoleId == role.Id && a.Status == AppointingAuthorityStatus.InForce)
            .Select(a => a.ApprovingBody).ToListAsync(cancellationToken);
        return AppointingAuthorityRule.FindBodyProblem(kind, body, role, inForce);
    }

    /// <summary>
    /// SEC1c: the lines that an earlier version of the order already used. When the same body corrects its order, they stay
    /// valid even if the body has left the list since, so that the order behind a running appointment can always be corrected.
    /// </summary>
    private async Task<HashSet<(int UserAccountId, int RoleId, int? DepartmentId)>> UsedLinesAsync(
        ApprovalRecord? corrects, string typeCode, ApprovingBody body, CancellationToken cancellationToken)
    {
        if (corrects is null || corrects.ApprovingBodyId != body.Id || !RoleOrder.HasLines(typeCode))
            return [];

        var ids = await ChainAsync(corrects, cancellationToken);
        var used = typeCode == ApprovalTypeCodes.ActingAppointment
            ? await appointments.Query().AsNoTracking().Where(a => ids.Contains(a.ApprovalRecordId))
                .Select(a => new { a.UserAccountId, a.RoleId, a.DepartmentId }).ToListAsync(cancellationToken)
            : await userRoles.Query().AsNoTracking()
                .Where(r => r.ApprovalRecordRoleId != null && ids.Contains(r.ApprovalRecordRole!.ApprovalRecordId))
                .Select(r => new { r.UserAccountId, r.RoleId, r.DepartmentId }).ToListAsync(cancellationToken);
        return [.. used.Select(u => (u.UserAccountId, u.RoleId, u.DepartmentId))];
    }

    /// <param name="request">What the user entered.</param>
    /// <param name="corrects">The wrong record; null for a new decision.</param>
    /// <param name="cancellationToken">Ends the query.</param>
    private async Task<ApprovalRecord> NewRecordAsync(ApprovalRequest request, ApprovalRecord? corrects, CancellationToken cancellationToken)
    {
        var type = await types.Query().AsNoTracking().SingleOrDefaultAsync(t => t.Code == request.TypeCode && t.IsActive, cancellationToken)
            ?? throw new NotFoundException("This type of decision does not exist. Choose one from the list.");
        var body = await bodies.Query().AsNoTracking().SingleOrDefaultAsync(b => b.Code == request.BodyCode, cancellationToken)
            ?? throw new NotFoundException("This approving body does not exist. Choose one from the list.");
        if (ApprovalReference.FindProblem(body, request.DepartmentId, request.DecisionDate, clock.Today) is { } wrongApproval)
            throw new BusinessRuleException(RuleId, wrongApproval);

        var deptCode = body.Code;
        if (request.DepartmentId is { } departmentId)
            deptCode = await departments.Query().Where(d => d.Id == departmentId).Select(d => d.Code).SingleOrDefaultAsync(cancellationToken)
                ?? throw new NotFoundException("This department does not exist. Choose one from the list.");

        var referenceNo = ApprovalReference.Normalize(request.ReferenceNo);
        if (ApprovalReference.FindProblem(referenceNo, deptCode, type.Code) is { } problem)
            throw new BusinessRuleException(RuleId, problem);

        // Q-11: for whom the decision counts.
        var departmentIds = (request.DepartmentIds ?? []).Distinct().ToList();
        ApprovalScope? scope = body.IsDepartmental ? ApprovalScope.OwnDepartment
            : Enum.TryParse<ApprovalScope>(request.Scope, out var chosen) && chosen != ApprovalScope.OwnDepartment ? chosen : null;
        if (ApprovalReference.FindScopeProblem(body, scope, departmentIds) is { } wrongScope)
            throw new BusinessRuleException(RuleId, wrongScope);
        var named = await departments.Query().AsNoTracking().Where(d => departmentIds.Contains(d.Id) && d.IsActive)
            .ToListAsync(cancellationToken);
        if (named.Count != departmentIds.Count)
            throw new NotFoundException("A department you named does not exist or is not active. Choose them from the list.");

        var record = new ApprovalRecord
        {
            ReferenceNo = referenceNo,
            ApprovalTypeId = type.Id,
            ApprovingBodyId = body.Id,
            DepartmentId = request.DepartmentId,
            ApproverName = string.IsNullOrWhiteSpace(request.ApproverName) ? null : request.ApproverName.Trim(),
            DecisionDate = request.DecisionDate,
            Subject = request.Subject.Trim(),
            Scope = scope
        };
        foreach (var department in named)
            record.Departments.Add(new ApprovalRecordDepartment { DepartmentId = department.Id });

        await AddLinesAsync(record, type.Code, body, request.Lines ?? [], [.. named.Select(d => d.Name)],
            await UsedLinesAsync(corrects, type.Code, body, cancellationToken), cancellationToken);
        return record;
    }

    /// <summary>Q-10: the persons and roles an order names, each checked against the type, the list of who may order it and the scope.</summary>
    private async Task AddLinesAsync(
        ApprovalRecord record, string typeCode, ApprovingBody body, IReadOnlyList<ApprovalLineRequest> lines, IReadOnlyList<string> namedDepartments,
        HashSet<(int UserAccountId, int RoleId, int? DepartmentId)> usedLines, CancellationToken cancellationToken)
    {
        var filled = lines.Where(l => !string.IsNullOrWhiteSpace(l.UserName) || !string.IsNullOrWhiteSpace(l.RoleCode)).ToList();
        if (RoleOrder.FindCountProblem(typeCode, filled.Count) is { } count)
            throw new BusinessRuleException(RuleId, count);

        var departmentNames = record.DepartmentId is { } own
            ? await departments.Query().Where(d => d.Id == own).Select(d => d.Name).SingleAsync(cancellationToken)
            : string.Join(", ", namedDepartments);
        foreach (var line in filled)
        {
            var userName = line.UserName.Trim();
            var account = await accounts.Query().AsNoTracking().SingleOrDefaultAsync(a => a.UserName == userName, cancellationToken)
                ?? throw new BusinessRuleException(RuleId, $"There is no account with the user name {userName}. Create the account first: an order names an existing account.");
            var role = await roles.Query().AsNoTracking().SingleOrDefaultAsync(r => r.Code == line.RoleCode, cancellationToken)
                ?? throw new NotFoundException($"Choose the role of {userName} from the list.");
            if (RoleOrder.FindLineProblem(typeCode, role, line.DepartmentId) is { } wrongLine)
                throw new BusinessRuleException(RuleId, $"{userName}: {wrongLine}");
            if (!usedLines.Contains((account.Id, role.Id, line.DepartmentId))
                && await FindBodyProblemAsync(typeCode, body, role, cancellationToken) is { } wrongBody)
                throw new BusinessRuleException(RuleId, $"{userName}: {wrongBody}");
            if (ApprovalReference.FindCoverProblem(record.Scope, record.DepartmentId, [.. record.Departments.Select(d => d.DepartmentId)],
                    line.DepartmentId, departmentNames) is { } outside)
                throw new BusinessRuleException(RuleId, $"{userName}: {outside}");
            if (account.Id == currentUser.UserId)
                throw new BusinessRuleException(SeparationOfDuties.RuleId,
                    "This order gives you a role, so another person who records approvals must record it.");
            if (record.Roles.Any(l => l.UserAccountId == account.Id && l.RoleId == role.Id && l.DepartmentId == line.DepartmentId))
                throw new BusinessRuleException(RuleId, $"The line for {userName} as {role.Name} is there twice. Remove one of them.");

            record.Roles.Add(new ApprovalRecordRole { UserAccountId = account.Id, RoleId = role.Id, DepartmentId = line.DepartmentId });
        }
    }

    private Task SaveWithScanAsync(FileUpload? scan, Func<UploadedDocument?, Task> save, CancellationToken cancellationToken) =>
        scan is null ? save(null) : documents.SaveWithAsync(scan, DocumentCategoryCodes.ApprovalScan, save, cancellationToken);

    /// <summary>Also checks that the user may do this with the record.</summary>
    private async Task<ApprovalRecord> FindAsync(int id, string permission, CancellationToken cancellationToken)
    {
        await access.RequireAsync(permission, cancellationToken);
        var record = await Detailed(records.Query().AsNoTracking()).AsSplitQuery()
            .Include(r => r.Departments).ThenInclude(d => d.Department)
            .Include(r => r.Roles).ThenInclude(l => l.UserAccount)
            .Include(r => r.Roles).ThenInclude(l => l.Role)
            .Include(r => r.Roles).ThenInclude(l => l.Department)
            .SingleOrDefaultAsync(r => r.Id == id, cancellationToken)
            ?? throw new NotFoundException("This approval record does not exist. Search for it in the list.");
        await access.RequireForAsync(permission, record.DepartmentId, cancellationToken);
        return record;
    }

    private static IQueryable<ApprovalRecord> Detailed(IQueryable<ApprovalRecord> query) =>
        query.Include(r => r.ApprovalType).Include(r => r.ApprovingBody).Include(r => r.Department);

    private static string? DepartmentNames(ApprovalRecord record) =>
        record.Department?.Name ?? string.Join(", ", record.Departments.Select(d => d.Department?.Name).OrderBy(n => n));

    private static string ScopeText(ApprovalRecord record) => record.Scope switch
    {
        ApprovalScope.University => "The whole university",
        ApprovalScope.SelectedDepartments => $"Only {DepartmentNames(record)}",
        ApprovalScope.OwnDepartment => $"The department {record.Department?.Name}",
        _ when record.Department is not null => $"The department {record.Department.Name} (recorded before scopes)",
        _ => "Not recorded: correct the record to choose for whom it counts"
    };

    private static ApprovalListItemDto ToListItem(ApprovalRecord record) => new(
        record.Id, record.ReferenceNo, record.ApprovalType.Name, record.ApprovingBody.Name, record.Department?.Name,
        record.DecisionDate, record.Subject, record.IsCurrent);

    private static BusinessRuleException InUse(string referenceNo) => new(RuleId,
        $"The reference number {referenceNo} is recorded already. Use that record, or correct it if it is wrong.");
}
