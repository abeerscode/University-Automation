using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Administration;
using UA.Entities.Examinations;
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

namespace UA.Facade.Implementation.Academics;

/// <summary>
/// FR-ACA-02. A line change also updates its curriculum version, so that an edit and an approval at the same moment are
/// detected through the version's RowVersion (ACA1, SR-12). Approved means fixed: only a Draft changes.
/// </summary>
internal sealed partial class CurriculumService(
    IRepository<CurriculumVersion> versions, IDraftLineRepository<CurriculumCourse> lines,
    IDraftLineRepository<CoursePrerequisite> prerequisites, IRepository<Course> courses, IRepository<Program> programs,
    IRepository<MarkScheme> markSchemes, IRepository<Batch> batches, IRepository<AuditEntry> auditEntries,
    OutcomeLines outcomeLines, IConfigurationParameterService parameters,
    IApprovalReferenceService approvalReferences, IAccessService access, ICurrentUser currentUser, IUnitOfWork unitOfWork)
    : ICurriculumService
{
    private const string RuleId = "FR-ACA-02";
    private const decimal MaxCredits = 999.9m;
    private const string VersionTable = "aca.CurriculumVersion";
    private const string LineTable = "aca.CurriculumCourse";

    public async Task<PagedResult<CurriculumListItemDto>> SearchAsync(CurriculumSearchRequest request, CancellationToken cancellationToken = default)
    {
        var scope = await access.RequireAsync(Permissions.CurriculumView, cancellationToken);
        var query = versions.Query().AsNoTracking()
            .Where(v => scope.IsUniversityWide || scope.DepartmentIds.Contains(v.Program.DepartmentId));
        if (request.DepartmentId is { } departmentId)
            query = query.Where(v => v.Program.DepartmentId == departmentId);
        if (Enum.TryParse<CurriculumStatus>(request.Status, out var status))
            query = query.Where(v => v.Status == status);

        var total = await query.CountAsync(cancellationToken);
        var page = ListPaging.PageFor(request.PageNumber, total);
        var rows = await query.OrderBy(v => v.Program.Department.Code).ThenByDescending(v => v.VersionNo)
            .Skip((page - 1) * ListPaging.PageSize).Take(ListPaging.PageSize)
            .Select(v => new
            {
                v.Id, DepartmentCode = v.Program.Department.Code, ProgramCode = v.Program.Code, v.VersionNo, v.EffectiveFromYear,
                v.Status, ReferenceNo = v.ApprovalRecord == null ? null : v.ApprovalRecord.ReferenceNo,
                Credits = v.Courses.Sum(c => c.Credits)
            })
            .ToListAsync(cancellationToken);
        return new PagedResult<CurriculumListItemDto>(
            [.. rows.Select(v => new CurriculumListItemDto(
                v.Id, v.DepartmentCode, v.ProgramCode, v.VersionNo, v.EffectiveFromYear, v.Status.ToString(), v.ReferenceNo, v.Credits))],
            page, ListPaging.PageSize, total);
    }

    public async Task<CurriculumVersionDto> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        var scope = await access.RequireAsync(Permissions.CurriculumView, cancellationToken);
        var header = await versions.Query().AsNoTracking().Where(v => v.Id == id)
            .Select(v => new
            {
                v.Id, v.ProgramId, ProgramCode = v.Program.Code, ProgramName = v.Program.Name, v.Program.DepartmentId,
                DepartmentCode = v.Program.Department.Code, v.VersionNo, v.EffectiveFromYear, v.Status, v.ApprovalRecordId,
                ReferenceNo = v.ApprovalRecord == null ? null : v.ApprovalRecord.ReferenceNo,
                DecisionDate = v.ApprovalRecord == null ? (DateOnly?)null : v.ApprovalRecord.DecisionDate,
                SupersedesVersionNo = v.Supersedes == null ? (int?)null : v.Supersedes.VersionNo,
                v.WithdrawalReason, v.RowVersion
            })
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("This curriculum version does not exist. Choose one from the list.");
        if (!Covers(scope, header.DepartmentId))
            throw new AccessDeniedException("This curriculum belongs to a department outside your roles.");

        var courseLines = await LoadLinesAsync(id, cancellationToken);
        var lineIds = courseLines.Select(l => l.Id).ToList();
        var links = await prerequisites.Query().AsNoTracking().Where(p => lineIds.Contains(p.CurriculumCourseId))
            .Select(p => new { p.CurriculumCourseId, p.RequiredCurriculumCourseId }).ToListAsync(cancellationToken);
        var codes = courseLines.ToDictionary(l => l.Id, l => l.Code);
        var courseDtos = courseLines.Select(l => new CurriculumCourseDto(
                l.Id, l.Code, l.Title, l.Credits, l.CourseType.ToString(), l.DurationSemesters, l.MarkSchemeId, l.MarkSchemeName, l.YearNo,
                l.SemesterNo,
                [.. links.Where(p => p.CurriculumCourseId == l.Id)
                    .Select(p => new CurriculumPrerequisiteDto(p.RequiredCurriculumCourseId, codes[p.RequiredCurriculumCourseId]))
                    .OrderBy(p => p.CourseCode, StringComparer.OrdinalIgnoreCase)],
                [.. courseLines.Where(r => CurriculumPlacement.IsEarlier(r.YearNo, r.SemesterNo, r.DurationSemesters, l.YearNo, l.SemesterNo))
                    .OrderBy(r => CurriculumPlacement.Index(r.YearNo, r.SemesterNo)).ThenBy(r => r.Code, StringComparer.OrdinalIgnoreCase)
                    .Select(r => r.Id)]))
            .ToList();
        var perSemester = CurriculumCredits.PerSemester(courseLines.Select(l => l.ToCreditLine()));
        var semesters = perSemester.Select(s => new CurriculumSemesterDto(s.YearNo, s.SemesterNo, s.Credits,
            [.. courseDtos.Where(c => c.YearNo == s.YearNo && c.SemesterNo == s.SemesterNo).OrderBy(c => c.CourseCode, StringComparer.OrdinalIgnoreCase)]))
            .ToList();

        var isDraft = header.Status == CurriculumStatus.Draft;
        IReadOnlyList<string> creditProblems = isDraft
            ? await FindCreditProblemsAsync(courseLines, header.DepartmentId, header.EffectiveFromYear, cancellationToken)
            : [];
        IReadOnlyList<string> otherProblems = isDraft ? FindOtherProblems(courseLines) : [];
        var mayEdit = await access.MayAsync(Permissions.CurriculumEdit, header.DepartmentId, cancellationToken);
        var mayApprove = await access.MayAsync(Permissions.CurriculumApprove, header.DepartmentId, cancellationToken);
        var batchYears = await batches.Query().Where(b => b.CurriculumVersionId == id).OrderBy(b => b.AdmissionYear)
            .Select(b => (int)b.AdmissionYear).ToListAsync(cancellationToken);
        var canWithdraw = header.Status switch
        {
            CurriculumStatus.Draft => mayApprove || mayEdit,
            CurriculumStatus.Approved => mayApprove
                && CurriculumVersioning.FindWithdrawalProblem(batchYears.Count > 0) is null,
            _ => false
        };

        return new CurriculumVersionDto(
            header.Id, header.ProgramId, header.ProgramCode, header.ProgramName, header.DepartmentId, header.DepartmentCode,
            header.VersionNo, header.EffectiveFromYear, header.Status.ToString(), header.ApprovalRecordId, header.ReferenceNo,
            header.DecisionDate, header.SupersedesVersionNo, header.WithdrawalReason, semesters, perSemester.Sum(s => s.Credits),
            creditProblems, otherProblems, isDraft && mayEdit, isDraft && mayApprove, canWithdraw, batchYears,
            Convert.ToBase64String(header.RowVersion));
    }

    public async Task<CurriculumCreateOptionsDto> GetCreateOptionsAsync(CancellationToken cancellationToken = default)
    {
        var scope = await access.RequireAsync(Permissions.CurriculumEdit, cancellationToken);
        var programRows = await programs.Query().AsNoTracking()
            .Where(p => p.IsActive && (scope.IsUniversityWide || scope.DepartmentIds.Contains(p.DepartmentId)))
            .OrderBy(p => p.Code).Select(p => new { p.Id, p.Code, p.Name }).ToListAsync(cancellationToken);
        var programIds = programRows.Select(p => p.Id).ToList();
        var sources = await versions.Query().AsNoTracking().Where(v => programIds.Contains(v.ProgramId))
            .OrderBy(v => v.Program.Code).ThenByDescending(v => v.VersionNo)
            .Select(v => new { v.Id, v.ProgramId, v.Program.Code, v.VersionNo, v.Status, v.EffectiveFromYear }).ToListAsync(cancellationToken);
        return new CurriculumCreateOptionsDto(
            [.. programRows.Select(p => new OptionDto(p.Id, $"{p.Code}: {p.Name}"))],
            [.. sources.Select(v => new CopySourceDto(v.Id, v.ProgramId, $"{v.Code} version {v.VersionNo} ({v.Status}, from {v.EffectiveFromYear})"))]);
    }

    public async Task<int> CreateAsync(CreateCurriculumRequest request, CancellationToken cancellationToken = default)
    {
        var program = await programs.Query().AsNoTracking().SingleOrDefaultAsync(p => p.Id == request.ProgramId && p.IsActive, cancellationToken)
            ?? throw new NotFoundException("This program does not exist or is no longer active. Choose one from the list.");
        await access.RequireForAsync(Permissions.CurriculumEdit, program.DepartmentId, cancellationToken);
        CheckYear(request.EffectiveFromYear);

        var versionNo = (await versions.Query().Where(v => v.ProgramId == program.Id).MaxAsync(v => (int?)v.VersionNo, cancellationToken) ?? 0) + 1;
        var version = new CurriculumVersion { ProgramId = program.Id, VersionNo = versionNo, EffectiveFromYear = request.EffectiveFromYear };
        if (request.CopyFromVersionId is { } sourceId)
            await CopyAsync(version, sourceId, cancellationToken);

        await versions.AddAsync(version, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return version.Id;
    }

    public async Task ChangeYearAsync(ChangeCurriculumYearRequest request, CancellationToken cancellationToken = default)
    {
        var version = await LoadDraftForEditAsync(request.VersionId, request.RowVersion, cancellationToken);
        CheckYear(request.EffectiveFromYear);
        version.EffectiveFromYear = request.EffectiveFromYear;
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<MarkSchemeOptionDto>> GetMarkSchemesAsync(int versionId, CancellationToken cancellationToken = default)
    {
        var departmentId = await versions.Query().AsNoTracking().Where(v => v.Id == versionId).Select(v => (int?)v.Program.DepartmentId)
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("This curriculum version does not exist. Choose one from the list.");
        await access.RequireForAsync(Permissions.CurriculumEdit, departmentId, cancellationToken);
        var rows = await markSchemes.Query().AsNoTracking().Where(m => m.DepartmentId == departmentId && m.IsActive)
            .OrderBy(m => m.CourseType).ThenBy(m => m.Name).Select(m => new { m.Id, m.Name, m.CourseType }).ToListAsync(cancellationToken);
        return [.. rows.Select(m => new MarkSchemeOptionDto(m.Id, m.Name, m.CourseType.ToString()))];
    }

    public async Task SaveCourseAsync(SaveCurriculumCourseRequest request, CancellationToken cancellationToken = default)
    {
        var version = await LoadDraftForEditAsync(request.VersionId, request.RowVersion, cancellationToken);
        var departmentId = version.Program.DepartmentId;
        var code = NormalizeCode(request.CourseCode);
        var title = request.Title.Trim();
        if (code.Length is 0 or > 20)
            throw new BusinessRuleException(RuleId, "The course code must have 1 to 20 characters. Enter it as the curriculum prints it, for example CSE 1101.");
        if (title.Length is 0 or > 200)
            throw new BusinessRuleException(RuleId, "The course title must have 1 to 200 characters. Enter it as the curriculum prints it.");
        if (request.Credits is <= 0 or > MaxCredits || decimal.Round(request.Credits, 1) != request.Credits)
            throw new BusinessRuleException(CurriculumCredits.RuleId, "The credits must be more than 0, with at most one decimal place, for example 3 or 1.5. Enter the credits of the course.");

        var scheme = await markSchemes.Query().AsNoTracking()
            .SingleOrDefaultAsync(m => m.Id == request.MarkSchemeId && m.DepartmentId == departmentId, cancellationToken)
            ?? throw new BusinessRuleException("BR-07", "This mark scheme is not one of the department's. Choose one from the list.");
        CurriculumCourse? line = null;
        if (request.LineId is { } lineId)
            line = await lines.Query().SingleOrDefaultAsync(c => c.Id == lineId && c.CurriculumVersionId == version.Id, cancellationToken)
                ?? throw new NotFoundException("This course is not in the curriculum version. Open the version again.");
        if (!scheme.IsActive && line?.MarkSchemeId != scheme.Id)
            throw new BusinessRuleException("BR-07", $"The mark scheme \"{scheme.Name}\" is switched off for new curricula. Choose another one.");
        if (CurriculumPlacement.FindProblem(request.YearNo, request.SemesterNo, request.DurationSemesters, scheme.CourseType == CourseType.ProjectThesis) is { } placement)
            throw new BusinessRuleException("BR-07", placement);

        var course = await courses.Query().SingleOrDefaultAsync(c => c.DepartmentId == departmentId && c.Code == code, cancellationToken);
        if (course is not null && await lines.Query().AnyAsync(
                c => c.CurriculumVersionId == version.Id && c.CourseId == course.Id && c.Id != request.LineId, cancellationToken))
            throw new BusinessRuleException(RuleId, $"{code} is in this curriculum already. Change that course instead, or use another code.");
        if (line is not null)
            await CheckPrerequisitePlacementAsync(line, request, cancellationToken);
        if (course is null)
        {
            course = new Course { DepartmentId = departmentId, Code = code };
            await courses.AddAsync(course, cancellationToken);
        }
        if (line is null)
        {
            line = new CurriculumCourse { CurriculumVersionId = version.Id };
            await lines.AddAsync(line, cancellationToken);
        }

        line.Course = course;
        line.CourseId = course.Id;
        line.Title = title;
        line.Credits = request.Credits;
        line.YearNo = (byte)request.YearNo;
        line.SemesterNo = (byte)request.SemesterNo;
        line.DurationSemesters = (byte)request.DurationSemesters;
        line.MarkSchemeId = scheme.Id;
        line.CourseType = scheme.CourseType;
        versions.Update(version);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveCourseAsync(RemoveCurriculumCourseRequest request, CancellationToken cancellationToken = default)
    {
        var version = await LoadDraftForEditAsync(request.VersionId, request.RowVersion, cancellationToken);
        var line = await lines.Query().SingleOrDefaultAsync(c => c.Id == request.LineId && c.CurriculumVersionId == version.Id, cancellationToken)
            ?? throw new NotFoundException("This course is not in the curriculum version. Open the version again.");
        var related = await prerequisites.Query()
            .Where(p => p.CurriculumCourseId == line.Id || p.RequiredCurriculumCourseId == line.Id).ToListAsync(cancellationToken);
        foreach (var link in related)
            prerequisites.Remove(link);
        await outcomeLines.RemoveOfCourseAsync(line.Id, cancellationToken);
        lines.Remove(line);
        versions.Update(version);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task SetPrerequisitesAsync(SetPrerequisitesRequest request, CancellationToken cancellationToken = default)
    {
        var version = await LoadDraftForEditAsync(request.VersionId, request.RowVersion, cancellationToken);
        var courseLines = await LoadLinesAsync(version.Id, cancellationToken);
        var line = courseLines.SingleOrDefault(l => l.Id == request.LineId)
            ?? throw new NotFoundException("This course is not in the curriculum version. Open the version again.");
        var wanted = request.RequiredLineIds.Distinct().ToList();
        foreach (var requiredId in wanted)
        {
            var required = courseLines.SingleOrDefault(l => l.Id == requiredId)
                ?? throw new BusinessRuleException("BR-08", "A chosen prerequisite is not a course of this curriculum. Open the page again and choose from the list.");
            if (!CurriculumPlacement.IsEarlier(required.YearNo, required.SemesterNo, required.DurationSemesters, line.YearNo, line.SemesterNo))
                throw new BusinessRuleException("BR-08",
                    $"{required.Code} is not finished before {line.Code} starts. A prerequisite must be a course of an earlier semester.");
        }

        var existing = await prerequisites.Query().Where(p => p.CurriculumCourseId == line.Id).ToListAsync(cancellationToken);
        foreach (var link in existing.Where(p => !wanted.Contains(p.RequiredCurriculumCourseId)))
            prerequisites.Remove(link);
        foreach (var requiredId in wanted.Where(w => existing.All(p => p.RequiredCurriculumCourseId != w)))
            await prerequisites.AddAsync(new CoursePrerequisite { CurriculumCourseId = line.Id, RequiredCurriculumCourseId = requiredId }, cancellationToken);
        versions.Update(version);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task ApproveAsync(ApproveCurriculumRequest request, CancellationToken cancellationToken = default)
    {
        var version = await LoadAsync(request.VersionId, cancellationToken);
        var departmentId = version.Program.DepartmentId;
        await access.RequireForAsync(Permissions.CurriculumApprove, departmentId, cancellationToken);
        CheckRowVersion(version, request.RowVersion);
        RequireDraft(version);

        var courseLines = await LoadLinesAsync(version.Id, cancellationToken);
        await CheckAuthorsAsync(version, courseLines, cancellationToken);
        var creditProblems = await FindCreditProblemsAsync(courseLines, departmentId, version.EffectiveFromYear, cancellationToken);
        if (creditProblems.Count > 0)
            throw new BusinessRuleException(CurriculumCredits.RuleId, string.Join(" ", creditProblems));
        if (FindOtherProblems(courseLines) is [var other, ..])
            throw new BusinessRuleException("BR-07", other);

        var approved = await versions.Query().AsNoTracking()
            .Where(v => v.ProgramId == version.ProgramId && v.Status == CurriculumStatus.Approved)
            .Select(v => new ApprovedCurriculum(v.Id, v.VersionNo, v.EffectiveFromYear)).ToListAsync(cancellationToken);
        var batchYears = await batches.Query().Where(b => b.ProgramId == version.ProgramId).Select(b => (int)b.AdmissionYear).ToListAsync(cancellationToken);
        if (CurriculumVersioning.FindApprovalProblem(version.EffectiveFromYear, approved, batchYears) is { } versioning)
            throw new BusinessRuleException(CurriculumVersioning.RuleId, versioning);

        version.ApprovalRecordId = await approvalReferences.RequireAsync(
            request.ReferenceNo, ApprovalTypeCodes.Curriculum, departmentId, ApprovingBodyCodes.AcademicCouncil, cancellationToken);
        version.SupersedesId = CurriculumVersioning.Supersedes(approved);
        version.Status = CurriculumStatus.Approved;
        programs.Update(version.Program); // so that a batch made at the same moment conflicts (SR-12, FR-ACA-06)
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task WithdrawAsync(WithdrawCurriculumRequest request, CancellationToken cancellationToken = default)
    {
        var version = await LoadAsync(request.VersionId, cancellationToken);
        var departmentId = version.Program.DepartmentId;
        switch (version.Status)
        {
            case CurriculumStatus.Draft:
                await access.RequireAnyForAsync([Permissions.CurriculumEdit, Permissions.CurriculumApprove], departmentId, cancellationToken);
                break;
            case CurriculumStatus.Approved:
                await access.RequireForAsync(Permissions.CurriculumApprove, departmentId, cancellationToken);
                if (CurriculumVersioning.FindWithdrawalProblem(await batches.Query().AnyAsync(b => b.CurriculumVersionId == version.Id, cancellationToken)) is { } withdrawal)
                    throw new BusinessRuleException(CurriculumVersioning.RuleId, withdrawal);
                break;
            default:
                throw new BusinessRuleException(RuleId, "This version is withdrawn already. Nothing more can change it.");
        }
        CheckRowVersion(version, request.RowVersion);

        var reason = request.Reason.Trim();
        if (reason.Length is 0 or > 500)
            throw new BusinessRuleException(RuleId, "The reason must have 1 to 500 characters. Write why the version is withdrawn.");
        version.Status = CurriculumStatus.Withdrawn;
        version.WithdrawalReason = reason;
        programs.Update(version.Program); // as for the approval
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<CurriculumVersion> LoadAsync(int id, CancellationToken cancellationToken) =>
        await versions.Query().Include(v => v.Program).SingleOrDefaultAsync(v => v.Id == id, cancellationToken)
        ?? throw new NotFoundException("This curriculum version does not exist. Choose one from the list.");

    private async Task<CurriculumVersion> LoadDraftForEditAsync(int id, string rowVersion, CancellationToken cancellationToken)
    {
        var version = await LoadAsync(id, cancellationToken);
        await access.RequireForAsync(Permissions.CurriculumEdit, version.Program.DepartmentId, cancellationToken);
        CheckRowVersion(version, rowVersion);
        RequireDraft(version);
        return version;
    }

    private static void CheckRowVersion(CurriculumVersion version, string rowVersion)
    {
        if (Convert.ToBase64String(version.RowVersion) != rowVersion)
            throw new ConcurrencyException();
    }

    private static void RequireDraft(CurriculumVersion version)
    {
        if (version.Status != CurriculumStatus.Draft)
            throw new BusinessRuleException("BR-05",
                $"Version {version.VersionNo} is {version.Status}, and only a draft changes. Start a new version as a copy of this one.");
    }

    private static void CheckYear(short year)
    {
        if (year is < 2000 or > 2100)
            throw new BusinessRuleException(RuleId, "The first admission year must be between 2000 and 2100. Enter the year of the first batch that follows this curriculum.");
    }

    private async Task CopyAsync(CurriculumVersion version, int sourceId, CancellationToken cancellationToken)
    {
        if (!await versions.Query().AnyAsync(v => v.Id == sourceId && v.ProgramId == version.ProgramId, cancellationToken))
            throw new BusinessRuleException(RuleId, "The version to start from is not a version of this program. Choose one of the program's versions.");
        var sourceLines = await lines.Query().AsNoTracking().Where(c => c.CurriculumVersionId == sourceId).ToListAsync(cancellationToken);
        var sourceIds = sourceLines.Select(l => l.Id).ToList();
        var sourceLinks = await prerequisites.Query().AsNoTracking().Where(p => sourceIds.Contains(p.CurriculumCourseId)).ToListAsync(cancellationToken);
        var copies = sourceLines.ToDictionary(l => l.Id, l => new CurriculumCourse
        {
            CurriculumVersion = version, CourseId = l.CourseId, YearNo = l.YearNo, SemesterNo = l.SemesterNo,
            DurationSemesters = l.DurationSemesters, Title = l.Title, Credits = l.Credits, CourseType = l.CourseType, MarkSchemeId = l.MarkSchemeId
        });
        foreach (var copy in copies.Values)
            version.Courses.Add(copy);
        foreach (var link in sourceLinks)
            copies[link.CurriculumCourseId].Prerequisites.Add(new CoursePrerequisite
            {
                CurriculumCourse = copies[link.CurriculumCourseId], RequiredCurriculumCourse = copies[link.RequiredCurriculumCourseId]
            });
        await outcomeLines.CopyAsync(sourceId, version, copies, cancellationToken);
    }

    /// <summary>A line keeps a prerequisite only while the required course is finished before it starts (BR-08).</summary>
    private async Task CheckPrerequisitePlacementAsync(CurriculumCourse line, SaveCurriculumCourseRequest request, CancellationToken cancellationToken)
    {
        var courseLines = await LoadLinesAsync(line.CurriculumVersionId, cancellationToken);
        var byId = courseLines.ToDictionary(l => l.Id);
        var links = await prerequisites.Query().AsNoTracking()
            .Where(p => p.CurriculumCourseId == line.Id || p.RequiredCurriculumCourseId == line.Id)
            .Select(p => new { p.CurriculumCourseId, p.RequiredCurriculumCourseId }).ToListAsync(cancellationToken);
        foreach (var link in links)
        {
            var fits = link.CurriculumCourseId == line.Id
                ? CurriculumPlacement.IsEarlier(byId[link.RequiredCurriculumCourseId].YearNo, byId[link.RequiredCurriculumCourseId].SemesterNo,
                    byId[link.RequiredCurriculumCourseId].DurationSemesters, request.YearNo, request.SemesterNo)
                : CurriculumPlacement.IsEarlier(request.YearNo, request.SemesterNo, request.DurationSemesters,
                    byId[link.CurriculumCourseId].YearNo, byId[link.CurriculumCourseId].SemesterNo);
            if (!fits)
            {
                var other = byId[link.CurriculumCourseId == line.Id ? link.RequiredCurriculumCourseId : link.CurriculumCourseId].Code;
                throw new BusinessRuleException("BR-08",
                    $"In that semester {byId[line.Id].Code} and its prerequisite link with {other} would no longer follow each other. Change the prerequisites first.");
            }
        }
    }

    /// <summary>BR-43: nobody approves a curriculum they wrote, or a line, an objective or an outcome of it.</summary>
    private async Task CheckAuthorsAsync(CurriculumVersion version, List<LineRow> courseLines, CancellationToken cancellationToken)
    {
        var lineIds = courseLines.Select(l => l.Id).ToList();
        var linkAuthors = await prerequisites.Query().AsNoTracking().Where(p => lineIds.Contains(p.CurriculumCourseId))
            .Select(p => p.CreatedBy).ToListAsync(cancellationToken);
        // The audit log keeps every earlier author of the version and of its lines, also of lines removed since. Each audit
        // entry of a line logs its CurriculumVersionId. Prerequisite links are not audited; their present authors count.
        var key = version.Id.ToString(CultureInfo.InvariantCulture);
        var audited = await auditEntries.Query().AsNoTracking()
            .Where(e => (e.EntityName == VersionTable && e.EntityKey == key)
                || (e.EntityName == LineTable && e.Changes.Any(c => c.FieldName == nameof(CurriculumCourse.CurriculumVersionId) && c.NewValue == key)))
            .Select(e => e.UserAccountId).Distinct().ToListAsync(cancellationToken);
        var authors = courseLines.SelectMany(l => new[] { l.CreatedBy, l.UpdatedBy })
            .Concat(linkAuthors).Concat(audited).Concat(await outcomeLines.FindAuthorsAsync(version.Id, lineIds, cancellationToken)).Append(version.CreatedBy).Append(version.UpdatedBy).Distinct();
        foreach (var author in authors)
            if (SeparationOfDuties.FindApprovalProblem(currentUser.UserId, author) is { } problem)
                throw new BusinessRuleException(SeparationOfDuties.RuleId, problem);
    }

    private async Task<IReadOnlyList<string>> FindCreditProblemsAsync(
        List<LineRow> courseLines, int departmentId, short effectiveFromYear, CancellationToken cancellationToken)
    {
        // The limits that apply to the first batch of the version (SR-03).
        var date = new DateOnly(effectiveFromYear, 1, 1);
        return CurriculumCredits.FindProblems(
            courseLines.Select(l => l.ToCreditLine()),
            await parameters.GetDecimalAsync(ParameterCodes.SemesterCreditsMin, departmentId, date, cancellationToken),
            await parameters.GetDecimalAsync(ParameterCodes.SemesterCreditsMax, departmentId, date, cancellationToken),
            await parameters.GetDecimalAsync(ParameterCodes.ProgramCreditsMin, departmentId, date, cancellationToken));
    }

    private static IReadOnlyList<string> FindOtherProblems(List<LineRow> courseLines) =>
        courseLines.Where(l => !l.MarkSchemeIsActive).Select(l => l.Code).ToList() is { Count: > 0 } codes
            ? [$"{string.Join(", ", codes)} use a mark scheme that is switched off. Choose an active mark scheme for them."]
            : [];

    private async Task<List<LineRow>> LoadLinesAsync(int versionId, CancellationToken cancellationToken) =>
        await lines.Query().AsNoTracking().Where(c => c.CurriculumVersionId == versionId)
            .Select(c => new LineRow(
                c.Id, c.Course.Code, c.Title, c.Credits, c.CourseType, c.DurationSemesters, c.MarkSchemeId, c.MarkScheme.Name,
                c.MarkScheme.IsActive, c.YearNo, c.SemesterNo, c.CreatedBy, c.UpdatedBy))
            .ToListAsync(cancellationToken);

    private static bool Covers(AccessScopeDto scope, int departmentId) => scope.IsUniversityWide || scope.DepartmentIds.Contains(departmentId);

    /// <summary>Course codes are compared with single spaces, as "CSE 1101".</summary>
    private static string NormalizeCode(string code) => Spaces().Replace(code.Trim(), " ");

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    private sealed record LineRow(
        int Id, string Code, string Title, decimal Credits, CourseType CourseType, int DurationSemesters, int MarkSchemeId,
        string MarkSchemeName, bool MarkSchemeIsActive, int YearNo, int SemesterNo, int? CreatedBy, int? UpdatedBy)
    {
        public CreditLine ToCreditLine() => new(YearNo, SemesterNo, DurationSemesters, Credits);
    }
}
