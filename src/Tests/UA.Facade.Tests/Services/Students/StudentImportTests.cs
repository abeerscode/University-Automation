using NSubstitute;
using NSubstitute.ExceptionExtensions;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Entities.Finance;
using UA.Entities.Students;
using UA.Entities.Students.Enums;
using UA.Facade.DTO.Common;
using UA.Facade.Implementation.Students;
using UA.Facade.Interface.Common;
using UA.Facade.Rules.Administration;
using UA.Facade.Tests.Fakes;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;

namespace UA.Facade.Tests.Services.Students;

/// <summary>IMPORT-2, the students. Today is 10 January 2027. CSE has the code 01 and the batches of 2024 and 2025.</summary>
public class StudentImportTests
{
    private const int Cse = 1;
    private const int StudentRole = 2;
    private static readonly string[] Required = ["Student ID", "Batch", "Section", "Name in English", "Father's name", "Mother's name",
        "Date of birth", "Gender", "Admission date", "Earlier readmissions", "Status"];

    private readonly List<Student> _students = [];
    private readonly List<StudentStatusHistory> _statuses = [];
    private readonly List<StudentPlacement> _placements = [];
    private readonly List<UserAccount> _accounts = [new() { Id = 1, UserName = "24101009" }];
    private readonly List<Section> _sections =
    [
        new() { Id = 11, BatchId = 1, Name = "A", Capacity = 2 }, new() { Id = 12, BatchId = 1, Name = "B", Capacity = 40 }, new() { Id = 21, BatchId = 2, Name = "A", Capacity = 40 }
    ];

    private readonly List<Batch> _batches = [new() { Id = 1, ProgramId = 1, AdmissionYear = 2024 }, new() { Id = 2, ProgramId = 1, AdmissionYear = 2025 }, new() { Id = 3, ProgramId = 2, AdmissionYear = 2024 }];
    private readonly IRepository<Batch> _batchRepository;
    private readonly IApprovalReferenceService _approvals = Substitute.For<IApprovalReferenceService>();
    private readonly StudentImport _import;

