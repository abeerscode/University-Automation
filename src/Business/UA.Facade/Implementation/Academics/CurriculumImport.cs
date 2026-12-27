using System.Globalization;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Entities.Examinations;
using UA.Facade.DTO.Administration;
using UA.Facade.Implementation.Administration;
using UA.Facade.Rules.Academics;
using UA.Facade.Rules.Administration;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Academics;

/// <summary>
/// IMPORT-1 (FR-SEC-14): the curriculum versions of the running batches, one course per row. They arrive as drafts: the
/// Registrar approves each with the reference of the Academic Council, like every other version (BR-41, BR-43; ACA1, open
/// point 7). The first admission year names a version in the file, because the system gives the version numbers.
/// </summary>
internal sealed class CurriculumImport(
    IRepository<CurriculumVersion> versions, IRepository<CurriculumCourse> lines, IRepository<Course> courses, IRepository<Program> programs,
    IRepository<MarkScheme> markSchemes, IRepository<Batch> batches, IClock clock) : IImportHandler
{
    private const string Program = "Program";
    private const string From = "First admission year";
    private const string Year = "Year";
    private const string Semester = "Semester";
    private const string Code = "Course code";
    private const string Title = "Course title";
    private const string Credits = "Credits";
    private const string Scheme = "Mark scheme";
    private const string Duration = "Semesters";
    private const string Prerequisites = "Prerequisites";

    private static readonly char[] Separators = [';', ','];

    public ImportType Type => ImportType.Curriculum;

    public string Name => "Curricula";

    public string Description =>
        "One row for each course of each curriculum. Import the curriculum of every running batch first. It arrives as a draft, which the Registrar approves with the reference of the Academic Council.";

    public IReadOnlyList<ImportColumn> Columns { get; } =
    [
        new(Program, "The code of the program, as under Departments and programs.", "BSC-CSE"),
        new(From, "The first admission year that followed this curriculum. All its courses have the same year here.", "2022"),
        new(Year, "The year of the program, 1 to 4.", "1"),
        new(Semester, "The semester of that year, 1 or 2.", "2"),
        new(Code, "As the curriculum prints it.", "CSE 1201"),
        new(Title, "As the curriculum prints it.", "Data Structures"),
        new(Credits, "At most one decimal place.", "3"),
        new(Scheme, "The name of a mark scheme of the department, for example Theory, Sessional or Project or thesis.", "Theory"),
        new(Duration, "2 for a project or thesis over two semesters, which stands in its first one. Empty means 1.", "1", IsRequired: false),
        new(Prerequisites, "The codes of the courses to pass before this one, with a semicolon between them.", "CSE 1101; CSE 1102", IsRequired: false)
    ];

    public async Task<Func<ImportBatch, Task>> CheckAsync(IReadOnlyList<ImportRow> rows, CancellationToken cancellationToken)
    {
        var programsByCode = await ImportPrograms.LoadAsync(programs, forUpdate: false, cancellationToken);
        var existing = await versions.Query().AsNoTracking().Select(v => new { v.Id, v.ProgramId, v.VersionNo, v.EffectiveFromYear, v.Status }).ToListAsync(cancellationToken);
        var batchYears = await batches.Query().AsNoTracking().Select(b => new { b.ProgramId, b.AdmissionYear }).ToListAsync(cancellationToken);
        var schemes = await markSchemes.Query().AsNoTracking().Where(m => m.IsActive)
            .Select(m => new { m.Id, m.DepartmentId, m.Name, m.CourseType }).ToListAsync(cancellationToken);

        var read = new List<CourseRow>(rows.Count);
        foreach (var row in rows)
        {
            var program = ImportPrograms.Find(row, Program, programsByCode);
            var from = row.Whole(From, 1, 9999);
            if (from is not null && !row.Check(From, MigrationRule.FindCurriculumYearProblem(from.Value, clock.Today.Year)))
                from = null;
            var year = row.Whole(Year, 1, CurriculumCredits.Years);
            var semester = row.Whole(Semester, 1, CurriculumCredits.SemestersPerYear);
            var duration = row.Whole(Duration, 1, 2) ?? 1;
            var code = CurriculumLineRule.NormalizeCode(row.Text(Code) ?? "");
            if (code.Length > 0)
                row.Check(Code, CurriculumLineRule.FindCodeProblem(code));
            var title = row.Text(Title) ?? "";
            if (title.Length > 0)
                row.Check(Title, CurriculumLineRule.FindTitleProblem(title));
            var credits = row.Number(Credits);
            if (credits is not null)
                row.Check(Credits, CurriculumLineRule.FindCreditsProblem(credits.Value));

            var schemeName = row.Text(Scheme);
            var ofDepartment = schemes.Where(s => s.DepartmentId == program?.DepartmentId).ToList();
            var scheme = ofDepartment.FirstOrDefault(s => string.Equals(s.Name, schemeName, StringComparison.OrdinalIgnoreCase));
            if (program is not null && schemeName is not null && scheme is null)
                row.Refuse(Scheme, $"The department has no active mark scheme with this name. Use one of these: {string.Join(", ", ofDepartment.Select(s => s.Name))}.");
            if (year is not null && semester is not null && scheme is not null)
                row.Check(Duration, CurriculumPlacement.FindProblem(year.Value, semester.Value, duration, scheme.CourseType == CourseType.ProjectThesis));

            if (program is null || from is null)
                continue;
            read.Add(new CourseRow(row, program, from.Value, code, year is null || semester is null ? null : new YearSemester(year.Value, semester.Value), duration,
                () => new CurriculumCourse
                {
                    YearNo = (byte)year!.Value, SemesterNo = (byte)semester!.Value, DurationSemesters = (byte)duration, Title = title,
                    Credits = credits!.Value, MarkSchemeId = scheme!.Id, CourseType = scheme.CourseType
                }));
        }

        var groups = read.GroupBy(r => (r.Program, r.From)).OrderBy(g => g.Key.Program.Code, StringComparer.Ordinal).ThenBy(g => g.Key.From).ToList();
        foreach (var group in groups)
        {
            if (existing.FirstOrDefault(v => v.ProgramId == group.Key.Program.Id && v.EffectiveFromYear == group.Key.From && v.Status != CurriculumStatus.Withdrawn) is { } same)
                group.First().Row.Refuse(From, $"{group.Key.Program.Code} has version {same.VersionNo} from {group.Key.From} already. Leave all rows of this curriculum out, or withdraw that version first if it is wrong.");
            else
                // The approval checks this again; here it is found before anything is saved.
                group.First().Row.Check(From, CurriculumVersioning.FindApprovalProblem(
                    group.Key.From,
                    existing.Where(v => v.ProgramId == group.Key.Program.Id && v.Status == CurriculumStatus.Approved)
                        .Select(v => new ApprovedCurriculum(v.Id, v.VersionNo, v.EffectiveFromYear)),
                    batchYears.Where(b => b.ProgramId == group.Key.Program.Id).Select(b => (int)b.AdmissionYear), isImported: true));
            CheckCourses([.. group]);
        }

        return batch => AddAsync(batch, groups, existing.GroupBy(v => v.ProgramId).ToDictionary(g => g.Key, g => g.Max(v => v.VersionNo)), cancellationToken);
    }

    /// <summary>The courses of one version against each other: every code once, and prerequisites from earlier semesters (BR-08).</summary>
    private static void CheckCourses(List<CourseRow> courseRows)
    {
        var byCode = new Dictionary<string, CourseRow>(StringComparer.OrdinalIgnoreCase);
        foreach (var course in courseRows.Where(c => c.Code.Length > 0))
            if (!byCode.TryAdd(course.Code, course))
                course.Row.Refuse(Code, $"This curriculum has the course in row {byCode[course.Code].Row.RowNo} already. Remove one of the two rows, or correct the code.");

        foreach (var course in courseRows)
        {
            foreach (var code in (course.Row.Text(Prerequisites) ?? "").Split(Separators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                         .Select(CurriculumLineRule.NormalizeCode).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (!byCode.TryGetValue(code, out var required))
                    course.Row.Refuse(Prerequisites, $"{code} is not a course of this curriculum. Correct the code, or add the course.");
                else if (required.At is { } earlier && course.At is { } at
                         && !CurriculumPlacement.IsEarlier(earlier.YearNo, earlier.SemesterNo, required.Duration, at.YearNo, at.SemesterNo))
                    course.Row.Refuse(Prerequisites, $"{code} is not finished before this course starts. A prerequisite must be a course of an earlier semester.");
                else
                    course.Required.Add(required);
            }
        }
    }

    private async Task AddAsync(
        ImportBatch batch, IEnumerable<IGrouping<(Program Program, int From), CourseRow>> groups, Dictionary<int, int> lastNumbers, CancellationToken cancellationToken)
    {
        var known = await courses.Query().AsNoTracking().Select(c => new { c.Id, c.DepartmentId, c.Code }).ToListAsync(cancellationToken);
        var ids = known.ToDictionary(c => KeyOf(c.DepartmentId, c.Code), c => c.Id);
        var added = new Dictionary<(int, string), Course>();
        foreach (var group in groups)
        {
            var (program, from) = group.Key;
            var version = new CurriculumVersion
            {
                ProgramId = program.Id, VersionNo = lastNumbers[program.Id] = lastNumbers.GetValueOrDefault(program.Id) + 1,
                EffectiveFromYear = (short)from, ImportBatch = batch
            };
            var built = group.ToDictionary(r => r, r => r.Build());
            foreach (var (row, line) in built)
            {
                var key = KeyOf(program.DepartmentId, row.Code);
                if (ids.TryGetValue(key, out var courseId))
                    line.CourseId = courseId;
                else
                    line.Course = added.TryGetValue(key, out var course)
                        ? course
                        : added[key] = new Course { DepartmentId = program.DepartmentId, Code = row.Code };
                line.CurriculumVersion = version;
                version.Courses.Add(line);
                foreach (var required in row.Required)
                    line.Prerequisites.Add(new CoursePrerequisite { CurriculumCourse = line, RequiredCurriculumCourse = built[required] });
            }
            await versions.AddAsync(version, cancellationToken);
        }
    }

    public async Task<IReadOnlyList<ImportedGroupDto>> FindImportedAsync(int importBatchId, CancellationToken cancellationToken)
    {
        var found = await versions.Query().AsNoTracking().Where(v => v.ImportBatchId == importBatchId)
            .OrderBy(v => v.Program.Code).ThenBy(v => v.EffectiveFromYear)
            .Select(v => new { v.Id, v.Program.Code, v.VersionNo, v.EffectiveFromYear, v.Status }).ToListAsync(cancellationToken);
        var ids = found.Select(v => v.Id).ToList();
        var totals = await lines.Query().AsNoTracking().Where(c => ids.Contains(c.CurriculumVersionId)).GroupBy(c => c.CurriculumVersionId)
            .Select(g => new { g.Key, Count = g.Count(), Credits = g.Sum(c => c.Credits) }).ToDictionaryAsync(g => g.Key, cancellationToken);
        return
        [
            .. found.Select(v => new ImportedGroupDto($"{v.Code}, curriculum from {v.EffectiveFromYear}", totals.GetValueOrDefault(v.Id)?.Count ?? 0,
                string.Create(CultureInfo.InvariantCulture, $"version {v.VersionNo} ({v.Status}), {totals.GetValueOrDefault(v.Id)?.Credits ?? 0:0.#} credits")))
        ];
    }

    /// <summary>The database compares codes without regard to capitals.</summary>
    private static (int, string) KeyOf(int departmentId, string code) => (departmentId, code.ToUpperInvariant());

    /// <param name="At">Null when the year or the semester is wrong.</param>
    /// <param name="Build">Makes the course line; only for a row without a problem.</param>
    private sealed record CourseRow(ImportRow Row, Program Program, int From, string Code, YearSemester? At, int Duration, Func<CurriculumCourse> Build)
    {
        public List<CourseRow> Required { get; } = [];

        public bool Equals(CourseRow? other) => ReferenceEquals(this, other);

        public override int GetHashCode() => Row.RowNo;
    }
}
