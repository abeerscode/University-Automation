using System.Globalization;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Administration;
using UA.Facade.DTO.Academics;
using UA.Facade.DTO.Administration;
using UA.Facade.Interface.Academics;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Rules.Academics;
using UA.Facade.Rules.Common;
using UA.Framework.Common;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Academics;

/// <summary>
/// FR-ACA-04. A line change also updates its table, so that an edit and an approval at the same moment are detected through
/// the table's RowVersion (ACA1, SR-12). Approved means fixed: only a Draft changes.
/// </summary>
internal sealed class EquivalenceService(
    IRepository<CurriculumEquivalence> tables, IDraftLineRepository<CourseEquivalence> lines, IRepository<CurriculumVersion> versions,
    IDraftLineRepository<CurriculumCourse> courses, IRepository<AuditEntry> auditEntries, IApprovalReferenceService approvalReferences,
    IAccessService access, ICurrentUser currentUser, AuditContext auditContext, IClock clock, IUnitOfWork unitOfWork) : IEquivalenceService
{
    private const string TableName = "aca.CurriculumEquivalence";
    private const string LineTableName = "aca.CourseEquivalence";

    public async Task<PagedResult<EquivalenceListItemDto>> SearchAsync(EquivalenceSearchRequest request, CancellationToken cancellationToken = default)
    {
        var scope = await access.RequireAsync(Permissions.CurriculumView, cancellationToken);
        var query = tables.Query().AsNoTracking()
            .Where(e => scope.IsUniversityWide || scope.DepartmentIds.Contains(e.OldCurriculumVersion.Program.DepartmentId));
        if (request.DepartmentId is { } departmentId)
            query = query.Where(e => e.OldCurriculumVersion.Program.DepartmentId == departmentId);
        if (Enum.TryParse<EquivalenceStatus>(request.Status, out var status))
            query = query.Where(e => e.Status == status);

        var total = await query.CountAsync(cancellationToken);
        var page = ListPaging.PageFor(request.PageNumber, total);
        var rows = await query.OrderBy(e => e.OldCurriculumVersion.Program.Department.Code)
            .ThenByDescending(e => e.NewCurriculumVersion.VersionNo).ThenByDescending(e => e.OldCurriculumVersion.VersionNo)
            .ThenByDescending(e => e.VersionNo)
            .Skip((page - 1) * ListPaging.PageSize).Take(ListPaging.PageSize)
            .Select(e => new
            {
                e.Id, e.OldCurriculumVersion.Program.DepartmentId, DepartmentCode = e.OldCurriculumVersion.Program.Department.Code,
                ProgramCode = e.OldCurriculumVersion.Program.Code,
                OldVersionNo = e.OldCurriculumVersion.VersionNo, NewVersionNo = e.NewCurriculumVersion.VersionNo, e.VersionNo, e.Status,
                ReferenceNo = e.ApprovalRecord == null ? null : e.ApprovalRecord.ReferenceNo
            })
            .ToListAsync(cancellationToken);
        var edit = await access.FindScopeAsync(Permissions.EquivalenceEdit, cancellationToken);
        return new PagedResult<EquivalenceListItemDto>(
            [.. rows.Select(e => new EquivalenceListItemDto(
                e.Id, e.DepartmentCode, e.ProgramCode, e.OldVersionNo, e.NewVersionNo, e.VersionNo, e.Status.ToString(), e.ReferenceNo,
                e.Status == EquivalenceStatus.Draft && edit.Covers(e.DepartmentId)))],
            page, ListPaging.PageSize, total);
    }

    public async Task<EquivalenceDto> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        var scope = await access.RequireAsync(Permissions.CurriculumView, cancellationToken);
        var header = await tables.Query().AsNoTracking().Where(e => e.Id == id)
            .Select(e => new
            {
                e.Id, e.OldCurriculumVersion.Program.DepartmentId, DepartmentCode = e.OldCurriculumVersion.Program.Department.Code,
                ProgramCode = e.OldCurriculumVersion.Program.Code, ProgramName = e.OldCurriculumVersion.Program.Name,
                e.OldCurriculumVersionId, e.NewCurriculumVersionId,
                OldVersionNo = e.OldCurriculumVersion.VersionNo, NewVersionNo = e.NewCurriculumVersion.VersionNo, e.VersionNo, e.Status,
                ReplacesTableNo = e.Supersedes == null ? (int?)null : e.Supersedes.VersionNo,
                ReferenceNo = e.ApprovalRecord == null ? null : e.ApprovalRecord.ReferenceNo,
                DecisionDate = e.ApprovalRecord == null ? (DateOnly?)null : e.ApprovalRecord.DecisionDate, e.ApprovedAt, e.RowVersion
            })
            .SingleOrDefaultAsync(cancellationToken) ?? throw NotFound();
        if (!Covers(scope, header.DepartmentId))
            throw new AccessDeniedException("This table belongs to a department outside your roles.");

        var oldCourses = await LoadCoursesAsync(header.OldCurriculumVersionId, cancellationToken);
        var newCourses = await LoadCoursesAsync(header.NewCurriculumVersionId, cancellationToken);
        var newById = newCourses.ToDictionary(c => c.Id);
        var decided = await lines.Query().AsNoTracking().Where(l => l.CurriculumEquivalenceId == id)
            .ToDictionaryAsync(l => l.OldCurriculumCourseId, l => l.NewCurriculumCourseId, cancellationToken);

        var isDraft = header.Status == EquivalenceStatus.Draft;
        var mayEdit = await access.MayAsync(Permissions.EquivalenceEdit, header.DepartmentId, cancellationToken);
        var mayApprove = await access.MayAsync(Permissions.EquivalenceApprove, header.DepartmentId, cancellationToken);
        var hasDraft = isDraft || await tables.Query().AnyAsync(e => e.OldCurriculumVersionId == header.OldCurriculumVersionId
            && e.NewCurriculumVersionId == header.NewCurriculumVersionId && e.Status == EquivalenceStatus.Draft, cancellationToken);
        return new EquivalenceDto(
            header.Id, header.DepartmentCode, header.ProgramCode, header.ProgramName, header.OldVersionNo, header.NewVersionNo,
            header.VersionNo, header.Status.ToString(), header.ReplacesTableNo, header.ReferenceNo, header.DecisionDate, header.ApprovedAt,
            [.. oldCourses.Select(c =>
            {
                var isDecided = decided.TryGetValue(c.Id, out var newId);
                var match = newId is null ? null : newById[newId.Value];
                return new EquivalenceLineDto(
                    c.Id, c.Code, c.Title, c.Credits, c.YearNo, c.SemesterNo, isDecided, match?.Id, match?.Code, match?.Title, match?.Credits);
            })],
            [.. newCourses.Select(c => new OptionDto(c.Id, $"{c.Code} {c.Title} ({c.Credits.ToString("0.#", CultureInfo.InvariantCulture)} credits)"))],
            isDraft ? EquivalenceRule.FindOpenProblem(oldCourses.Select(c => c.ToVersionCourse()), decided.Keys.ToHashSet()) : null,
            isDraft && mayEdit, isDraft && mayApprove, isDraft && (mayEdit || mayApprove),
            header.Status == EquivalenceStatus.Approved && mayEdit && !hasDraft, Convert.ToBase64String(header.RowVersion));
    }

    public async Task<IReadOnlyList<EquivalencePairDto>> GetPairsAsync(CancellationToken cancellationToken = default)
    {
        var scope = await access.RequireAsync(Permissions.EquivalenceEdit, cancellationToken);
        var rows = await versions.Query().AsNoTracking()
            .Where(v => v.Status == CurriculumStatus.Approved && (scope.IsUniversityWide || scope.DepartmentIds.Contains(v.Program.DepartmentId)))
            .OrderBy(v => v.Program.Code).ThenByDescending(v => v.VersionNo)
            .Select(v => new { v.Id, v.ProgramId, v.Program.Code, v.VersionNo, v.EffectiveFromYear }).ToListAsync(cancellationToken);
        var ids = rows.Select(v => v.Id).ToList();
        var drafts = await tables.Query().AsNoTracking()
            .Where(e => e.Status == EquivalenceStatus.Draft && ids.Contains(e.OldCurriculumVersionId))
            .Select(e => new { e.OldCurriculumVersionId, e.NewCurriculumVersionId }).ToListAsync(cancellationToken);
        return
        [
            .. from newer in rows
               from older in rows
               where EquivalenceRule.FindPairProblem(older.ProgramId, older.EffectiveFromYear, true, newer.ProgramId, newer.EffectiveFromYear, true) is null
                   && !drafts.Any(d => d.OldCurriculumVersionId == older.Id && d.NewCurriculumVersionId == newer.Id)
               select new EquivalencePairDto(older.Id, newer.Id, $"{newer.Code}: version {older.VersionNo} to version {newer.VersionNo}")
        ];
    }

    public async Task<int> CreateAsync(CreateEquivalenceRequest request, CancellationToken cancellationToken = default)
    {
        var oldVersion = await FindVersionAsync(request.OldVersionId, cancellationToken);
        var newVersion = await FindVersionAsync(request.NewVersionId, cancellationToken);
        await access.RequireForAsync(Permissions.EquivalenceEdit, oldVersion.Program.DepartmentId, cancellationToken);
        CheckPair(oldVersion, newVersion);

        var earlier = await tables.Query().AsNoTracking()
            .Where(e => e.OldCurriculumVersionId == oldVersion.Id && e.NewCurriculumVersionId == newVersion.Id).ToListAsync(cancellationToken);
        if (earlier.Any(e => e.Status == EquivalenceStatus.Draft))
            throw Refuse("These two versions have a draft already. Open that draft from the list and change it.");
        var current = earlier.SingleOrDefault(e => e.Status == EquivalenceStatus.Approved);

        var table = new CurriculumEquivalence
        {
            OldCurriculumVersionId = oldVersion.Id, NewCurriculumVersionId = newVersion.Id,
            VersionNo = earlier.Select(e => e.VersionNo).DefaultIfEmpty().Max() + 1, SupersedesId = current?.Id
        };
        if (current is not null)
        {
            var copied = await lines.Query().AsNoTracking().Where(l => l.CurriculumEquivalenceId == current.Id).ToListAsync(cancellationToken);
            foreach (var line in copied)
                table.Lines.Add(NewLine(table, line.OldCurriculumCourseId, line.NewCurriculumCourseId));
        }
        else
        {
            var oldCourses = await LoadCoursesAsync(oldVersion.Id, cancellationToken);
            var newCourses = await LoadCoursesAsync(newVersion.Id, cancellationToken);
            foreach (var (oldId, newId) in EquivalenceRule.Propose(oldCourses.Select(c => c.ToVersionCourse()), newCourses.Select(c => c.ToVersionCourse())))
                table.Lines.Add(NewLine(table, oldId, newId));
        }
        await tables.AddAsync(table, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return table.Id;

        static CourseEquivalence NewLine(CurriculumEquivalence table, int oldId, int? newId) =>
            new() { CurriculumEquivalence = table, OldCurriculumCourseId = oldId, NewCurriculumCourseId = newId };
    }

    public async Task SaveAsync(SaveEquivalenceRequest request, CancellationToken cancellationToken = default)
    {
        var table = await LoadDraftAsync(request.Id, request.RowVersion, Permissions.EquivalenceEdit, cancellationToken);
        var oldIds = (await LoadCoursesAsync(table.OldCurriculumVersionId, cancellationToken)).Select(c => c.Id).ToHashSet();
        var newIds = (await LoadCoursesAsync(table.NewCurriculumVersionId, cancellationToken)).Select(c => c.Id).ToHashSet();
        if (request.Choices.Any(c => !oldIds.Contains(c.OldLineId) || (c.NewLineId is { } newId && !newIds.Contains(newId)))
            || request.Choices.DistinctBy(c => c.OldLineId).Count() != request.Choices.Count)
            throw Refuse("A chosen course does not belong to these curriculum versions. Open the page again and choose from the lists.");

        tables.Update(table); // before the lines are loaded, so that only changed lines count as changed
        var existing = await lines.Query().Where(l => l.CurriculumEquivalenceId == table.Id).ToListAsync(cancellationToken);
        foreach (var line in existing.Where(l => request.Choices.All(c => c.OldLineId != l.OldCurriculumCourseId)))
            lines.Remove(line);
        foreach (var choice in request.Choices)
        {
            if (existing.SingleOrDefault(l => l.OldCurriculumCourseId == choice.OldLineId) is { } line)
                line.NewCurriculumCourseId = choice.NewLineId;
            else
                await lines.AddAsync(new CourseEquivalence
                {
                    CurriculumEquivalenceId = table.Id, OldCurriculumCourseId = choice.OldLineId, NewCurriculumCourseId = choice.NewLineId
                }, cancellationToken);
        }
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task ApproveAsync(ApproveEquivalenceRequest request, CancellationToken cancellationToken = default)
    {
        var table = await LoadDraftAsync(request.Id, request.RowVersion, Permissions.EquivalenceApprove, cancellationToken);
        var oldVersion = await FindVersionAsync(table.OldCurriculumVersionId, cancellationToken);
        CheckPair(oldVersion, await FindVersionAsync(table.NewCurriculumVersionId, cancellationToken));
        var tableLines = await lines.Query().AsNoTracking().Where(l => l.CurriculumEquivalenceId == table.Id).ToListAsync(cancellationToken);
        await CheckAuthorsAsync(table, tableLines, cancellationToken);
        var oldCourses = await LoadCoursesAsync(table.OldCurriculumVersionId, cancellationToken);
        if (EquivalenceRule.FindOpenProblem(oldCourses.Select(c => c.ToVersionCourse()), tableLines.Select(l => l.OldCurriculumCourseId).ToHashSet()) is { } open)
            throw Refuse(open);

        var approvalId = await approvalReferences.RequireAsync(
            request.ReferenceNo, ApprovalTypeCodes.Equivalence, oldVersion.Program.DepartmentId,
            ApprovingBodyCodes.DepartmentChairman, cancellationToken);
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            // Loaded again, because the action may be repeated; the RowVersion proves that it is still the table checked above.
            var draft = await LoadDraftAsync(request.Id, request.RowVersion, Permissions.EquivalenceApprove, cancellationToken);
            var current = await tables.Query().SingleOrDefaultAsync(e => e.OldCurriculumVersionId == draft.OldCurriculumVersionId
                && e.NewCurriculumVersionId == draft.NewCurriculumVersionId && e.Status == EquivalenceStatus.Approved, cancellationToken);
            if (current?.Id != draft.SupersedesId)
                throw new ConcurrencyException();
            if (current is not null)
            {
                current.Status = EquivalenceStatus.Superseded;
                await unitOfWork.SaveChangesAsync(cancellationToken); // only one table of a pair may be approved
            }
            draft.Status = EquivalenceStatus.Approved;
            draft.ApprovalRecordId = approvalId;
            draft.ApprovedBy = currentUser.UserId;
            draft.ApprovedAt = clock.Now;
        }, cancellationToken);
    }

    public async Task WithdrawAsync(WithdrawEquivalenceRequest request, CancellationToken cancellationToken = default)
    {
        var table = await LoadAsync(request.Id, cancellationToken);
        var departmentId = (await FindVersionAsync(table.OldCurriculumVersionId, cancellationToken)).Program.DepartmentId;
        await access.RequireAnyForAsync([Permissions.EquivalenceEdit, Permissions.EquivalenceApprove], departmentId, cancellationToken);
        CheckDraft(table, request.RowVersion);
        var reason = request.Reason.Trim();
        if (reason.Length is 0 or > 500)
            throw Refuse("The reason must have 1 to 500 characters. Write why the draft is given up.");
        table.Status = EquivalenceStatus.Withdrawn;
        auditContext.Summary = reason;
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    /// <summary>BR-43: nobody approves a table they wrote, or a line of it; the audit log keeps the authors of lines changed or removed since.</summary>
    private async Task CheckAuthorsAsync(CurriculumEquivalence table, List<CourseEquivalence> tableLines, CancellationToken cancellationToken)
    {
        var key = table.Id.ToString(CultureInfo.InvariantCulture);
        var audited = await auditEntries.Query().AsNoTracking()
            .Where(e => (e.EntityName == TableName && e.EntityKey == key)
                || (e.EntityName == LineTableName
                    && e.Changes.Any(c => c.FieldName == nameof(CourseEquivalence.CurriculumEquivalenceId) && c.NewValue == key)))
            .Select(e => e.UserAccountId).Distinct().ToListAsync(cancellationToken);
        var authors = tableLines.SelectMany(l => new[] { l.CreatedBy, l.UpdatedBy })
            .Concat(audited).Append(table.CreatedBy).Append(table.UpdatedBy).Distinct();
        foreach (var author in authors)
            if (SeparationOfDuties.FindApprovalProblem(currentUser.UserId, author) is { } problem)
                throw new BusinessRuleException(SeparationOfDuties.RuleId, problem);
    }

    /// <summary>Without the curriculum versions, so that marking the table as changed does not mark them too.</summary>
    private async Task<CurriculumEquivalence> LoadAsync(int id, CancellationToken cancellationToken) =>
        await tables.Query().SingleOrDefaultAsync(e => e.Id == id, cancellationToken) ?? throw NotFound();

    private async Task<CurriculumEquivalence> LoadDraftAsync(int id, string rowVersion, string permission, CancellationToken cancellationToken)
    {
        var table = await LoadAsync(id, cancellationToken);
        var version = await FindVersionAsync(table.OldCurriculumVersionId, cancellationToken);
        await access.RequireForAsync(permission, version.Program.DepartmentId, cancellationToken);
        CheckDraft(table, rowVersion);
        return table;
    }

    private static void CheckDraft(CurriculumEquivalence table, string rowVersion)
    {
        if (Convert.ToBase64String(table.RowVersion) != rowVersion)
            throw new ConcurrencyException();
        if (table.Status != EquivalenceStatus.Draft)
            throw Refuse($"This table is {table.Status}, and only a draft changes. Start a correction of the approved table instead.");
    }

    private static void CheckPair(CurriculumVersion oldVersion, CurriculumVersion newVersion)
    {
        if (EquivalenceRule.FindPairProblem(
                oldVersion.ProgramId, oldVersion.EffectiveFromYear, oldVersion.Status == CurriculumStatus.Approved,
                newVersion.ProgramId, newVersion.EffectiveFromYear, newVersion.Status == CurriculumStatus.Approved) is { } problem)
            throw Refuse(problem);
    }

    private async Task<CurriculumVersion> FindVersionAsync(int id, CancellationToken cancellationToken) =>
        await versions.Query().AsNoTracking().Include(v => v.Program).SingleOrDefaultAsync(v => v.Id == id, cancellationToken)
        ?? throw new NotFoundException("This curriculum version does not exist. Choose the versions from the list.");

    private async Task<List<CourseRow>> LoadCoursesAsync(int versionId, CancellationToken cancellationToken) =>
        await courses.Query().AsNoTracking().Where(c => c.CurriculumVersionId == versionId)
            .OrderBy(c => c.YearNo).ThenBy(c => c.SemesterNo).ThenBy(c => c.Course.Code)
            .Select(c => new CourseRow(c.Id, c.CourseId, c.Course.Code, c.Title, c.Credits, c.YearNo, c.SemesterNo)).ToListAsync(cancellationToken);

    private static bool Covers(AccessScopeDto scope, int departmentId) => scope.IsUniversityWide || scope.DepartmentIds.Contains(departmentId);

    private static BusinessRuleException Refuse(string message) => new(EquivalenceRule.RuleId, message);

    private static NotFoundException NotFound() => new("This equivalence table does not exist. Choose one from the list.");

    private sealed record CourseRow(int Id, int CourseId, string Code, string Title, decimal Credits, int YearNo, int SemesterNo)
    {
        public VersionCourse ToVersionCourse() => new(Id, CourseId, Code);
    }
}