    public StudentImportTests()
    {
        var parameters = Substitute.For<IConfigurationParameterService>();
        parameters.GetIntAsync(ParameterCodes.SectionOverflowTolerance, Cse, null, Token).Returns(1);
        parameters.GetIntAsync(ParameterCodes.ReadmissionsAllowed, Cse, null, Token).Returns(2);
        _batchRepository = _batches.AsRepository();
        _import = new StudentImport(_students.AsRepository(), _statuses.AsRepository(), _placements.AsRepository(), _accounts.AsRepository(),
            new List<Role> { new() { Id = StudentRole, Code = Roles.Student } }.AsRepository(), _batchRepository, _sections.AsRepository(),
            new List<Program> { new() { Id = 1, DepartmentId = Cse, Code = "BSC-CSE" }, new() { Id = 2, DepartmentId = 2, Code = "BBA" } }.AsRepository(),
            new List<Department> { new() { Id = Cse, IdCode = "01" }, new() { Id = 2, IdCode = "02" } }.AsRepository(), parameters, _approvals,
            new List<LedgerAccount>().AsRepository(), new FixedClock());
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static Dictionary<string, string> Row(string id, params (string Column, string Value)[] changes)
    {
        var row = new Dictionary<string, string>
        {
            ["Student ID"] = id, ["Batch"] = "2024", ["Section"] = "B", ["Name in English"] = "Tahsin Ahmed", ["Father's name"] = "Kamal Ahmed",
            ["Mother's name"] = "Salma Begum", ["Date of birth"] = "2005-03-14", ["Gender"] = "Male", ["Admission date"] = "2024-01-08",
            ["Earlier readmissions"] = "0", ["Status"] = "Active"
        };
        foreach (var (column, value) in changes)
            row[column] = value;
        return row;
    }

    private async Task<(IReadOnlyList<ImportProblem> Problems, Func<ImportBatch, Task> Add)> CheckAsync(params Dictionary<string, string>[] rows)
    {
        var headings = _import.Columns.Select(c => c.Heading).ToList();
        var file = new List<ImportFileRow> { new(1, headings) };
        file.AddRange(rows.Select((row, index) => new ImportFileRow(index + 2, [.. headings.Select(h => row.GetValueOrDefault(h, ""))])));
        var read = ImportTable.Read(file, _import.Columns, 1500);
        var add = await _import.CheckAsync(read, Token);
        return ([.. read.SelectMany(r => r.Problems)], add);
    }

    private async Task<string> ProblemAsync(params Dictionary<string, string>[] rows)
    {
        var problem = Assert.Single((await CheckAsync(rows)).Problems);
        return $"{problem.RowNo} {problem.Column}: {problem.Message}";
    }

    [Fact]
    public void FRSEC14_The_file_needs_only_what_the_paper_files_surely_have_and_has_no_column_for_the_NID()
    {
        Assert.Equal(Required, _import.Columns.Where(c => c.IsRequired).Select(c => c.Heading));
        Assert.DoesNotContain(_import.Columns, c => (c.Heading + c.Help).Contains("NID") || c.Heading.Contains("registration", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task FRSEC14_A_student_comes_with_account_role_status_and_placement()
    {
        var (problems, add) = await CheckAsync(Row("24101041", ("Email", "tahsin@example.com"), ("Blood group", "b+"), ("Name in Bangla", "তাহসিন আহমেদ")));
        Assert.Empty(problems);
        var file = new ImportBatch();
        await add(file);

        var student = Assert.Single(_students);
        Assert.Equal(("24101041", 1, 12, StudentStatus.Active, (byte)0), (student.StudentId, student.AdmissionBatchId, student.SectionId, student.Status, student.EarlierReadmissions));
        Assert.Equal(("Bangladeshi", "B+", "তাহসিন আহমেদ"), (student.Nationality, student.BloodGroup, student.NameBangla));
        Assert.Same(file, student.ImportBatch);
        Assert.Equal(("24101041", "Tahsin Ahmed", "tahsin@example.com", UserAccountStatus.Active, null),
            (student.UserAccount.UserName, student.UserAccount.DisplayName, student.UserAccount.Email, student.UserAccount.Status, student.UserAccount.PasswordHash));
        Assert.Equal((StudentRole, new DateOnly(2027, 1, 10)), student.UserAccount.Roles.Select(r => (r.RoleId, r.StartDate)).Single());
        var status = Assert.Single(_statuses);
        Assert.Equal((null, StudentStatus.Active, new DateOnly(2024, 1, 8), null), (status.OldStatus, status.NewStatus, status.EffectiveDate, status.ApprovalRecordId));
        var placement = Assert.Single(_placements);
        Assert.Equal((12, PlacementCause.Migration, new DateOnly(2024, 1, 8)), (placement.SectionId, placement.Cause, placement.StartDate));
        _batchRepository.Received(1).Update(_batches[0]); // SR-12: two imports at the same moment conflict
    }

    [Fact]
    public async Task BR04_The_ID_keeps_the_admission_batch_after_a_readmission()
    {
        var (problems, add) = await CheckAsync(Row("24101041", ("Batch", "2025"), ("Section", "a"), ("Earlier readmissions", "1"), ("Joined the batch on", "2025-01-05")));
        Assert.Empty(problems);
        await add(new ImportBatch());

        Assert.Equal((1, 21), (_students[0].AdmissionBatchId, _students[0].SectionId));
        Assert.Equal(new DateOnly(2025, 1, 5), _placements[0].StartDate);
    }

    [Fact]
    public async Task BR41_A_suspended_student_comes_with_the_approval_and_the_return()
    {
        _approvals.RequireAsync("REG-STAT-2026-0001", ApprovalTypeCodes.StudentStatusChange, Cse, null, Token).Returns(77);
        var (problems, add) = await CheckAsync(Row("24101041", ("Status", "Suspended"), ("Status since", "2026-07-01"), ("Approval reference", "REG-STAT-2026-0001"),
            ("Suspended until", "2027-06-30"), ("Return year", "2027"), ("Return semester", "2")));
        Assert.Empty(problems);
        await add(new ImportBatch());

        var status = _statuses[0];
        Assert.Equal((77, new DateOnly(2027, 6, 30), (short)2027, (byte)2, new DateOnly(2026, 7, 1)),
            (status.ApprovalRecordId, status.SuspendedUntil, status.ReturnYear, status.ReturnSemester, status.EffectiveDate));
    }

    [Fact]
    public async Task BR41_An_unknown_approval_is_reported_at_every_row_and_searched_once()
    {
        _approvals.RequireAsync("X", ApprovalTypeCodes.StudentStatusChange, Cse, null, Token).ThrowsAsync(new BusinessRuleException("BR-41", "No such record."));
        var withdrawn = new[] { ("Status", "Withdrawn"), ("Status since", "2026-07-01"), ("Approval reference", "X") };

        var (problems, _) = await CheckAsync(Row("24101041", withdrawn), Row("24101042", withdrawn));

        Assert.Equal([(2, "Approval reference", "No such record."), (3, "Approval reference", "No such record.")], problems.Select(p => (p.RowNo, p.Column, p.Message)));
        await _approvals.ReceivedWithAnyArgs(1).RequireAsync(default!, default!, default, default, Token);
    }

    [Fact]
    public async Task BR03_A_section_takes_its_capacity_and_the_tolerance_without_those_who_left()
    {
        _students.AddRange([new() { StudentId = "1", EarlierReadmissions = 0, Gender = Gender.Male, SectionId = 11, Status = StudentStatus.Active },
            new() { StudentId = "2", EarlierReadmissions = 0, Gender = Gender.Male, SectionId = 11, Status = StudentStatus.Withdrawn }]);
        Dictionary<string, string>[] rows = [Row("24101001", ("Section", "A")), Row("24101002", ("Section", "A")), Row("24101003", ("Section", "A"))];

        Assert.Empty((await CheckAsync(rows[0], rows[1])).Problems);
        Assert.StartsWith("4 Section: Section A is full: it holds at most 3 students", await ProblemAsync(rows));
    }

    [Theory]
    [InlineData("Student ID", "2410104", "8 digits")]
    [InlineData("Student ID", "24101009", "in the system already")]
    [InlineData("Student ID", "23101041", "no batch of 2023")]
    [InlineData("Student ID", "24201041", "no batch of 2024, intake 2")]
    [InlineData("Student ID", "24901041", "no batch of 2024, intake 9")]
    [InlineData("Student ID", "24109041", "department with the code 09")]
    [InlineData("Student ID", "", "missing")]
    [InlineData("Batch", "2026", "no batch of 2026")]
    [InlineData("Section", "C", "Its sections are: A, B")]
    [InlineData("Date of birth", "14/03/2005", "year-month-day")]
    [InlineData("Date of birth", "2024-01-08", "before the admission")]
    [InlineData("Gender", "M", "Male, Female, Other")]
    [InlineData("Status", "Gone", "one of these")]
    [InlineData("Blood group", "C+", "no blood group")]
    [InlineData("Email", "tahsin", "email address")]
    [InlineData("Mobile", "none", "mobile number")]
    [InlineData("Earlier readmissions", "", "missing")]
    public async Task SR18_A_wrong_value_is_reported_once_at_its_column(string column, string value, string expected)
    {
        var problem = await ProblemAsync(Row("24101041", (column, value)));

        Assert.StartsWith($"2 {column}: ", problem);
        Assert.Contains(expected, problem);
    }

    [Fact]
    public async Task SR18_The_same_student_twice_is_reported_at_the_second_row() =>
        Assert.StartsWith("3 Student ID: Row 2 has this student already", await ProblemAsync(Row("24101041"), Row("24101041")));
}
