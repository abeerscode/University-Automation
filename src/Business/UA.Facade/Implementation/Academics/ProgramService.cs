using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Facade.DTO.Academics;
using UA.Facade.DTO.Administration;
using UA.Facade.Interface.Academics;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Rules.Academics;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;

namespace UA.Facade.Implementation.Academics;

/// <summary>
/// FR-ACA-01. Code, name and ID code live in the department, which the student IDs depend on, so they are shown only;
/// seats, sections, credits and thresholds are configuration parameters per department, changed on their own page.
/// </summary>
internal sealed class ProgramService(
    IRepository<Department> departments, IRepository<Program> programs, IConfigurationParameterService parameters,
    IAccessService access, IUnitOfWork unitOfWork) : IProgramService
{
    public async Task<IReadOnlyList<DepartmentProgramDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        var scope = await access.RequireAsync(Permissions.CurriculumView, cancellationToken);
        var manageScope = await FindManageScopeAsync(cancellationToken);
        var rows = await departments.Query().AsNoTracking()
            .Where(d => d.IsActive && (scope.IsUniversityWide || scope.DepartmentIds.Contains(d.Id)))
            .OrderBy(d => d.Code).ToListAsync(cancellationToken);
        var active = await ActivePrograms(rows.Select(d => d.Id).ToList(), cancellationToken);

        var result = new List<DepartmentProgramDto>(rows.Count);
        foreach (var department in rows)
            result.Add(await DescribeAsync(department, active.GetValueOrDefault(department.Id), Covers(manageScope, department.Id), cancellationToken));
        return result;
    }

    public async Task<DepartmentProgramDto> GetAsync(int departmentId, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.ProgramManage, departmentId, cancellationToken);
        var department = await departments.Query().AsNoTracking().SingleOrDefaultAsync(d => d.Id == departmentId && d.IsActive, cancellationToken)
            ?? throw new NotFoundException("This department does not exist. Choose one from the list.");
        var active = await ActivePrograms([departmentId], cancellationToken);
        return await DescribeAsync(department, active.GetValueOrDefault(departmentId), canManage: true, cancellationToken);
    }

    public async Task SaveAsync(SaveProgramRequest request, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.ProgramManage, request.DepartmentId, cancellationToken);
        if (!await departments.Query().AnyAsync(d => d.Id == request.DepartmentId && d.IsActive, cancellationToken))
            throw new NotFoundException("This department does not exist. Choose one from the list.");

        var code = request.Code.Trim();
        var name = request.Name.Trim();
        if (code.Length is 0 or > 20)
            throw new BusinessRuleException("FR-ACA-01", "The program code must have 1 to 20 characters. Enter a short code, for example BSC-CSE.");
        if (name.Length is 0 or > 200)
            throw new BusinessRuleException("FR-ACA-01", "The program name must have 1 to 200 characters. Enter it as it is printed on documents.");
        var others = programs.Query().Where(p => p.Id != request.ProgramId);
        if (await others.AnyAsync(p => p.Code == code, cancellationToken))
            throw new BusinessRuleException("FR-ACA-01", $"Another program already has the code {code}. Choose a code no program has used.");
        if (await others.AnyAsync(p => p.Name == name, cancellationToken))
            throw new BusinessRuleException("FR-ACA-01", $"Another program is already called \"{name}\". Write the name as it is printed on this department's documents.");

        if (request.ProgramId is not { } programId)
        {
            if (await programs.Query().AnyAsync(p => p.DepartmentId == request.DepartmentId && p.IsActive, cancellationToken))
                throw new ConcurrencyException();
            await programs.AddAsync(new Program { DepartmentId = request.DepartmentId, Code = code, Name = name }, cancellationToken);
        }
        else
        {
            var program = await programs.Query().SingleOrDefaultAsync(
                    p => p.Id == programId && p.DepartmentId == request.DepartmentId && p.IsActive, cancellationToken)
                ?? throw new NotFoundException("This program does not exist in the department. Open it again from the list.");
            if (Convert.ToBase64String(program.RowVersion) != request.RowVersion)
                throw new ConcurrencyException();
            program.Code = code;
            program.Name = name;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<AccessScopeDto?> FindManageScopeAsync(CancellationToken cancellationToken) =>
        await access.IsAllowedAsync([Permissions.ProgramManage], cancellationToken)
            ? await access.RequireAsync(Permissions.ProgramManage, cancellationToken)
            : null;

    private static bool Covers(AccessScopeDto? scope, int departmentId) =>
        scope is not null && (scope.IsUniversityWide || scope.DepartmentIds.Contains(departmentId));

    private async Task<Dictionary<int, ProgramDto>> ActivePrograms(List<int> departmentIds, CancellationToken cancellationToken) =>
        (await programs.Query().AsNoTracking().Where(p => p.IsActive && departmentIds.Contains(p.DepartmentId)).ToListAsync(cancellationToken))
        .ToDictionary(p => p.DepartmentId, p => new ProgramDto(p.Id, p.Code, p.Name, Convert.ToBase64String(p.RowVersion)));

    private async Task<DepartmentProgramDto> DescribeAsync(
        Department department, ProgramDto? program, bool canManage, CancellationToken cancellationToken)
    {
        var id = department.Id;
        var seats = await parameters.GetIntAsync(ParameterCodes.SeatsPerIntake, id, cancellationToken: cancellationToken);
        var sectionSize = await parameters.GetIntAsync(ParameterCodes.SectionSize, id, cancellationToken: cancellationToken);
        return new DepartmentProgramDto(
            id, department.Code, department.IdCode, department.Name, program,
            seats, sectionSize, SectionCount.For(seats, sectionSize),
            await parameters.GetDecimalAsync(ParameterCodes.SemesterCreditsMin, id, cancellationToken: cancellationToken),
            await parameters.GetDecimalAsync(ParameterCodes.SemesterCreditsMax, id, cancellationToken: cancellationToken),
            await parameters.GetDecimalAsync(ParameterCodes.ProgramCreditsMin, id, cancellationToken: cancellationToken),
            await parameters.GetDecimalAsync(ParameterCodes.CollegiateThreshold, id, cancellationToken: cancellationToken),
            await parameters.GetDecimalAsync(ParameterCodes.DisCollegiateThreshold, id, cancellationToken: cancellationToken),
            canManage);
    }
}
