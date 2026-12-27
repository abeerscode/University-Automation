using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Facade.DTO.Academics;
using UA.Facade.Interface.Academics;
using UA.Facade.Interface.Administration;
using UA.Facade.Rules.Academics;
using UA.Framework.Exceptions;
using UA.Framework.Security;

namespace UA.Facade.Implementation.Academics;

/// <summary>
/// FR-ACA-03. Every change also updates the curriculum version, so that two windows, or an edit and an approval at the same
/// moment, are detected through its RowVersion (ACA1, SR-12).
/// </summary>
/// <remarks>
/// TODO FR-EXM-28: once an attainment is computed with the outcomes of a version, they no longer change (ACA1, "Tables: outcomes").
/// </remarks>
internal sealed class OutcomeService(
    IRepository<CurriculumVersion> versions, IRepository<CurriculumCourse> lines, IDraftLineRepository<ProgramObjective> objectives,
    IDraftLineRepository<ProgramOutcome> programOutcomes, IDraftLineRepository<CourseOutcome> courseOutcomes,
    IDraftLineRepository<CourseOutcomeMap> maps, IAccessService access, AuditContext auditContext, IUnitOfWork unitOfWork) : IOutcomeService
{
    private const int MaxTitle = 200;
    private const int MaxDescription = 1000;
    private const int MaxReason = 500;

    public async Task<VersionOutcomesDto> GetAsync(int versionId, CancellationToken cancellationToken = default)
    {
        var version = await LoadHeaderAsync(versionId, cancellationToken);
        var objectiveRows = await objectives.Query().AsNoTracking().Where(o => o.CurriculumVersionId == versionId).OrderBy(o => o.ObjectiveNo)
            .Select(o => new OutcomeLineDto(o.Id, o.ObjectiveNo, null, o.Description, o.IsActive)).ToListAsync(cancellationToken);
        var outcomeRows = await LoadProgramOutcomesAsync(versionId, cancellationToken);

        var courseRows = await lines.Query().AsNoTracking().Where(c => c.CurriculumVersionId == versionId)
            .OrderBy(c => c.YearNo).ThenBy(c => c.SemesterNo).ThenBy(c => c.Course.Code)
            .Select(c => new { c.Id, c.Course.Code, c.Title, c.YearNo, c.SemesterNo }).ToListAsync(cancellationToken);
        var lineIds = courseRows.Select(c => c.Id).ToList();
        var courseOutcomeRows = await courseOutcomes.Query().AsNoTracking().Where(o => lineIds.Contains(o.CurriculumCourseId) && o.IsActive)
            .Select(o => new { o.Id, o.CurriculumCourseId }).ToListAsync(cancellationToken);
        var courseOutcomeIds = courseOutcomeRows.Select(o => o.Id).ToList();
        var activeIds = outcomeRows.Where(o => o.IsActive).Select(o => o.Id).ToList();
        var mapped = (await maps.Query().AsNoTracking()
            .Where(m => m.IsActive && courseOutcomeIds.Contains(m.CourseOutcomeId) && activeIds.Contains(m.ProgramOutcomeId))
            .Select(m => m.CourseOutcomeId).Distinct().ToListAsync(cancellationToken)).ToHashSet();
        var perCourse = courseOutcomeRows.ToLookup(o => o.CurriculumCourseId, o => o.Id);

        return new VersionOutcomesDto(version, objectiveRows, outcomeRows,
            [.. courseRows.Select(c => new CourseOutcomeCountDto(
                c.Id, c.Code, c.Title, c.YearNo, c.SemesterNo, perCourse[c.Id].Count(), perCourse[c.Id].Count(id => !mapped.Contains(id))))],
            OutcomeRule.NextNumber(objectiveRows.Select(o => o.Number)), OutcomeRule.NextNumber(outcomeRows.Select(o => o.Number)));
    }

    public async Task<CourseOutcomesDto> GetCourseAsync(int versionId, int lineId, CancellationToken cancellationToken = default)
    {
        var version = await LoadHeaderAsync(versionId, cancellationToken);
        var course = await lines.Query().AsNoTracking().Where(c => c.Id == lineId && c.CurriculumVersionId == versionId)
            .Select(c => new { c.Course.Code, c.Title, c.YearNo, c.SemesterNo }).SingleOrDefaultAsync(cancellationToken)
            ?? throw CourseNotFound();
        var active = (await LoadProgramOutcomesAsync(versionId, cancellationToken)).Where(o => o.IsActive).ToList();
        var activeIds = active.Select(o => o.Id).ToList();
        var rows = await courseOutcomes.Query().AsNoTracking().Where(o => o.CurriculumCourseId == lineId).OrderBy(o => o.OutcomeNo)
            .Select(o => new { o.Id, o.OutcomeNo, o.Description, o.IsActive }).ToListAsync(cancellationToken);
        var rowIds = rows.Select(o => o.Id).ToList();
        var strengths = await maps.Query().AsNoTracking()
            .Where(m => m.IsActive && rowIds.Contains(m.CourseOutcomeId) && activeIds.Contains(m.ProgramOutcomeId))
            .Select(m => new { m.CourseOutcomeId, m.ProgramOutcomeId, m.Strength }).ToListAsync(cancellationToken);

        return new CourseOutcomesDto(version, lineId, course.Code, course.Title, course.YearNo, course.SemesterNo, active,
            [.. rows.Select(o => new CourseOutcomeDto(o.Id, o.OutcomeNo, o.Description, o.IsActive,
                strengths.Where(m => m.CourseOutcomeId == o.Id).ToDictionary(m => m.ProgramOutcomeId, m => (int)m.Strength)))],
            OutcomeRule.NextNumber(rows.Select(o => (int)o.OutcomeNo)));
    }

    public async Task SaveObjectiveAsync(SaveObjectiveRequest request, CancellationToken cancellationToken = default)
    {
        var version = await LoadForEditAsync(request.VersionId, request.RowVersion, cancellationToken);
        var description = Required(request.Description, "objective");
        var all = await objectives.Query().Where(o => o.CurriculumVersionId == version.Id).ToListAsync(cancellationToken);
        CheckNumber("PEO", request.Number, all.Where(o => o.Id != request.Id).Select(o => (int)o.ObjectiveNo));

        var objective = request.Id is null
            ? new ProgramObjective { CurriculumVersionId = version.Id }
            : all.SingleOrDefault(o => o.Id == request.Id) ?? throw LineNotFound();
        objective.ObjectiveNo = (byte)request.Number;
        objective.Description = description;
        if (request.Id is null)
            await objectives.AddAsync(objective, cancellationToken);
        await SaveAsync(version, cancellationToken);
    }

    public async Task SaveProgramOutcomeAsync(SaveProgramOutcomeRequest request, CancellationToken cancellationToken = default)
    {
        var version = await LoadForEditAsync(request.VersionId, request.RowVersion, cancellationToken);
        var title = request.Title.Trim();
        if (title.Length is 0 or > MaxTitle)
            throw new BusinessRuleException(OutcomeRule.RuleId, $"The title of a program outcome must have 1 to {MaxTitle} characters. Enter a short name, for example Engineering knowledge.");
        var description = request.Description?.Trim();
        if (description?.Length > MaxDescription)
            throw new BusinessRuleException(OutcomeRule.RuleId, $"The description is too long. Use at most {MaxDescription} characters.");
        var all = await programOutcomes.Query().Where(o => o.CurriculumVersionId == version.Id).ToListAsync(cancellationToken);
        CheckNumber("PO", request.Number, all.Where(o => o.Id != request.Id).Select(o => (int)o.OutcomeNo));

        var outcome = request.Id is null
            ? new ProgramOutcome { CurriculumVersionId = version.Id }
            : all.SingleOrDefault(o => o.Id == request.Id) ?? throw LineNotFound();
        outcome.OutcomeNo = (byte)request.Number;
        outcome.Title = title;
        outcome.Description = string.IsNullOrEmpty(description) ? null : description;
        if (request.Id is null)
            await programOutcomes.AddAsync(outcome, cancellationToken);
        await SaveAsync(version, cancellationToken);
    }

    public async Task SaveCourseOutcomeAsync(SaveCourseOutcomeRequest request, CancellationToken cancellationToken = default)
    {
        var version = await LoadForEditAsync(request.VersionId, request.RowVersion, cancellationToken);
        if (!await lines.Query().AnyAsync(c => c.Id == request.LineId && c.CurriculumVersionId == version.Id, cancellationToken))
            throw CourseNotFound();
        var description = Required(request.Description, "course outcome");
        var all = await courseOutcomes.Query().Where(o => o.CurriculumCourseId == request.LineId).ToListAsync(cancellationToken);
        CheckNumber("CO", request.Number, all.Where(o => o.Id != request.Id).Select(o => (int)o.OutcomeNo));

        var activeIds = await programOutcomes.Query().Where(o => o.CurriculumVersionId == version.Id && o.IsActive).Select(o => o.Id).ToListAsync(cancellationToken);
        foreach (var mapping in request.Mappings)
        {
            if (!activeIds.Contains(mapping.ProgramOutcomeId))
                throw new BusinessRuleException(OutcomeRule.RuleId, "A chosen program outcome is not an active one of this curriculum version. Open the page again and choose from the list.");
            if (OutcomeRule.FindStrengthProblem(mapping.Strength) is { } strength)
                throw new BusinessRuleException(OutcomeRule.RuleId, strength);
        }
        if (request.Mappings.DistinctBy(m => m.ProgramOutcomeId).Count() != request.Mappings.Count)
            throw new BusinessRuleException(OutcomeRule.RuleId, "A program outcome is chosen twice. Open the page again and choose one strength for each.");

        var outcome = request.Id is null
            ? new CourseOutcome { CurriculumCourseId = request.LineId }
            : all.SingleOrDefault(o => o.Id == request.Id) ?? throw LineNotFound();
        outcome.OutcomeNo = (byte)request.Number;
        outcome.Description = description;
        if (request.Id is null)
            await courseOutcomes.AddAsync(outcome, cancellationToken);
        await SetMappingsAsync(version, outcome, activeIds, request, cancellationToken);
        await SaveAsync(version, cancellationToken);
    }

    public async Task RemoveAsync(OutcomeLineRequest request, CancellationToken cancellationToken = default)
    {
        var version = await LoadForEditAsync(request.VersionId, request.RowVersion, cancellationToken);
        var forGood = OutcomeRule.IsRemovedForGood(version.Status);
        if (!forGood)
        {
            var reason = request.Reason?.Trim() ?? "";
            if (reason.Length is 0 or > MaxReason)
                throw new BusinessRuleException(OutcomeRule.RuleId, $"The reason must have 1 to {MaxReason} characters. Write why it is switched off.");
            auditContext.Summary = reason;
        }
        switch (request.Kind)
        {
            case OutcomeKind.Objective:
                var objective = await FindObjectiveAsync(version.Id, request.Id, cancellationToken);
                if (forGood)
                    objectives.Remove(objective);
                else
                    objective.IsActive = false;
                break;
            case OutcomeKind.ProgramOutcome:
                var programOutcome = await FindProgramOutcomeAsync(version.Id, request.Id, cancellationToken);
                if (forGood)
                {
                    await RemoveMapsAsync(maps.Query().Where(m => m.ProgramOutcomeId == programOutcome.Id), cancellationToken);
                    programOutcomes.Remove(programOutcome);
                }
                else
                {
                    programOutcome.IsActive = false; // its mappings stay, and count again when it is switched on
                }
                break;
            case OutcomeKind.CourseOutcome:
                var courseOutcome = await FindCourseOutcomeAsync(version.Id, request.Id, cancellationToken);
                if (forGood)
                {
                    await RemoveMapsAsync(maps.Query().Where(m => m.CourseOutcomeId == courseOutcome.Id), cancellationToken);
                    courseOutcomes.Remove(courseOutcome);
                }
                else
                {
                    courseOutcome.IsActive = false;
                }
                break;
            default:
                throw LineNotFound();
        }
        await SaveAsync(version, cancellationToken);
    }

    public async Task RestoreAsync(OutcomeLineRequest request, CancellationToken cancellationToken = default)
    {
        var version = await LoadForEditAsync(request.VersionId, request.RowVersion, cancellationToken);
        switch (request.Kind)
        {
            case OutcomeKind.Objective:
                (await FindObjectiveAsync(version.Id, request.Id, cancellationToken)).IsActive = true;
                break;
            case OutcomeKind.ProgramOutcome:
                (await FindProgramOutcomeAsync(version.Id, request.Id, cancellationToken)).IsActive = true;
                break;
            case OutcomeKind.CourseOutcome:
                (await FindCourseOutcomeAsync(version.Id, request.Id, cancellationToken)).IsActive = true;
                break;
            default:
                throw LineNotFound();
        }
        await SaveAsync(version, cancellationToken);
    }

    /// <summary>Makes the mappings to the active program outcomes those of the request. Mappings to others are left alone.</summary>
    private async Task SetMappingsAsync(
        CurriculumVersion version, CourseOutcome outcome, List<int> activeIds, SaveCourseOutcomeRequest request, CancellationToken cancellationToken)
    {
        var existing = request.Id is null
            ? []
            : await maps.Query().Where(m => m.CourseOutcomeId == outcome.Id && activeIds.Contains(m.ProgramOutcomeId)).ToListAsync(cancellationToken);
        foreach (var map in existing.Where(m => request.Mappings.All(w => w.ProgramOutcomeId != m.ProgramOutcomeId)))
        {
            if (OutcomeRule.IsRemovedForGood(version.Status))
                maps.Remove(map);
            else
                map.IsActive = false;
        }
        foreach (var wanted in request.Mappings)
        {
            var map = existing.SingleOrDefault(m => m.ProgramOutcomeId == wanted.ProgramOutcomeId);
            if (map is null)
            {
                map = new CourseOutcomeMap { CourseOutcome = outcome, CourseOutcomeId = outcome.Id, ProgramOutcomeId = wanted.ProgramOutcomeId };
                await maps.AddAsync(map, cancellationToken);
            }
            map.Strength = (byte)wanted.Strength;
            map.IsActive = true;
        }
    }

    private async Task RemoveMapsAsync(IQueryable<CourseOutcomeMap> query, CancellationToken cancellationToken)
    {
        foreach (var map in await query.ToListAsync(cancellationToken))
            maps.Remove(map);
    }

    private async Task<ProgramObjective> FindObjectiveAsync(int versionId, int id, CancellationToken cancellationToken) =>
        await objectives.Query().SingleOrDefaultAsync(o => o.Id == id && o.CurriculumVersionId == versionId, cancellationToken) ?? throw LineNotFound();

    private async Task<ProgramOutcome> FindProgramOutcomeAsync(int versionId, int id, CancellationToken cancellationToken) =>
        await programOutcomes.Query().SingleOrDefaultAsync(o => o.Id == id && o.CurriculumVersionId == versionId, cancellationToken) ?? throw LineNotFound();

    private async Task<CourseOutcome> FindCourseOutcomeAsync(int versionId, int id, CancellationToken cancellationToken) =>
        await courseOutcomes.Query().SingleOrDefaultAsync(o => o.Id == id && o.CurriculumCourse.CurriculumVersionId == versionId, cancellationToken)
        ?? throw LineNotFound();

    private async Task<List<OutcomeLineDto>> LoadProgramOutcomesAsync(int versionId, CancellationToken cancellationToken) =>
        await programOutcomes.Query().AsNoTracking().Where(o => o.CurriculumVersionId == versionId).OrderBy(o => o.OutcomeNo)
            .Select(o => new OutcomeLineDto(o.Id, o.OutcomeNo, o.Title, o.Description, o.IsActive)).ToListAsync(cancellationToken);

    private async Task<OutcomeVersionDto> LoadHeaderAsync(int versionId, CancellationToken cancellationToken)
    {
        var row = await versions.Query().AsNoTracking().Where(v => v.Id == versionId)
            .Select(v => new
            {
                v.Id, v.Program.DepartmentId, ProgramCode = v.Program.Code, ProgramName = v.Program.Name,
                DepartmentCode = v.Program.Department.Code, v.VersionNo, v.Status, v.RowVersion
            })
            .SingleOrDefaultAsync(cancellationToken) ?? throw VersionNotFound();
        await access.RequireForAsync(Permissions.CurriculumView, row.DepartmentId, cancellationToken);
        var canEdit = OutcomeRule.FindVersionProblem(row.Status) is null
            && await access.MayAsync(Permissions.CurriculumEdit, row.DepartmentId, cancellationToken);
        return new OutcomeVersionDto(row.Id, row.ProgramCode, row.ProgramName, row.DepartmentCode, row.VersionNo, row.Status.ToString(),
            canEdit, OutcomeRule.IsRemovedForGood(row.Status), Convert.ToBase64String(row.RowVersion));
    }

    private async Task<CurriculumVersion> LoadForEditAsync(int versionId, string rowVersion, CancellationToken cancellationToken)
    {
        var version = await versions.Query().Include(v => v.Program).SingleOrDefaultAsync(v => v.Id == versionId, cancellationToken)
            ?? throw VersionNotFound();
        await access.RequireForAsync(Permissions.CurriculumEdit, version.Program.DepartmentId, cancellationToken);
        if (Convert.ToBase64String(version.RowVersion) != rowVersion)
            throw new ConcurrencyException();
        if (OutcomeRule.FindVersionProblem(version.Status) is { } problem)
            throw new BusinessRuleException(OutcomeRule.RuleId, problem);
        return version;
    }

    private async Task SaveAsync(CurriculumVersion version, CancellationToken cancellationToken)
    {
        versions.Update(version);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static void CheckNumber(string prefix, int number, IEnumerable<int> usedNumbers)
    {
        if (OutcomeRule.FindNumberProblem(prefix, number, usedNumbers) is { } problem)
            throw new BusinessRuleException(OutcomeRule.RuleId, problem);
    }

    private static string Required(string text, string what)
    {
        var trimmed = text.Trim();
        return trimmed.Length is 0 or > MaxDescription
            ? throw new BusinessRuleException(OutcomeRule.RuleId, $"The text of the {what} must have 1 to {MaxDescription} characters. Enter it as the curriculum prints it.")
            : trimmed;
    }

    private static NotFoundException VersionNotFound() => new("This curriculum version does not exist. Choose one from the list.");

    private static NotFoundException CourseNotFound() => new("This course is not in the curriculum version. Open the version again.");

    private static NotFoundException LineNotFound() => new("This objective or outcome is not in the curriculum version. Open the version again.");
}
