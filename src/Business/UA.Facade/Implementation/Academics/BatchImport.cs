using System.Globalization;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Facade.DTO.Administration;
using UA.Facade.Implementation.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Rules.Academics;
using UA.Facade.Rules.Administration;
using UA.Framework.Constants;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Academics;

/// <summary>
/// IMPORT-1 (FR-SEC-14): the running batches, one per row. Each follows the approved curriculum version in force at its
/// admission (BR-05). The file names that curriculum too, so that a missing or wrong one is found before the batch is fixed to it.
/// Making a batch also writes its program, read before all other values, as <see cref="BatchService"/> does (SR-12).
/// </summary>
internal sealed class BatchImport(
    IRepository<Batch> batches, IRepository<Program> programs, IRepository<CurriculumVersion> versions,
    IConfigurationParameterService parameters, IClock clock) : IImportHandler
{
    private const string Program = "Program";
    private const string Admitted = "Admission year";
    private const string Curriculum = "Curriculum from";
    private const string Seats = "Seats";

    public ImportType Type => ImportType.Batch;

    public string Name => "Batches";

    public string Description =>
        "One row for each running batch. Its curriculum must be imported and approved before, because a batch keeps the version it is given.";

    public IReadOnlyList<ImportColumn> Columns { get; } =
    [
        new(Program, "The code of the program, as under Departments and programs.", "BSC-CSE"),
        new(Admitted, "The year in which the batch was admitted.", "2024"),
        new(Curriculum, "The first admission year of the curriculum that the batch follows.", "2022"),
        new(Seats, "The seats of this intake.", "120")
    ];

    public async Task<Func<ImportBatch, Task>> CheckAsync(IReadOnlyList<ImportRow> rows, CancellationToken cancellationToken)
    {
        var programsByCode = await ImportPrograms.LoadAsync(programs, forUpdate: true, cancellationToken);
        var existing = (await batches.Query().AsNoTracking().Select(b => new { b.ProgramId, b.AdmissionYear }).ToListAsync(cancellationToken))
            .Select(b => (b.ProgramId, (int)b.AdmissionYear)).ToHashSet();
        var known = await versions.Query().AsNoTracking()
            .Where(v => v.Status == CurriculumStatus.Approved || (v.Status == CurriculumStatus.Draft && v.ImportBatchId != null))
            .Select(v => new { v.Id, v.ProgramId, v.VersionNo, v.EffectiveFromYear, IsApproved = v.Status == CurriculumStatus.Approved }).ToListAsync(cancellationToken);
        var durations = new Dictionary<int, int>();
        var inFile = new Dictionary<(int, int), int>();
        var made = new List<(Program Program, Batch Batch)>();

        foreach (var row in rows)
        {
            var program = ImportPrograms.Find(row, Program, programsByCode);
            var year = row.Whole(Admitted, 2000, 2099);
            var from = row.Whole(Curriculum, 2000, 2100);
            var seats = row.Whole(Seats, 1, SectionRule.MaxRoll);
            if (program is null || year is null)
                continue;

            if (!durations.TryGetValue(program.DepartmentId, out var duration))
                durations[program.DepartmentId] = duration = await parameters.GetIntAsync(ParameterCodes.MaximumDurationYears, program.DepartmentId, null, cancellationToken);
            if (!row.Check(Admitted, MigrationRule.FindBatchYearProblem(year.Value, clock.Today.Year, duration)))
                continue;
            if (existing.Contains((program.Id, year.Value)))
            {
                row.Refuse(Admitted, $"{program.Code} has a batch of {year} already. Leave this row out.");
                continue;
            }
            if (!inFile.TryAdd((program.Id, year.Value), row.RowNo))
            {
                row.Refuse(Admitted, $"Row {inFile[(program.Id, year.Value)]} is the batch of {year} of {program.Code} already. Remove one of the two rows.");
                continue;
            }

            if (from is null)
                continue;
            var ofProgram = known.Where(v => v.ProgramId == program.Id).ToList();
            var approved = ofProgram.Where(v => v.IsApproved).Select(v => new ApprovedCurriculum(v.Id, v.VersionNo, v.EffectiveFromYear)).ToList();
            row.Check(Curriculum, MigrationRule.FindBatchCurriculumProblem(
                program.Code, year.Value, from.Value, approved, ofProgram.Where(v => !v.IsApproved).Select(v => (int)v.EffectiveFromYear)));
            if (CurriculumVersioning.InForce(approved, year.Value) is { } inForce && seats is not null)
                made.Add((program, new Batch { ProgramId = program.Id, AdmissionYear = (short)year.Value, CurriculumVersionId = inForce.Id, Seats = (short)seats.Value }));
        }

        return async batch =>
        {
            foreach (var program in made.Select(m => m.Program).Distinct())
                programs.Update(program);
            foreach (var (_, one) in made)
            {
                one.ImportBatch = batch;
                await batches.AddAsync(one, cancellationToken);
            }
        };
    }

    public async Task<IReadOnlyList<ImportedGroupDto>> FindImportedAsync(int importBatchId, CancellationToken cancellationToken)
    {
        var found = await batches.Query().AsNoTracking().Where(b => b.ImportBatchId == importBatchId)
            .OrderBy(b => b.Program.Code).ThenBy(b => b.AdmissionYear)
            .Select(b => new { b.Program.Code, b.AdmissionYear, b.Seats, b.CurriculumVersion.EffectiveFromYear }).ToListAsync(cancellationToken);
        return
        [
            .. found.Select(b => new ImportedGroupDto(
                $"{b.Code}, batch of {b.AdmissionYear}", 1, string.Create(CultureInfo.InvariantCulture, $"{b.Seats} seats, curriculum from {b.EffectiveFromYear}")))
        ];
    }
}
