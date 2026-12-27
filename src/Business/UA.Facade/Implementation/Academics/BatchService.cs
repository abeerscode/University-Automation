using System.Globalization;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Facade.DTO.Academics;
using UA.Facade.Interface.Academics;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Rules.Academics;
using UA.Framework.Common;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Academics;

/// <summary>
/// FR-ACA-06. Making a batch also writes its program, read before all other values. The approval and the withdrawal of a
/// curriculum version and a change of the seats or the section size do the same, so that two of them at the same moment
/// conflict (SR-12).
/// </summary>
internal sealed class BatchService(
    IRepository<Batch> batches, IRepository<Program> programs, IRepository<CurriculumVersion> versions,
    IConfigurationParameterService parameters, IAccessService access, IClock clock, IUnitOfWork unitOfWork) : IBatchService, IYearlyBatchService
{
    public async Task<PagedResult<BatchListItemDto>> SearchAsync(BatchSearchRequest request, CancellationToken cancellationToken = default)
    {
        var scope = await access.RequireAsync(Permissions.BatchView, cancellationToken);
        var query = batches.Query().AsNoTracking()
            .Where(b => b.ArchivedAt == null && (scope.IsUniversityWide || scope.DepartmentIds.Contains(b.Program.DepartmentId)));
        if (request.DepartmentId is { } departmentId)
            query = query.Where(b => b.Program.DepartmentId == departmentId);
        if (request.AdmissionYear is { } year)
            query = query.Where(b => b.AdmissionYear == year);

        var total = await query.CountAsync(cancellationToken);
        var page = ListPaging.PageFor(request.PageNumber, total);
        var rows = await query.OrderByDescending(b => b.AdmissionYear).ThenBy(b => b.Program.Department.Code).ThenBy(b => b.Program.Code)
            .Skip((page - 1) * ListPaging.PageSize).Take(ListPaging.PageSize)
            .Select(b => new
            {
                b.Id, DepartmentCode = b.Program.Department.Code, ProgramCode = b.Program.Code, b.AdmissionYear, b.Seats,
                SectionCount = b.Sections.Count, CurriculumVersionNo = b.CurriculumVersion.VersionNo
            })
            .ToListAsync(cancellationToken);
        return new PagedResult<BatchListItemDto>(
            [.. rows.Select(b =>
            {
                var now = BatchRule.SemesterOf(b.AdmissionYear, clock.Today);
                return new BatchListItemDto(b.Id, b.DepartmentCode, b.ProgramCode, b.AdmissionYear, now?.YearNo, now?.SemesterNo, b.Seats,
                    b.SectionCount, b.CurriculumVersionNo);
            })],
            page, ListPaging.PageSize, total);
    }

    public async Task<BatchDto> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        var scope = await access.RequireAsync(Permissions.BatchView, cancellationToken);
        var batch = await batches.Query().AsNoTracking().AsSplitQuery()
            .Include(b => b.Program).ThenInclude(p => p.Department).Include(b => b.CurriculumVersion).Include(b => b.Sections)
            .SingleOrDefaultAsync(b => b.Id == id, cancellationToken)
            ?? throw new NotFoundException("This batch does not exist. Choose one from the list.");
        if (!scope.IsUniversityWide && !scope.DepartmentIds.Contains(batch.Program.DepartmentId))
            throw new AccessDeniedException("This batch belongs to a department outside your roles.");

        var now = BatchRule.SemesterOf(batch.AdmissionYear, clock.Today);
        return new BatchDto(
            batch.Id, batch.Program.Department.Code, batch.Program.Code, batch.Program.Name, batch.AdmissionYear, now?.YearNo, now?.SemesterNo,
            batch.Seats, batch.CurriculumVersionId, batch.CurriculumVersion.VersionNo,
            [.. batch.Sections.OrderBy(s => s.RollFrom).Select(s => new SectionDto(s.Name, s.Capacity, s.RollFrom, s.RollTo))]);
    }

    public async Task<IReadOnlyList<BatchPlanDto>> GetPlanAsync(int admissionYear, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.BatchManage, null, cancellationToken);
        CheckYear(admissionYear);
        return [.. (await PlanAsync(admissionYear, cancellationToken)).Select(p => new BatchPlanDto(
            p.Program.Department.Code, p.Program.Code, p.Existing is not null, p.Existing?.Seats ?? p.Seats,
            p.Existing?.Sections.Count ?? (p.Problem is null ? SectionCount.For(p.Seats, p.SectionSize) : 0),
            p.Existing?.CurriculumVersion.VersionNo ?? p.Curriculum?.VersionNo, p.Problem, p.Existing is null && p.Problem is null ? StampOf(p) : null))];
    }

    public async Task<int> CreateAsync(int admissionYear, IReadOnlyCollection<string> stamps, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.BatchManage, null, cancellationToken);
        CheckYear(admissionYear);
        var (made, problems) = await MakeAsync(admissionYear, stamps, cancellationToken);
        return made > 0
            ? made
            : throw Refuse(problems.Count > 0
                ? string.Join(" ", problems)
                : $"Every program has its batch of {admissionYear} already. Nothing needs to be done.");
    }

    public async Task<YearlyBatchResult> CreateDueAsync(CancellationToken cancellationToken = default) =>
        BatchRule.IsDue(clock.Today) ? await MakeAsync(clock.Today.Year, null, cancellationToken) : new YearlyBatchResult(0, []);

    /// <summary>All batches of the year in one save, so that a conflict leaves none half made (SR-12).</summary>
    /// <param name="admissionYear">The year of the batches.</param>
    /// <param name="stamps">The values that the Registrar checked; null for the job.</param>
    /// <param name="cancellationToken">Ends the queries.</param>
    private async Task<YearlyBatchResult> MakeAsync(int admissionYear, IReadOnlyCollection<string>? stamps, CancellationToken cancellationToken)
    {
        // Without the department: Update would write that one too.
        var written = await programs.Query().Where(p => p.IsActive).ToListAsync(cancellationToken);
        var plans = await PlanAsync(admissionYear, cancellationToken);
        var ready = plans.Where(p => p.Existing is null && p.Problem is null).ToList();
        if (stamps is not null && !stamps.ToHashSet().SetEquals(ready.Select(StampOf)))
            throw Refuse("The values changed after you opened this page. Check them below, then make the batches again.");
        foreach (var plan in ready)
        {
            var batch = new Batch
            {
                ProgramId = plan.Program.Id, AdmissionYear = (short)admissionYear, CurriculumVersionId = plan.Curriculum!.Id, Seats = (short)plan.Seats
            };
            foreach (var section in BatchRule.PlanSections(plan.Seats, plan.SectionSize))
                batch.Sections.Add(new Section
                {
                    Batch = batch, Name = section.Name, Capacity = (short)plan.SectionSize, RollFrom = (short)section.RollFrom, RollTo = (short)section.RollTo
                });
            programs.Update(written.SingleOrDefault(p => p.Id == plan.Program.Id) ?? throw new ConcurrencyException());
            await batches.AddAsync(batch, cancellationToken);
        }
        if (ready.Count > 0)
            await unitOfWork.SaveChangesAsync(cancellationToken);
        return new YearlyBatchResult(ready.Count, [.. plans.Where(p => p.Problem is not null).Select(p => $"{p.Program.Code}: {p.Problem}")]);
    }

    private async Task<List<Plan>> PlanAsync(int admissionYear, CancellationToken cancellationToken)
    {
        var active = await programs.Query().AsNoTracking().Include(p => p.Department).Where(p => p.IsActive && p.Department.IsActive)
            .OrderBy(p => p.Department.Code).ThenBy(p => p.Code).ToListAsync(cancellationToken);
        var existing = await batches.Query().AsNoTracking().Include(b => b.CurriculumVersion).Include(b => b.Sections)
            .Where(b => b.AdmissionYear == admissionYear).ToListAsync(cancellationToken);
        var approved = await versions.Query().AsNoTracking().Where(v => v.Status == CurriculumStatus.Approved).ToListAsync(cancellationToken);
        var importedDrafts = await versions.Query().AsNoTracking().Where(v => v.Status == CurriculumStatus.Draft && v.ImportBatchId != null)
            .Select(v => new { v.ProgramId, v.EffectiveFromYear }).ToListAsync(cancellationToken);
        var start = new DateOnly(admissionYear, 1, 1);

        var plans = new List<Plan>(active.Count);
        foreach (var program in active)
        {
            var seats = await parameters.GetIntAsync(ParameterCodes.SeatsPerIntake, program.DepartmentId, start, cancellationToken);
            var sectionSize = await parameters.GetIntAsync(ParameterCodes.SectionSize, program.DepartmentId, start, cancellationToken);
            var curriculum = CurriculumVersioning.InForce(
                approved.Where(v => v.ProgramId == program.Id).Select(v => new ApprovedCurriculum(v.Id, v.VersionNo, v.EffectiveFromYear)), admissionYear);
            var batch = existing.SingleOrDefault(b => b.ProgramId == program.Id);
            var waiting = CurriculumVersioning.FindWaitingYear(
                curriculum, importedDrafts.Where(v => v.ProgramId == program.Id).Select(v => (int)v.EffectiveFromYear), admissionYear);
            var problem = batch is not null ? null
                : waiting is not null
                    ? $"The imported curriculum from {waiting} is still a draft, and this batch would follow it (BR-05). Approve or withdraw it first, under Curricula."
                : curriculum is null
                    ? $"No curriculum version is approved for the batch of {admissionYear} (BR-05). Record the approval of one under Curricula first."
                    : BatchRule.FindSizeProblem(seats, sectionSize);
            plans.Add(new Plan(program, batch, curriculum, seats, sectionSize, problem));
        }
        return plans;
    }

    /// <summary>The values that a batch keeps for good.</summary>
    private static string StampOf(Plan plan) =>
        string.Create(CultureInfo.InvariantCulture, $"{plan.Program.Id}:{plan.Seats}:{plan.SectionSize}:{plan.Curriculum?.Id}");

    private void CheckYear(int admissionYear)
    {
        if (BatchRule.FindYearProblem(admissionYear, clock.Today) is { } problem)
            throw Refuse(problem);
    }

    private static BusinessRuleException Refuse(string message) => new(BatchRule.RuleId, message);

    private sealed record Plan(Program Program, Batch? Existing, ApprovedCurriculum? Curriculum, int Seats, int SectionSize, string? Problem);
}
