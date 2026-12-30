using System.Globalization;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Administration;
using UA.Entities.Examinations;
using UA.Entities.Examinations.Enums;
using UA.Facade.DTO.Examinations;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Interface.Examinations;
using UA.Facade.Rules.Examinations;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Examinations;

internal sealed class MarkSchemeService(
    IRepository<MarkScheme> schemes, IRepository<MarkSchemeVersion> versions, IRepository<Offering> offerings,
    IRepository<UserAccount> accounts, IReferenceDataService reference, IApprovalReferenceService approvals, IAccessService access,
    AuditContext auditContext, IClock clock, IUnitOfWork unitOfWork) : IMarkSchemeService
{
    public async Task<IReadOnlyList<MarkSchemeListItemDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        var scope = await access.RequireAsync(Permissions.MarkSchemeManage, cancellationToken);
        var rows = await schemes.Query().AsNoTracking().AsSplitQuery()
            .Include(s => s.Department).Include(s => s.Versions).ThenInclude(v => v.Components)
            .Where(s => s.Department.IsActive && (scope.IsUniversityWide || scope.DepartmentIds.Contains(s.DepartmentId)))
            .ToListAsync(cancellationToken);
        return [.. rows.OrderBy(s => s.Department.Name).ThenBy(s => s.CourseType).ThenBy(s => s.Name).Select(s => new MarkSchemeListItemDto(
            s.Id, s.Department.Name, s.CourseType.ToString(), s.Name, s.IsActive, ToParts(InForce(s)),
            s.Versions.SingleOrDefault(v => v.IsCurrent && v.EffectiveFrom > clock.Today) is { } upcoming ? ToParts(upcoming) : null))];
    }

    public async Task<MarkSchemeDetailsDto> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        var scheme = await schemes.Query().AsNoTracking().AsSplitQuery()
            .Include(s => s.Department).Include(s => s.Versions).ThenInclude(v => v.Components)
            .Include(s => s.Versions).ThenInclude(v => v.ApprovalRecord)
            .SingleOrDefaultAsync(s => s.Id == id, cancellationToken) ?? throw NotFound();
        await access.RequireForAsync(Permissions.MarkSchemeManage, scheme.DepartmentId, cancellationToken);

        var authorIds = scheme.Versions.Select(v => v.CreatedBy).Distinct().ToList();
        var authors = await accounts.Query().Where(a => authorIds.Contains(a.Id))
            .Select(a => new { a.Id, a.DisplayName }).ToDictionaryAsync(a => a.Id, a => a.DisplayName, cancellationToken);
        var allowed = MarkSchemeRule.PartsOf(scheme.CourseType);
        var inForce = InForce(scheme);
        return new MarkSchemeDetailsDto(
            scheme.Id, scheme.Department.Name, scheme.CourseType.ToString(), scheme.Name, scheme.IsActive, Convert.ToBase64String(scheme.RowVersion),
            [.. allowed.Select(p => p.ToString())], allowed.Count > 1, MarkSchemeVersioning.StartOfChange(clock.Today),
            [.. scheme.Versions.OrderByDescending(v => v.VersionNo).Select(v => new MarkSchemeVersionDto(
                v.VersionNo, v.EffectiveFrom,
                !v.IsCurrent ? "Replaced" : v.EffectiveFrom > clock.Today ? "Upcoming" : v == inForce ? "In force" : "Past",
                ToParts(v), v.CreatedBy is { } author ? authors.GetValueOrDefault(author, "Unknown") : "System", v.CreatedAt, v.Reason,
                v.ApprovalRecord?.ReferenceNo))]);
    }

    public async Task<IReadOnlyList<MarkSchemeDepartmentDto>> GetDepartmentsAsync(CancellationToken cancellationToken = default)
    {
        var scope = await access.RequireAsync(Permissions.MarkSchemeManage, cancellationToken);
        return [.. (await reference.GetDepartmentsAsync(cancellationToken))
            .Where(d => scope.IsUniversityWide || scope.DepartmentIds.Contains(d.Id)).Select(d => new MarkSchemeDepartmentDto(d.Id, d.Name))];
    }

    public IReadOnlyDictionary<string, IReadOnlyList<string>> GetCourseTypes() => Enum.GetValues<CourseType>().ToDictionary(
        type => type.ToString(), type => (IReadOnlyList<string>)[.. MarkSchemeRule.PartsOf(type).Select(p => p.ToString())]);

    public async Task<int> AddAsync(AddMarkSchemeRequest request, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.MarkSchemeManage, request.DepartmentId, cancellationToken);
        if ((await reference.GetDepartmentsAsync(cancellationToken)).All(d => d.Id != request.DepartmentId))
            throw new NotFoundException("This department does not exist or is not active. Open the list again.");
        var type = Find<CourseType>(request.CourseType) ?? throw Refuse("This course type does not exist. Choose one from the list.");
        var parts = CheckParts(type, request.Parts);
        var name = await CheckNameAsync(request.DepartmentId, null, request.Name, cancellationToken);

        var scheme = new MarkScheme { DepartmentId = request.DepartmentId, CourseType = type, Name = name };
        scheme.Versions.Add(NewVersion(1, MarkSchemeVersioning.StartOfNewScheme(clock.Today), type, parts,
            await FindApprovalAsync(request.ReferenceNo, request.DepartmentId, cancellationToken), request.Reason));
        await schemes.AddAsync(scheme, cancellationToken);
        auditContext.Summary = $"{name}: {Show(parts)}";
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return scheme.Id;
    }

    public async Task<DateOnly> ChangeAsync(ChangeMarkSchemeRequest request, CancellationToken cancellationToken = default)
    {
        var start = MarkSchemeVersioning.StartOfChange(clock.Today);
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var scheme = await schemes.Query().AsSplitQuery().Include(s => s.Versions).ThenInclude(v => v.Components)
                .SingleOrDefaultAsync(s => s.Id == request.Id, cancellationToken) ?? throw NotFound();
            await access.RequireForAsync(Permissions.MarkSchemeManage, scheme.DepartmentId, cancellationToken);
            var last = scheme.Versions.MaxBy(v => v.VersionNo)!;
            if (last.VersionNo != request.LastVersionNo)
                throw new ConcurrencyException();
            var parts = CheckParts(scheme.CourseType, request.Parts);
            var before = last.Components.Select(c => new SchemePart(c.ComponentType, c.MaxMarks)).ToList();
            if (MarkSchemeRule.AreSame(before, parts))
                throw Refuse(last.EffectiveFrom > clock.Today
                    ? "These marks are planned already. Nothing needs to be done."
                    : "These are the present marks. Change at least two parts, or go back.");
            var approvalRecordId = await FindApprovalAsync(request.ReferenceNo, scheme.DepartmentId, cancellationToken);
            auditContext.Summary = string.Create(CultureInfo.InvariantCulture,
                $"{scheme.Name}: {Show(before)} changed to {Show(parts)}, from {start:d MMM yyyy}");

            var replaced = last.EffectiveFrom == start ? last : null;
            if (replaced is not null)
            {
                replaced.IsCurrent = false;
                await unitOfWork.SaveChangesAsync(cancellationToken); // only one version may start on a day
            }

            var version = NewVersion(last.VersionNo + 1, start, scheme.CourseType, parts, approvalRecordId, request.Reason);
            version.MarkSchemeId = scheme.Id;
            version.SupersedesId = replaced?.Id;
            await versions.AddAsync(version, cancellationToken);

            // No version starts later than this one, so it is in force on the first day of every semester that has not started.
            var semesterNo = start.Month == 1 ? 1 : 2;
            foreach (var offering in await offerings.Query()
                         .Where(o => o.CurriculumCourse.MarkSchemeId == scheme.Id && (o.AcademicTerm.CalendarYear > start.Year
                             || (o.AcademicTerm.CalendarYear == start.Year && o.AcademicTerm.SemesterNo >= semesterNo)))
                         .ToListAsync(cancellationToken))
                offering.MarkSchemeVersion = version;
        }, cancellationToken);
        return start;
    }

    public async Task SaveAsync(SaveMarkSchemeRequest request, CancellationToken cancellationToken = default)
    {
        var scheme = await schemes.Query().SingleOrDefaultAsync(s => s.Id == request.Id, cancellationToken) ?? throw NotFound();
        await access.RequireForAsync(Permissions.MarkSchemeManage, scheme.DepartmentId, cancellationToken);
        if (Convert.ToBase64String(scheme.RowVersion) != request.RowVersion)
            throw new ConcurrencyException();
        scheme.Name = await CheckNameAsync(scheme.DepartmentId, scheme.Id, request.Name, cancellationToken);
        scheme.IsActive = request.IsActive;
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private MarkSchemeVersion InForce(MarkScheme scheme)
    {
        var id = MarkSchemeVersioning.InForce(scheme.Versions.Select(v => new SchemeVersion(v.Id, v.EffectiveFrom, v.IsCurrent)), clock.Today)!.Id;
        return scheme.Versions.Single(v => v.Id == id);
    }

    private async Task<string> CheckNameAsync(int departmentId, int? schemeId, string text, CancellationToken cancellationToken)
    {
        var name = text.Trim();
        if (name.Length is 0 or > 100)
            throw Refuse("The name must have 1 to 100 characters. Enter a name that says which courses use the scheme.");
        if (await schemes.Query().AnyAsync(s => s.DepartmentId == departmentId && s.Id != schemeId && s.Name == name, cancellationToken))
            throw Refuse($"The department already has a mark scheme \"{name}\". Change that one, or enter another name.");
        return name;
    }

    private static List<SchemePart> CheckParts(CourseType courseType, IReadOnlyList<MarkSchemePartDto> parts)
    {
        var result = parts.Select(p => new SchemePart(
            Find<MarkComponentType>(p.Type) ?? throw Refuse("This part does not exist. Open the form again."), p.MaxMarks)).ToList();
        return MarkSchemeRule.FindProblem(courseType, result) is { } problem ? throw Refuse(problem) : result;
    }

    /// <summary>Section 13 names no body for a mark scheme, so the reference is for a decision that there is (BR-41).</summary>
    private async Task<int?> FindApprovalAsync(string? referenceNo, int departmentId, CancellationToken cancellationToken) =>
        string.IsNullOrWhiteSpace(referenceNo) ? null
            : await approvals.RequireAsync(referenceNo, ApprovalTypeCodes.ParameterChange, departmentId, cancellationToken: cancellationToken);

    private static MarkSchemeVersion NewVersion(
        int versionNo, DateOnly start, CourseType courseType, List<SchemePart> parts, int? approvalRecordId, string? reason)
    {
        if (reason?.Trim().Length > 500)
            throw Refuse("The reason is too long. Use at most 500 characters.");
        var version = new MarkSchemeVersion
        {
            VersionNo = versionNo, EffectiveFrom = start, ApprovalRecordId = approvalRecordId,
            Reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim()
        };
        var order = MarkSchemeRule.PartsOf(courseType).ToList();
        foreach (var part in parts.OrderBy(p => order.IndexOf(p.Type)))
            version.Components.Add(new MarkSchemeComponent
            {
                ComponentType = part.Type, MaxMarks = part.MaxMarks, SortOrder = (byte)(version.Components.Count + 1)
            });
        return version;
    }

    private static List<MarkSchemePartDto> ToParts(MarkSchemeVersion version) =>
        [.. version.Components.OrderBy(c => c.SortOrder).Select(c => new MarkSchemePartDto(c.ComponentType.ToString(), c.MaxMarks))];

    private static string Show(IEnumerable<SchemePart> parts) =>
        string.Join(", ", parts.Select(p => string.Create(CultureInfo.InvariantCulture, $"{p.Type} {p.MaxMarks:0.00}")));

    private static T? Find<T>(string text)
        where T : struct, Enum => Enum.TryParse<T>(text, out var value) && Enum.IsDefined(value) ? value : null;

    private static NotFoundException NotFound() => new("This mark scheme does not exist. Choose one from the list.");

    private static BusinessRuleException Refuse(string message) => new(MarkSchemeRule.RuleId, message);
}
