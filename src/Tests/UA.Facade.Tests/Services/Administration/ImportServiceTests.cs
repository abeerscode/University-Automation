using System.Text;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Entities.Examinations;
using UA.Facade.DTO.Administration;
using UA.Facade.DTO.Common;
using UA.Facade.Implementation.Academics;
using UA.Facade.Implementation.Administration;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Interface.Integration;
using UA.Facade.Tests.Fakes;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;

namespace UA.Facade.Tests.Services.Administration;

/// <summary>IMPORT-1 with the real checks of the curricula, batches and sections. Today is 10 January 2027.</summary>
public class ImportServiceTests
{
    private const int Cse = 1;
    private const string CurriculumHead = "Program,First admission year,Year,Semester,Course code,Course title,Credits,Mark scheme,Semesters,Prerequisites\n";
    private const string BatchHead = "Program,Admission year,Curriculum from,Seats\n";
    private const string SectionHead = "Program,Admission year,Section,Capacity,First roll,Last roll\n";

    private readonly List<Program> _programs = [new() { Id = 1, DepartmentId = Cse, Code = "BSC-CSE" }, new() { Id = 2, DepartmentId = 2, Code = "BBA" }];
    private readonly List<CurriculumVersion> _versions = [];
    private readonly List<CurriculumCourse> _lines = [];
    private readonly List<Course> _courses = [new() { Id = 50, DepartmentId = Cse, Code = "CSE 1101" }];
    private readonly List<Batch> _batches = [];
    private readonly List<Section> _sections = [];
    private readonly List<ImportBatch> _imports = [];
    private readonly List<ImportError> _errors = [];
    private readonly Dictionary<int, FileUpload> _files = [];
    private readonly IRepository<Program> _programRepository;
    private readonly IRepository<Batch> _batchRepository;
    private readonly IDocumentService _documents = Substitute.For<IDocumentService>();
    private readonly IAccessService _access = Substitute.For<IAccessService>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly AuditContext _auditContext = new();
    private readonly ImportService _service;

