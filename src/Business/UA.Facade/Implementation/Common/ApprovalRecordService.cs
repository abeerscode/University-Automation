using System.Globalization;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Administration;
using UA.Facade.DTO.Common;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Rules.Common;
using UA.Framework.Common;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Common;

internal sealed class ApprovalRecordService(
    IRepository<ApprovalRecord> records, IRepository<ApprovalType> types, IRepository<ApprovingBody> bodies,
    IRepository<Department> departments, IRepository<UserAccount> accounts, IRepository<ActingAppointment> appointments,
    IRepository<ConfigurationParameterValue> parameterValues,
    IReferenceDataService reference, IDocumentService documents, IUnitOfWork unitOfWork, IAccessService access, IClock clock)
    : IApprovalRecordService, IApprovalReferenceService
{
    private const string RuleId = "BR-41";
    private const int PageSize = 25;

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
        var pageNumber = Math.Max(1, request.PageNumber);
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
        List<int> ids = [id];
        for (var previousId = record.SupersedesId; previousId is { } wrongId;
            previousId = await records.Query().Where(r => r.Id == wrongId).Select(r => r.SupersedesId).SingleAsync(cancellationToken))
            ids.Add(wrongId);

        // Each module adds the records that its approvals authorise (FR-SEC-09).
        var uses = await appointments.Query().AsNoTracking().Where(a => ids.Contains(a.ApprovalRecordId))
            .Select(a => new { a.UserAccount.DisplayName, a.Role.Name, a.StartDate, a.EndDate }).ToListAsync(cancellationToken);
        var parameters = await parameterValues.Query().AsNoTracking()
            .Where(v => v.ApprovalRecordId != null && ids.Contains(v.ApprovalRecordId.Value))
            .Select(v => new { v.ConfigurationParameter.Name, v.Value, v.EffectiveFrom }).ToListAsync(cancellationToken);
        return new ApprovalDetailsDto(ToListItem(record), record.ApprovalType.Code, record.ApprovingBody.Code, record.DepartmentId,
            record.ApproverName, record.CorrectionReason, record.ScannedDocumentId is not null, recordedBy ?? "System", record.CreatedAt,
            replaces, replacedBy,
            [.. uses.Select(a => $"Acting {a.Name}: {a.DisplayName}, {Show(a.StartDate)} to {Show(a.EndDate)}"),
                .. parameters.Select(v => $"{v.Name}: {v.Value}, from {Show(v.EffectiveFrom)}")]);

        static string Show(DateOnly date) => date.ToString("d MMM yyyy", CultureInfo.InvariantCulture);
    }

    public async Task<ApprovalChoicesDto> GetChoicesAsync(CancellationToken cancellationToken = default)
    {
        var scope = await access.RequireAsync(Permissions.ApprovalRecord, cancellationToken);
        var allDepartments = await reference.GetDepartmentsAsync(cancellationToken);
        var allBodies = await bodies.Query().AsNoTracking().OrderBy(b => b.Name)
            .Select(b => new ApprovingBodyDto(b.Code, b.Name, b.IsDepartmental)).ToListAsync(cancellationToken);
        return new ApprovalChoicesDto(
            await reference.GetApprovalTypesAsync(cancellationToken),
            [.. allBodies.Where(b => scope.IsUniversityWide || b.IsDepartmental)],
            [.. allDepartments.Where(d => scope.IsUniversityWide || scope.DepartmentIds.Contains(d.Id))]);
    }

    public async Task<int> RecordAsync(ApprovalRequest request, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.ApprovalRecord, request.DepartmentId, cancellationToken);
        var record = await NewRecordAsync(request, cancellationToken);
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
        await FindAsync(id, Permissions.ApprovalRecord, cancellationToken);
        var record = await NewRecordAsync(request, cancellationToken);
        if (await records.Query().AnyAsync(r => r.ReferenceNo == record.ReferenceNo && r.IsCurrent && r.Id != id, cancellationToken))
            throw InUse(record.ReferenceNo);

        record.SupersedesId = id;
        record.CorrectionReason = reason.Trim();
        await SaveWithScanAsync(request.Scan, document => unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var wrong = await records.Query().SingleAsync(r => r.Id == id, cancellationToken);
            if (!wrong.IsCurrent)
                throw new BusinessRuleException(RuleId, "This record has been corrected already. Open the newer record and correct that one.");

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
        referenceNo = ApprovalReference.Normalize(referenceNo);
        var found = await records.Query().AsNoTracking().Where(r => r.ReferenceNo == referenceNo && r.IsCurrent)
            .Select(r => new
            {
                r.Id, r.ApprovalType.Code, BodyCode = r.ApprovingBody.Code, BodyName = r.ApprovingBody.Name, r.DepartmentId,
                DepartmentName = r.Department == null ? null : r.Department.Name
            }).SingleOrDefaultAsync(cancellationToken);
        if (found is null)
            throw new BusinessRuleException(RuleId, $"There is no approval record {referenceNo}. Record the paper decision first, under Approval records.");
        if (found.Code != typeCode)
            throw new BusinessRuleException(RuleId, $"The approval record {referenceNo} is of the type {found.Code}, but this step needs the type {typeCode}. Use the right reference.");
        if (bodyCode is not null && found.BodyCode != bodyCode)
            throw new BusinessRuleException(RuleId, $"The approval record {referenceNo} is a decision of the {found.BodyName}, but this step needs one of another body ({bodyCode}). Use the right reference.");
        if (ApprovalReference.FindScopeProblem(found.DepartmentId, departmentId, found.DepartmentName) is { } problem)
            throw new BusinessRuleException(RuleId, problem);
        return found.Id;
    }

    private async Task<ApprovalRecord> NewRecordAsync(ApprovalRequest request, CancellationToken cancellationToken)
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

        return new ApprovalRecord
        {
            ReferenceNo = referenceNo,
            ApprovalTypeId = type.Id,
            ApprovingBodyId = body.Id,
            DepartmentId = request.DepartmentId,
            ApproverName = string.IsNullOrWhiteSpace(request.ApproverName) ? null : request.ApproverName.Trim(),
            DecisionDate = request.DecisionDate,
            Subject = request.Subject.Trim()
        };
    }

    private Task SaveWithScanAsync(FileUpload? scan, Func<UploadedDocument?, Task> save, CancellationToken cancellationToken) =>
        scan is null ? save(null) : documents.SaveWithAsync(scan, DocumentCategoryCodes.ApprovalScan, save, cancellationToken);

    /// <summary>Also checks that the user may do this with the record.</summary>
    private async Task<ApprovalRecord> FindAsync(int id, string permission, CancellationToken cancellationToken)
    {
        await access.RequireAsync(permission, cancellationToken);
        var record = await Detailed(records.Query().AsNoTracking()).SingleOrDefaultAsync(r => r.Id == id, cancellationToken)
            ?? throw new NotFoundException("This approval record does not exist. Search for it in the list.");
        await access.RequireForAsync(permission, record.DepartmentId, cancellationToken);
        return record;
    }

    private static IQueryable<ApprovalRecord> Detailed(IQueryable<ApprovalRecord> query) =>
        query.Include(r => r.ApprovalType).Include(r => r.ApprovingBody).Include(r => r.Department);

    private static ApprovalListItemDto ToListItem(ApprovalRecord record) => new(
        record.Id, record.ReferenceNo, record.ApprovalType.Name, record.ApprovingBody.Name, record.Department?.Name,
        record.DecisionDate, record.Subject, record.IsCurrent);

    private static BusinessRuleException InUse(string referenceNo) => new(RuleId,
        $"The reference number {referenceNo} is recorded already. Use that record, or correct it if it is wrong.");
}
