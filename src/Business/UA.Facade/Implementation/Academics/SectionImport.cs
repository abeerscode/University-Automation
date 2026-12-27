using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Facade.DTO.Administration;
using UA.Facade.Implementation.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Rules.Academics;
using UA.Facade.Rules.Administration;
using UA.Framework.Constants;

namespace UA.Facade.Implementation.Academics;

/// <summary>
/// IMPORT-1 (FR-SEC-14): the sections of the imported batches, one per row, by roll ranges (BR-03). Each new section also writes
/// its batch, so that two imports at the same moment cannot give one batch overlapping rolls (SR-12).
/// </summary>
internal sealed class SectionImport(
    IRepository<Batch> batches, IRepository<Section> sections, IRepository<Program> programs, IConfigurationParameterService parameters) : IImportHandler
{
    private const string Program = "Program";
    private const string Admitted = "Admission year";
    private const string SectionName = "Section";
    private const string Capacity = "Capacity";
    private const string First = "First roll";
    private const string Last = "Last roll";

    public ImportType Type => ImportType.Section;

    public string Name => "Sections";

    public string Description => "One row for each section of an imported batch. Import the batches before.";

    public IReadOnlyList<ImportColumn> Columns { get; } =
    [
        new(Program, "The code of the program, as under Departments and programs.", "BSC-CSE"),
        new(Admitted, "The year in which the batch was admitted.", "2024"),
        new(SectionName, "The name of the section, at most 10 characters.", "B"),
        new(Capacity, "The size of the section.", "40"),
        new(First, "The first roll placed in the section at admission.", "41"),
        new(Last, "The last roll placed in the section at admission.", "80")
    ];

    public async Task<Func<ImportBatch, Task>> CheckAsync(IReadOnlyList<ImportRow> rows, CancellationToken cancellationToken)
    {
        var programsByCode = await ImportPrograms.LoadAsync(programs, forUpdate: false, cancellationToken);
        var known = await batches.Query().Where(b => b.ArchivedAt == null).ToListAsync(cancellationToken);
        var byBatch = (await sections.Query().AsNoTracking().Select(s => new { s.BatchId, s.Name, s.RollFrom, s.RollTo }).ToListAsync(cancellationToken))
            .ToLookup(s => s.BatchId, s => new Taken(s.Name, new RollRange(s.RollFrom, s.RollTo), null));
        var taken = new Dictionary<int, List<Taken>>();
        var made = new List<(Batch Batch, Section Section)>();

        foreach (var row in rows)
        {
            var program = ImportPrograms.Find(row, Program, programsByCode);
            var year = row.Whole(Admitted, 2000, 2099);
            var name = row.Text(SectionName);
            if (name?.Length > SectionRule.MaxNameLength)
                row.Refuse(SectionName, $"The name of a section has at most {SectionRule.MaxNameLength} characters. Shorten it.");
            var capacity = row.Whole(Capacity, 1, SectionRule.MaxRoll);
            var first = row.Whole(First, 1, SectionRule.MaxRoll);
            var last = row.Whole(Last, 1, SectionRule.MaxRoll);
            if (program is null || year is null)
                continue;

            var batch = known.SingleOrDefault(b => b.ProgramId == program.Id && b.AdmissionYear == year);
            if (!row.Check(Admitted,
                    batch is null ? $"{program.Code} has no batch of {year}. Import the batch first."
                    : batch.ImportBatchId is null ? $"The batch of {year} of {program.Code} was made in the system with its sections. Leave this row out."
                    : null))
                continue;

            if (!taken.TryGetValue(batch!.Id, out var others))
                taken[batch.Id] = others = [.. byBatch[batch.Id]];
            if (name is not null && others.FirstOrDefault(o => string.Equals(o.Name, name, StringComparison.OrdinalIgnoreCase)) is { } sameName)
                row.Refuse(SectionName, $"The batch has a section {sameName.Name} already{sameName.Where}. Correct the name, or remove the row.");
            RollRange? rolls = first is null || last is null ? null : new RollRange(first.Value, last.Value);
            if (rolls is not null && capacity is not null)
            {
                var tolerance = await parameters.GetIntAsync(ParameterCodes.SectionOverflowTolerance, program.DepartmentId, new DateOnly(year.Value, 1, 1), cancellationToken);
                if (row.Check(Last, SectionRule.FindProblem(capacity.Value, rolls, tolerance))
                    && others.FirstOrDefault(o => o.Rolls is { } range && SectionRule.Overlap(range, rolls)) is { } other)
                    row.Refuse(First, $"Section {other.Name}{other.Where} takes the rolls {SectionRule.Show(other.Rolls!)} already. A roll belongs to one section; correct the rolls.");
            }
            others.Add(new Taken(name ?? "", rolls, row.RowNo));
            if (name is not null && capacity is not null && rolls is not null)
                made.Add((batch, new Section { BatchId = batch.Id, Name = name, Capacity = (short)capacity, RollFrom = (short)rolls.From, RollTo = (short)rolls.To }));
        }

        return async import =>
        {
            foreach (var batch in made.Select(m => m.Batch).Distinct())
                batches.Update(batch);
            foreach (var (_, section) in made)
            {
                section.ImportBatch = import;
                await sections.AddAsync(section, cancellationToken);
            }
        };
    }

    public async Task<IReadOnlyList<ImportedGroupDto>> FindImportedAsync(int importBatchId, CancellationToken cancellationToken)
    {
        var found = await sections.Query().AsNoTracking().Where(s => s.ImportBatchId == importBatchId)
            .Select(s => new { s.Batch.Program.Code, s.Batch.AdmissionYear, s.Name, s.RollFrom, s.RollTo }).ToListAsync(cancellationToken);
        return
        [
            .. found.GroupBy(s => (s.Code, s.AdmissionYear)).OrderBy(g => g.Key.Code, StringComparer.Ordinal).ThenBy(g => g.Key.AdmissionYear)
                .Select(g => new ImportedGroupDto($"{g.Key.Code}, batch of {g.Key.AdmissionYear}", g.Count(),
                    string.Join("; ", g.OrderBy(s => s.RollFrom).Select(s => $"{s.Name}: rolls {SectionRule.Show(new RollRange(s.RollFrom, s.RollTo))}"))))
        ];
    }

    /// <param name="RowNo">The row of the file; null for a section in the database.</param>
    private sealed record Taken(string Name, RollRange? Rolls, int? RowNo)
    {
        public string Where => RowNo is null ? "" : $" (row {RowNo})";
    }
}