    public ImportServiceTests()
    {
        var parameters = Substitute.For<IConfigurationParameterService>();
        parameters.GetIntAsync(ParameterCodes.MaximumDurationYears, Arg.Any<int?>(), Arg.Any<DateOnly?>(), Arg.Any<CancellationToken>()).Returns(7);
        parameters.GetIntAsync(ParameterCodes.SectionOverflowTolerance, Arg.Any<int?>(), Arg.Any<DateOnly?>(), Arg.Any<CancellationToken>()).Returns(5);
        List<MarkScheme> schemes =
        [
            new() { Id = 1, DepartmentId = Cse, Name = "Theory", CourseType = CourseType.Theory },
            new() { Id = 3, DepartmentId = Cse, Name = "Project or thesis", CourseType = CourseType.ProjectThesis }
        ];
        foreach (var scheme in schemes)
            scheme.IsActive = true;
        foreach (var program in _programs)
            program.IsActive = true;
        _documents.SaveWithAsync(Arg.Any<FileUpload>(), DocumentCategoryCodes.ImportFile, Arg.Any<Func<UploadedDocument, Task>>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var document = new UploadedDocument { Id = _files.Count + 1, FileName = call.Arg<FileUpload>().FileName, ContentType = "text/csv" };
                _files.Add(document.Id, call.Arg<FileUpload>());
                return call.Arg<Func<UploadedDocument, Task>>()(document);
            });
        _documents.OpenAsync(Arg.Any<int>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(call => new FileDownload("x.csv", "text/csv", _files[call.Arg<int>()].Content));
        var reader = Substitute.For<IImportFileReader>();
        reader.Read(Arg.Any<byte[]>(), "text/csv", ImportService.MaxFileRows).Returns(call => Split(Encoding.UTF8.GetString(call.Arg<byte[]>())));

        var clock = new FixedClock();
        (_programRepository, _batchRepository) = (_programs.AsRepository(), _batches.AsRepository());
        var versions = _versions.AsRepository();
        var lines = _lines.AsRepository();
        IImportHandler[] handlers =
        [
            new SectionImport(_batchRepository, _sections.AsRepository(), _programRepository, parameters),
            new BatchImport(_batchRepository, _programRepository, versions, parameters, clock),
            new CurriculumImport(versions, lines, _courses.AsRepository(), _programRepository, schemes.AsRepository(), _batchRepository, clock)
        ];
        _service = new ImportService(_imports.AsRepository(), _errors.AsRepository(), new List<UserAccount>().AsRepository(), handlers,
            new MigrationReconciliation(_programRepository, _batchRepository, versions, lines, parameters, clock), _documents, reader,
            Substitute.For<IExportFileWriter>(), _access, clock, _auditContext, _unitOfWork);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static List<ImportFileRow> Split(string text) =>
        [.. text.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select((line, index) => new ImportFileRow(index + 1, [.. line.Split(',').Select(c => c.Trim())]))];

    private async Task<ImportBatch> UploadAsync(string type, string text)
    {
        var id = await _service.UploadAsync(new ImportFileRequest(type, new FileUpload("data.csv", Encoding.UTF8.GetBytes(text))), Token);
        var import = _imports.Single(i => i.Id == id);
        import.SourceDocumentId = import.SourceDocument.Id;
        return import;
    }

    /// <summary>Uploads a file without an error and imports it. The database then fills in the keys.</summary>
    private async Task<ImportBatch> ImportAsync(string type, string text)
    {
        var import = await UploadAsync(type, text);
        Assert.Empty(import.Errors);
        Assert.True(await RunAsync(import));
        foreach (var version in _versions.Where(v => v.ImportBatch == import))
            version.ImportBatchId = import.Id;
        foreach (var batch in _batches.Where(b => b.ImportBatch == import))
            batch.ImportBatchId = import.Id;
        foreach (var section in _sections)
            if (_batches.Single(b => b.Id == section.BatchId) is var batch && !batch.Sections.Contains(section))
                batch.Sections.Add(section);
        return import;
    }

    private Task<bool> RunAsync(ImportBatch import) => _service.RunAsync(import.Id, Convert.ToBase64String(import.RowVersion), Token);

    private void Approve()
    {
        foreach (var version in _versions)
            version.Status = CurriculumStatus.Approved;
    }

    private void Approved(int id, short year) =>
        _versions.Add(new CurriculumVersion { Id = id, ProgramId = 1, VersionNo = id, EffectiveFromYear = year, Status = CurriculumStatus.Approved });

    private async Task<string> ErrorAsync(string type, string text)
    {
        var import = await UploadAsync(type, text);
        Assert.Equal(ImportStatus.Rejected, import.Status);
        var error = Assert.Single(import.Errors);
        return $"{error.RowNo} {error.ColumnName}: {error.Message}";
    }

    [Fact]
    public async Task SR04_Only_who_may_run_imports_gets_in()
    {
        _access.RequireForAsync(Permissions.ImportRun, null, Arg.Any<CancellationToken>()).ThrowsAsync(new AccessDeniedException("No."));

        await Assert.ThrowsAsync<AccessDeniedException>(() => UploadAsync("Batch", BatchHead + "BBA,2024,2020,120"));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.RunAsync(1, "", Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.GetAsync(1, 1, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.OpenFileAsync(1, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.SearchAsync(new ImportSearchRequest(null), Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.GetKindsAsync(Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.GetTemplateAsync("Batch", ExportFormat.Csv, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.ReconcileAsync(Token));
    }

    [Fact]
    public async Task FRSEC14_The_kinds_are_offered_in_the_order_of_the_work() =>
        Assert.Equal(["Curriculum", "Batch", "Section"], (await _service.GetKindsAsync(Token)).Select(k => k.Type));

    [Fact]
    public async Task SR18_A_checked_file_saves_nothing_before_the_import_starts()
    {
        var import = await UploadAsync("Curriculum", CurriculumHead + "BSC-CSE,2022,1,1,CSE 1101,Programming,3,Theory,,");

        Assert.Equal((ImportStatus.Validated, 1), (import.Status, import.TotalRows));
        Assert.Empty(_versions);
    }

    [Fact]
    public async Task FRSEC14_Curricula_arrive_as_drafts_with_courses_and_prerequisites()
    {
        _versions.Add(new CurriculumVersion { Id = 9, ProgramId = 1, VersionNo = 4, EffectiveFromYear = 2026, Status = CurriculumStatus.Approved });

        var import = await ImportAsync("Curriculum", CurriculumHead
            + "BSC-CSE,2022,1,2,CSE  1201,Data Structures,3,theory,,cse 1101\n"
            + "bsc-cse,2022,1,1,CSE 1101,Programming,3,Theory,1,\n"
            + "BSC-CSE,2022,4,1,CSE 4000,Thesis,6.5,Project or thesis,2,CSE 1101; CSE 1201\n"
            + "BSC-CSE,2020,1,1,CSE 1201,Data Structures,2,Theory,,");

        Assert.Equal(ImportStatus.Imported, import.Status);
        Assert.NotNull(import.ImportedAt);
        var added = _versions.Where(v => v.Id != 9).OrderBy(v => v.VersionNo).ToList();
        Assert.Equal([(5, 2020, 1), (6, 2022, 3)], added.Select(v => (v.VersionNo, (int)v.EffectiveFromYear, v.Courses.Count)));
        Assert.All(added, v => Assert.Equal((CurriculumStatus.Draft, null), (v.Status, v.ApprovalRecordId)));
        var newer = added[1].Courses.ToList();
        Assert.Equal(50, newer[1].CourseId); // the course that exists
        Assert.Equal("CSE 1201", newer[0].Course.Code);
        Assert.Same(newer[0].Course, added[0].Courses.Single().Course); // one course in both versions
        Assert.Same(newer[1], Assert.Single(newer[0].Prerequisites).RequiredCurriculumCourse);
        Assert.Equal((2, 6.5m, CourseType.ProjectThesis, 2), (newer[2].DurationSemesters, newer[2].Credits, newer[2].CourseType, newer[2].Prerequisites.Count));
    }

    [Theory]
    [InlineData("LLB,2022,1,1,CSE 1101,A,3,Theory,,", "2 Program: There is no active program")]
    [InlineData("BSC-CSE,2028,1,1,CSE 1101,A,3,Theory,,", "2 First admission year: The curriculum from 2028")]
    [InlineData("BSC-CSE,2026,1,1,CSE 1101,A,3,Theory,,", "2 First admission year: BSC-CSE has version 1 from 2026 already")]
    [InlineData("BSC-CSE,2022,5,1,CSE 1101,A,3,Theory,,", "2 Year: This must be a whole number from 1 to 4")]
    [InlineData("BSC-CSE,2022,1,3,CSE 1101,A,3,Theory,,", "2 Semester: This must be a whole number from 1 to 2")]
    [InlineData("BSC-CSE,2022,1,1,,A,3,Theory,,", "2 Course code: This value is missing")]
    [InlineData("BSC-CSE,2022,1,1,CSE 1101,A,1.25,Theory,,", "2 Credits: The credits must be more than 0")]
    [InlineData("BSC-CSE,2022,1,1,CSE 1101,A,3,Viva,,", "2 Mark scheme: The department has no active mark scheme with this name. Use one of these: Theory, Project or thesis")]
    [InlineData("BSC-CSE,2022,1,1,CSE 1101,A,3,Theory,2,", "2 Semesters: Only a project or thesis")]
    [InlineData("BSC-CSE,2022,1,1,CSE 1101,A,3,Theory,,CSE 9", "2 Prerequisites: CSE 9 is not a course of this curriculum")]
    [InlineData("BSC-CSE,2022,1,1,CSE 1101,A,3,Theory,,\nBSC-CSE,2022,1,1,CSE 1102,B,3,Theory,,CSE 1101", "3 Prerequisites: CSE 1101 is not finished")]
    [InlineData("BSC-CSE,2022,1,1,CSE 1101,A,3,Theory,,\nBSC-CSE,2022,1,2,cse 1101,B,3,Theory,,", "3 Course code: This curriculum has the course in row 2 already")]
    public async Task FRSEC14_A_wrong_curriculum_row_is_reported(string rows, string expected)
    {
        Approved(1, 2026);

        Assert.StartsWith(expected, await ErrorAsync("Curriculum", CurriculumHead + rows), StringComparison.Ordinal);
        Assert.Single(_versions);
    }

    [Fact]
    public async Task BR05_A_forgotten_curriculum_is_refused_once_its_batches_exist()
    {
        Approved(11, 2020);
        _batches.Add(new Batch { Id = 1, ProgramId = 1, AdmissionYear = 2024, CurriculumVersionId = 11 });

        Assert.StartsWith("2 First admission year: The batch of 2024 has been made already",
            await ErrorAsync("Curriculum", CurriculumHead + "BSC-CSE,2023,1,1,CSE 1101,A,3,Theory,,"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task FRSEC14_Batches_follow_the_curriculum_in_force_at_their_admission()
    {
        Approved(11, 2020);
        Approved(12, 2024);

        var import = await ImportAsync("Batch", BatchHead + "BSC-CSE,2023,2020,110\nBSC-CSE,2024,2024,120");

        Assert.Equal([(2023, 11, 110), (2024, 12, 120)], _batches.Select(b => ((int)b.AdmissionYear, b.CurriculumVersionId, (int)b.Seats)));
        Assert.All(_batches, b => Assert.Equal((import, 1), (b.ImportBatch, b.IntakeNo)));
        _programRepository.Received(1).Update(_programs[0]); // a curriculum approved at the same moment conflicts
    }

    [Theory]
    [InlineData("BSC-CSE,2020,2020,120", "2 Admission year: The batch of 2020 is past its 7 years")]
    [InlineData("BSC-CSE,2028,2020,120", "2 Admission year: The batch of 2028 is not admitted yet")]
    [InlineData("BSC-CSE,2025,2020,120", "2 Admission year: BSC-CSE has a batch of 2025 already")]
    [InlineData("BSC-CSE,2023,2021,120", "2 Curriculum from: The curriculum in force for the batch of 2023 is the one from 2020")]
    [InlineData("BSC-CSE,2024,2020,120", "2 Curriculum from: The imported curriculum of BSC-CSE from 2024 is still a draft")]
    [InlineData("BBA,2024,2020,120", "2 Curriculum from: BBA has no approved curriculum")]
    [InlineData("BSC-CSE,2023,2020,1000", "2 Seats: This must be a whole number from 1 to 999")]
    [InlineData("BSC-CSE,2023,2020,120\nBSC-CSE,2023,2020,120", "3 Admission year: Row 2 is the batch of 2023")]
    public async Task FRSEC14_A_wrong_batch_row_is_reported(string rows, string expected)
    {
        Approved(11, 2020);
        _versions.Add(new CurriculumVersion { Id = 12, ProgramId = 1, VersionNo = 2, EffectiveFromYear = 2024, ImportBatchId = 5 });
        _batches.Add(new Batch { Id = 1, ProgramId = 1, AdmissionYear = 2025 });

        Assert.StartsWith(expected, await ErrorAsync("Batch", BatchHead + rows), StringComparison.Ordinal);
        Assert.Single(_batches);
    }

    [Theory]
    [InlineData("BSC-CSE,2022,A,40,1,40", "2 Admission year: BSC-CSE has no batch of 2022")]
    [InlineData("BSC-CSE,2025,D,40,1,40", "2 Admission year: The batch of 2025 of BSC-CSE was made in the system")]
    [InlineData("BSC-CSE,2024,a,40,41,80", "2 Section: The batch has a section A already.")]
    [InlineData("BSC-CSE,2024,B,40,40,80", "2 First roll: Section A takes the rolls 1–40 already")]
    [InlineData("BSC-CSE,2024,B,40,41,86", "2 Last roll: Rolls 41–86 are 46 students")]
    [InlineData("BSC-CSE,2024,Section number 2,40,41,80", "2 Section: The name of a section")]
    [InlineData("BSC-CSE,2024,B,40,41,80\nBSC-CSE,2024,C,40,80,119", "3 First roll: Section B (row 2) takes the rolls 41–80 already")]
    public async Task BR03_A_wrong_section_row_is_reported(string rows, string expected)
    {
        _batches.Add(new Batch { Id = 1, ProgramId = 1, AdmissionYear = 2024, ImportBatchId = 5 });
        _batches.Add(new Batch { Id = 2, ProgramId = 1, AdmissionYear = 2025 });
        _sections.Add(new Section { Id = 1, BatchId = 1, Name = "A", Capacity = 40, RollFrom = 1, RollTo = 40 });

        Assert.StartsWith(expected, await ErrorAsync("Section", SectionHead + rows), StringComparison.Ordinal);
        Assert.Single(_sections);
    }

    [Fact]
    public async Task FRSEC14_The_running_batches_are_compared_after_the_three_imports()
    {
        await ImportAsync("Curriculum", CurriculumHead + "BSC-CSE,2020,1,1,CSE 1101,Programming,3,Theory,,");
        Assert.Equal(("BSC-CSE", 2020), (await _service.ReconcileAsync(Token)).Waiting.Select(w => (w.ProgramCode, w.EffectiveFromYear)).Single());
        Approve();
        await ImportAsync("Batch", BatchHead + "BSC-CSE,2023,2020,80\nBSC-CSE,2024,2020,120\nBSC-CSE,2025,2020,120");
        await ImportAsync("Section", SectionHead + "BSC-CSE,2023,A,40,1,40\nBSC-CSE,2023,B,40,41,80\nBSC-CSE,2024,A,40,1,40");
        _batchRepository.Received(1).Update(_batches[0]); // two imports of sections at the same moment conflict

        var result = await _service.ReconcileAsync(Token);

        Assert.Equal((3, 3, 320), (result.BatchCount, result.SectionCount, result.SeatCount));
        Assert.Empty(result.Waiting);
        Assert.Equal(14, result.Batches.Count); // 2021 to 2027 of two programs
        var cse = result.Batches.Where(b => b.ProgramCode == "BSC-CSE").ToDictionary(b => b.AdmissionYear);
        Assert.Equal(["No batch", "To check", "To check", "Complete"], [cse[2026].Status, cse[2025].Status, cse[2024].Status, cse[2023].Status]);
        Assert.Contains("no sections", Assert.Single(cse[2025].Problems), StringComparison.Ordinal);
        Assert.Contains("41–120", Assert.Single(cse[2024].Problems), StringComparison.Ordinal);
    }

    [Fact]
    public async Task SR24_Data_that_changed_after_the_check_stops_the_whole_import()
    {
        Approved(11, 2020);
        var import = await UploadAsync("Batch", BatchHead + "BSC-CSE,2023,2020,120\nBSC-CSE,2024,2020,120");
        _batches.Add(new Batch { Id = 1, ProgramId = 1, AdmissionYear = 2024 });

        Assert.False(await RunAsync(import));

        Assert.Single(_batches);
        Assert.Equal((ImportStatus.Rejected, null, 3), (import.Status, import.ImportedAt, Assert.Single(import.Errors).RowNo));
        Assert.Contains("errors", (await Assert.ThrowsAsync<BusinessRuleException>(() => RunAsync(import))).Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SR24_A_file_is_imported_once_and_only_as_it_was_shown()
    {
        Approved(11, 2020);
        var import = await UploadAsync("Batch", BatchHead + "BSC-CSE,2023,2020,120");

        await Assert.ThrowsAsync<ConcurrencyException>(() => _service.RunAsync(import.Id, "AAAA", Token));
        Assert.True(await RunAsync(import));
        Assert.Contains("imported already", (await Assert.ThrowsAsync<BusinessRuleException>(() => RunAsync(import))).Message, StringComparison.Ordinal);
        Assert.Single(_batches);
    }

    [Fact]
    public async Task SR12_A_second_run_that_starts_before_the_first_is_saved_changes_nothing()
    {
        Approved(11, 2020);
        var import = await UploadAsync("Batch", BatchHead + "BSC-CSE,2023,2020,120");
        var shown = Convert.ToBase64String(import.RowVersion);
        _documents.OpenAsync(Arg.Any<int>(), Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(call =>
        {
            (import.Status, import.RowVersion) = (ImportStatus.Imported, [9]); // the first run is saved meanwhile
            return new FileDownload("x.csv", "text/csv", _files[call.Arg<int>()].Content);
        });

        await Assert.ThrowsAsync<ConcurrencyException>(() => _service.RunAsync(import.Id, shown, Token));

        Assert.Equal(ImportStatus.Imported, import.Status);
        Assert.Empty(_batches);
    }

    [Fact]
    public async Task FRSEC07_The_rows_of_a_file_are_logged_as_one_entry()
    {
        Approved(11, 2020);
        var import = await UploadAsync("Batch", BatchHead + "BSC-CSE,2023,2020,120");
        var skipped = false;
        _unitOfWork.When(u => u.SaveChangesAsync(Arg.Any<CancellationToken>())).Do(_ => skipped = _auditContext.SkipsNewRows);

        Assert.True(await RunAsync(import));

        Assert.True(skipped);
        Assert.False(_auditContext.SkipsNewRows);
    }

    [Fact]
    public async Task SR18_A_file_that_is_no_such_table_is_not_stored()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => UploadAsync("Batch", SectionHead + "BSC-CSE,2024,A,40,1,40"));
        await Assert.ThrowsAsync<NotFoundException>(() => UploadAsync("Student", BatchHead + "BSC-CSE,2024,2020,120"));

        Assert.Empty(_imports);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SR18_A_very_long_error_report_ends_with_the_number_of_the_others()
    {
        var import = await UploadAsync("Batch", BatchHead + string.Concat(Enumerable.Repeat("LLB,2024,2020,120\n", ImportService.MaxErrors + 7)));

        Assert.Equal(ImportService.MaxErrors + 1, import.Errors.Count);
        Assert.Contains("7 more errors", import.Errors.Last().Message, StringComparison.Ordinal);
    }
}
