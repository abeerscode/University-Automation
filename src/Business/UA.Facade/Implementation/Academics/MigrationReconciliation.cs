using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Facade.DTO.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Rules.Academics;
using UA.Framework.Constants;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Academics;

/// <summary>IMPORT-1 (FR-SEC-14, A-07): the running batches as they are in the system, with what is missing or does not fit.</summary>
internal sealed class MigrationReconciliation(
    IRepository<Program> programs, IRepository<Batch> batches, IRepository<CurriculumVersion> versions, IRepository<CurriculumCourse> lines,
    IConfigurationParameterService parameters, IClock clock)
{
    public const string Complete = "Complete";
    public const string ToCheck = "To check";
    public const string NoBatch = "No batch";

    public async Task<ReconciliationDto> FindAsync(CancellationToken cancellationToken)
    {
        var active = await programs.Query().AsNoTracking().Where(p => p.IsActive).OrderBy(p => p.Code)
            .Select(p => new { p.Id, p.Code, p.DepartmentId }).ToListAsync(cancellationToken);
        var known = await versions.Query().AsNoTracking().Where(v => v.Status != CurriculumStatus.Withdrawn)
            .Select(v => new { v.Id, v.ProgramId, v.VersionNo, v.EffectiveFromYear, v.Status, v.ImportBatchId }).ToListAsync(cancellationToken);
        var totals = await lines.Query().AsNoTracking().GroupBy(c => c.CurriculumVersionId)
            .Select(g => new { g.Key, Count = g.Count(), Credits = g.Sum(c => c.Credits) }).ToDictionaryAsync(g => g.Key, cancellationToken);
        var existing = await batches.Query().AsNoTracking().Include(b => b.Sections).Where(b => b.ArchivedAt == null).ToListAsync(cancellationToken);

        var rows = new List<ReconciledBatchDto>();
        foreach (var program in active)
        {
            var approved = known.Where(v => v.ProgramId == program.Id && v.Status == CurriculumStatus.Approved)
                .Select(v => new ApprovedCurriculum(v.Id, v.VersionNo, v.EffectiveFromYear)).ToList();
            var duration = await parameters.GetIntAsync(ParameterCodes.MaximumDurationYears, program.DepartmentId, null, cancellationToken);
            for (var year = clock.Today.Year; year >= MigrationRule.FirstRunningYear(clock.Today.Year, duration); year--)
            {
                if (existing.SingleOrDefault(b => b.ProgramId == program.Id && b.AdmissionYear == year) is not { } batch)
                {
                    rows.Add(new ReconciledBatchDto(program.Code, year, NoBatch, []));
                    continue;
                }
                var curriculum = known.Single(v => v.Id == batch.CurriculumVersionId);
                var problems = MigrationRule.FindBatchProblems(
                    new MigratedBatch(year, batch.Seats, curriculum.EffectiveFromYear, [.. batch.Sections.Select(s => new RollRange(s.RollFrom, s.RollTo))]), approved);
                var total = totals.GetValueOrDefault(curriculum.Id);
                rows.Add(new ReconciledBatchDto(program.Code, year, problems.Count == 0 ? Complete : ToCheck, problems, curriculum.Id, curriculum.VersionNo,
                    curriculum.EffectiveFromYear, total?.Count ?? 0, total?.Credits ?? 0, batch.Sections.Count, batch.Seats, batch.ImportBatchId is not null));
            }
        }

        var codes = active.ToDictionary(p => p.Id, p => p.Code);
        return new ReconciliationDto(rows,
            [
                .. known.Where(v => v.Status == CurriculumStatus.Draft && v.ImportBatchId is not null && codes.ContainsKey(v.ProgramId))
                    .OrderBy(v => codes[v.ProgramId], StringComparer.Ordinal).ThenBy(v => v.EffectiveFromYear)
                    .Select(v => new WaitingCurriculumDto(v.Id, codes[v.ProgramId], v.VersionNo, v.EffectiveFromYear,
                        totals.GetValueOrDefault(v.Id)?.Count ?? 0, totals.GetValueOrDefault(v.Id)?.Credits ?? 0))
            ],
            rows.Count(r => r.CurriculumId is not null), rows.Sum(r => r.SectionCount), rows.Sum(r => r.Seats));
    }
}
