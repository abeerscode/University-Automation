using NSubstitute;
using NSubstitute.ExceptionExtensions;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Facade.DTO.Academics;
using UA.Facade.DTO.Administration;
using UA.Facade.Implementation.Academics;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Tests.Fakes;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;

namespace UA.Facade.Tests.Services.Academics;

public class BatchServiceTests
{
    private const int Cse = 1;
    private const int Bba = 2;

    private readonly List<Batch> _batches = [];
    private readonly List<Program> _programs;
    private readonly List<CurriculumVersion> _versions = [];
    private readonly IRepository<Program> _programRepository;
    private readonly IRepository<CurriculumVersion> _versionRepository;
    private readonly IConfigurationParameterService _parameters = Substitute.For<IConfigurationParameterService>();
    private readonly IAccessService _access = Substitute.For<IAccessService>();
    private readonly FixedClock _clock = new() { Now = new(2026, 12, 26, 9, 0, 0, TimeSpan.FromHours(6)) };
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly BatchService _service;

    public BatchServiceTests()
    {
        _programs = [Program(1, Cse, "CSE", "BSC-CSE"), Program(2, Bba, "BBA", "BBA")];
        AddVersion(11, 1, 1, 2025);
        AddVersion(12, 1, 2, 2027);
        AddVersion(13, 1, 3, 2027, CurriculumStatus.Draft);
        AddVersion(21, 2, 1, 2025);
        _parameters.GetIntAsync(ParameterCodes.SeatsPerIntake, Arg.Any<int?>(), Arg.Any<DateOnly?>(), Arg.Any<CancellationToken>()).Returns(120);
        _parameters.GetIntAsync(ParameterCodes.SectionSize, Arg.Any<int?>(), Arg.Any<DateOnly?>(), Arg.Any<CancellationToken>()).Returns(40);
        _parameters.GetIntAsync(ParameterCodes.SeatsPerIntake, Bba, new DateOnly(2027, 1, 1), Arg.Any<CancellationToken>()).Returns(90);
        _access.RequireAsync(Permissions.BatchView, Arg.Any<CancellationToken>()).Returns(new AccessScopeDto(true, [], [Roles.Registrar]));
        _programRepository = _programs.AsRepository();
        _versionRepository = _versions.AsRepository();
        _service = new BatchService(_batches.AsRepository(), _programRepository, _versionRepository, _parameters, _access, _clock, _unitOfWork);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static Program Program(int id, int departmentId, string departmentCode, string code) => new()
    {
        Id = id, DepartmentId = departmentId, Department = new Department { Id = departmentId, Code = departmentCode }, Code = code, Name = code
    };

    private void AddVersion(int id, int programId, int no, short year, CurriculumStatus status = CurriculumStatus.Approved) => _versions.Add(new CurriculumVersion
    {
        Id = id, ProgramId = programId, VersionNo = no, EffectiveFromYear = year, Status = status
    });

    /// <summary>As the Registrar does: looks at the plan and makes what it shows.</summary>
    private async Task<int> CreateAsync(int year) => await _service.CreateAsync(
        year, [.. (await _service.GetPlanAsync(year, Token)).Select(p => p.Stamp).OfType<string>()], Token);

    /// <summary>What the database fills in when the batches are read again.</summary>
    private void Load()
    {
        foreach (var batch in _batches)
        {
            batch.Program = _programs.Single(p => p.Id == batch.ProgramId);
            batch.CurriculumVersion = _versions.Single(v => v.Id == batch.CurriculumVersionId);
        }
    }

    [Fact]
    public async Task BR05_A_batch_waits_for_an_imported_curriculum_that_is_still_a_draft()
    {
        _clock.Now = new(2027, 1, 2, 9, 0, 0, TimeSpan.FromHours(6));
        AddVersion(22, 2, 2, 2026, CurriculumStatus.Draft);
        _versions[^1].ImportBatchId = 5;

        var result = await _service.CreateDueAsync(Token);

        Assert.Equal((1, 1), (result.Made, _batches.Single().ProgramId));
        Assert.Contains("BBA: The imported curriculum from 2026 is still a draft", Assert.Single(result.Problems), StringComparison.Ordinal);
    }

    [Fact]
    public async Task FRACA06_Every_program_gets_its_batch_with_the_values_of_its_year()
    {
        Assert.Equal(2, await CreateAsync(2027));

        var (cse, bba) = (_batches.Single(b => b.ProgramId == 1), _batches.Single(b => b.ProgramId == 2));
        Assert.Equal((2027, 1, 12, 120), (cse.AdmissionYear, cse.IntakeNo, cse.CurriculumVersionId, cse.Seats)); // not the draft
        Assert.Equal(["A", "B", "C"], cse.Sections.Select(s => s.Name));
        Assert.Equal((40, 81, 120), cse.Sections.Select(s => (s.Capacity, s.RollFrom, s.RollTo)).Last());
        Assert.Equal((21, 90, 3), (bba.CurriculumVersionId, bba.Seats, bba.Sections.Count));
        Assert.Equal((81, 90), bba.Sections.Select(s => (s.RollFrom, s.RollTo)).Last());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task FRACA06_A_second_run_makes_only_what_is_missing()
    {
        _versions.Single(v => v.Id == 21).Status = CurriculumStatus.Draft;
        Assert.Equal(1, await CreateAsync(2027));
        Load();

        var refused = await Assert.ThrowsAsync<BusinessRuleException>(() => CreateAsync(2027));
        Assert.Contains("BBA: No curriculum version is approved", refused.Message, StringComparison.Ordinal);
        Assert.Equal([(true, true), (false, false)],
            (await _service.GetPlanAsync(2027, Token)).OrderBy(p => p.ProgramCode == "BBA").Select(p => (p.IsMade, p.Problem is null)));

        _versions.Single(v => v.Id == 21).Status = CurriculumStatus.Approved;
        Assert.Equal(1, await CreateAsync(2027));
        Load();
        Assert.Contains("already", (await Assert.ThrowsAsync<BusinessRuleException>(() => CreateAsync(2027))).Message, StringComparison.Ordinal);
        Assert.Equal(2, _batches.Count);
    }

    [Theory]
    [InlineData(2025)]
    [InlineData(2028)]
    public async Task FRACA06_Other_years_are_refused(int year)
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => CreateAsync(year));
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.GetPlanAsync(year, Token));
    }

    [Fact]
    public async Task FRACA06_Impossible_parameters_are_explained()
    {
        _parameters.GetIntAsync(ParameterCodes.SeatsPerIntake, Cse, Arg.Any<DateOnly?>(), Arg.Any<CancellationToken>()).Returns(1000);

        Assert.Contains("3 digits", (await _service.GetPlanAsync(2027, Token)).Single(p => p.ProgramCode == "BSC-CSE").Problem, StringComparison.Ordinal);
        Assert.Equal(1, await CreateAsync(2027));
    }

    [Fact]
    public async Task FRACA06_The_job_makes_the_batches_in_January_only()
    {
        Assert.Equal(0, (await _service.CreateDueAsync(Token)).Made); // 26 December
        Assert.Empty(_batches);

        _clock.Now = new(2027, 1, 1, 0, 5, 0, TimeSpan.FromHours(6));
        _versions.Single(v => v.Id == 21).Status = CurriculumStatus.Withdrawn;
        var result = await _service.CreateDueAsync(Token);
        Assert.Equal((1, 2027), (result.Made, _batches.Single().AdmissionYear));
        Assert.StartsWith("BBA: ", Assert.Single(result.Problems), StringComparison.Ordinal);
    }

    [Fact]
    public async Task FRACA06_Values_that_changed_after_the_Registrar_saw_them_are_not_fixed()
    {
        var stamps = (await _service.GetPlanAsync(2027, Token)).Select(p => p.Stamp!).ToList();
        _parameters.GetIntAsync(ParameterCodes.SectionSize, Cse, Arg.Any<DateOnly?>(), Arg.Any<CancellationToken>()).Returns(50); // also 3 sections

        Assert.Contains("changed", (await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CreateAsync(2027, stamps, Token))).Message, StringComparison.Ordinal);
        Assert.Empty(_batches);
        Assert.Equal(2, await CreateAsync(2027));
    }

    [Fact]
    public async Task SR12_Making_a_batch_writes_its_program_so_that_a_curriculum_or_parameter_change_conflicts()
    {
        var stamps = (await _service.GetPlanAsync(2027, Token)).Select(p => p.Stamp!).ToList();
        _versionRepository.ClearReceivedCalls();
        _programRepository.ClearReceivedCalls();
        var isReadTooLate = false;
        _programRepository.When(r => r.Query()).Do(_ => isReadTooLate |= _versionRepository.ReceivedCalls().Any());

        await _service.CreateAsync(2027, stamps, Token);

        Assert.False(isReadTooLate);

        _programRepository.Received(1).Update(_programs[0]);
        _programRepository.Received(1).Update(_programs[1]);
    }

    [Fact]
    public async Task FRACA06_A_batch_shows_its_semester_curriculum_and_sections()
    {
        await CreateAsync(2026);
        Load();

        var row = (await _service.SearchAsync(new BatchSearchRequest(Cse, 2026, 1), Token)).Items.Single();
        Assert.Equal(("BSC-CSE", 1, 2, 3, 1), (row.ProgramCode, row.YearNo, row.SemesterNo, row.SectionCount, row.CurriculumVersionNo));
        Assert.Equal([1, 41, 81], (await _service.GetAsync(row.Id, Token)).Sections.Select(s => s.RollFrom));
        await Assert.ThrowsAsync<NotFoundException>(() => _service.GetAsync(99, Token));
    }

    [Fact]
    public async Task SR04_A_department_sees_only_its_batches_and_only_the_Registrar_makes_them()
    {
        await CreateAsync(2027);
        Load();
        _access.RequireAsync(Permissions.BatchView, Arg.Any<CancellationToken>()).Returns(new AccessScopeDto(false, [Bba], [Roles.DepartmentChairman]));
        _access.RequireForAsync(Permissions.BatchManage, null, Arg.Any<CancellationToken>()).ThrowsAsync(new AccessDeniedException("No."));

        Assert.Equal(["BBA"], (await _service.SearchAsync(new BatchSearchRequest(null, null, 1), Token)).Items.Select(b => b.ProgramCode));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.GetAsync(_batches.Single(b => b.ProgramId == 1).Id, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => CreateAsync(2027));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.GetPlanAsync(2027, Token));
    }
}
