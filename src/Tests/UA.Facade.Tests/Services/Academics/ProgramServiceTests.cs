using NSubstitute;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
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

public class ProgramServiceTests
{
    private const int Cse = 1;
    private const int Bba = 2;
    private readonly List<Department> _departments =
    [
        new() { Id = Cse, Code = "CSE", IdCode = "01", Name = "Computer Science and Engineering" },
        new() { Id = Bba, Code = "BBA", IdCode = "02", Name = "Business Administration" },
        new() { Id = 3, Code = "OLD", IdCode = "09", Name = "Closed department", IsActive = false }
    ];
    private readonly List<Program> _programs =
    [
        new() { Id = 1, DepartmentId = Cse, Code = "BSC-CSE", Name = "B.Sc. (Engg.) in CSE", RowVersion = [1] },
        new() { Id = 2, DepartmentId = Cse, Code = "OLD-CSE", Name = "Old CSE degree", IsActive = false, RowVersion = [1] }
    ];
    private readonly IConfigurationParameterService _parameters = Substitute.For<IConfigurationParameterService>();
    private readonly IAccessService _access = Substitute.For<IAccessService>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly ProgramService _service;

    public ProgramServiceTests()
    {
        _parameters.GetIntAsync(ParameterCodes.SeatsPerIntake, Arg.Any<int?>(), Arg.Any<DateOnly?>(), Arg.Any<CancellationToken>()).Returns(120);
        _parameters.GetIntAsync(ParameterCodes.SectionSize, Arg.Any<int?>(), Arg.Any<DateOnly?>(), Arg.Any<CancellationToken>()).Returns(40);
        _parameters.GetDecimalAsync(ParameterCodes.SemesterCreditsMin, Arg.Any<int?>(), Arg.Any<DateOnly?>(), Arg.Any<CancellationToken>()).Returns(15m);
        _parameters.GetDecimalAsync(ParameterCodes.SemesterCreditsMax, Arg.Any<int?>(), Arg.Any<DateOnly?>(), Arg.Any<CancellationToken>()).Returns(25m);
        _parameters.GetDecimalAsync(ParameterCodes.ProgramCreditsMin, Arg.Any<int?>(), Arg.Any<DateOnly?>(), Arg.Any<CancellationToken>()).Returns(140m);
        _parameters.GetDecimalAsync(ParameterCodes.CollegiateThreshold, Arg.Any<int?>(), Arg.Any<DateOnly?>(), Arg.Any<CancellationToken>()).Returns(75m);
        _parameters.GetDecimalAsync(ParameterCodes.DisCollegiateThreshold, Arg.Any<int?>(), Arg.Any<DateOnly?>(), Arg.Any<CancellationToken>()).Returns(60m);
        _access.RequireAsync(Permissions.CurriculumView, Arg.Any<CancellationToken>()).Returns(new AccessScopeDto(true, [], [Roles.Registrar]));
        _access.IsAllowedAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>()).Returns(true);
        _access.RequireAsync(Permissions.ProgramManage, Arg.Any<CancellationToken>()).Returns(new AccessScopeDto(true, [], [Roles.Registrar]));
        _service = new ProgramService(_departments.AsRepository(), _programs.AsRepository(), _parameters, _access, _unitOfWork);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task FRACA01_Lists_active_departments_with_program_seats_sections_credits_and_thresholds()
    {
        _parameters.GetIntAsync(ParameterCodes.SeatsPerIntake, Bba, Arg.Any<DateOnly?>(), Arg.Any<CancellationToken>()).Returns(100);

        var list = await _service.ListAsync(Token);

        Assert.Equal(["BBA", "CSE"], list.Select(d => d.Code));
        var cse = list[1];
        Assert.Equal(("01", "BSC-CSE", 120, 40, 3), (cse.IdCode, cse.Program!.Code, cse.Seats, cse.SectionSize, cse.Sections));
        Assert.Equal((15m, 25m, 140m, 75m, 60m),
            (cse.SemesterCreditsMin, cse.SemesterCreditsMax, cse.ProgramCreditsMin, cse.CollegiateThreshold, cse.DisCollegiateThreshold));
        Assert.True(cse.CanManage);
        Assert.Null(list[0].Program);
        Assert.Equal((100, 3), (list[0].Seats, list[0].Sections));
    }

    [Fact]
    public async Task FRACA01_SR04_Department_reader_sees_only_own_department_and_cannot_change_it()
    {
        _access.RequireAsync(Permissions.CurriculumView, Arg.Any<CancellationToken>()).Returns(new AccessScopeDto(false, [Bba], [Roles.DepartmentChairman]));
        _access.IsAllowedAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>()).Returns(false);

        var list = await _service.ListAsync(Token);

        Assert.Equal("BBA", Assert.Single(list).Code);
        Assert.False(list[0].CanManage);
    }

    [Fact]
    public async Task FRACA01_SR04_List_is_refused_without_the_permission()
    {
        _access.RequireAsync(Permissions.CurriculumView, Arg.Any<CancellationToken>()).Returns<AccessScopeDto>(_ => throw new AccessDeniedException("No."));

        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.ListAsync(Token));
    }

    [Fact]
    public async Task FRACA01_SR04_Change_outside_the_scope_is_refused_and_nothing_is_saved()
    {
        _access.RequireForAsync(Permissions.ProgramManage, Bba, Arg.Any<CancellationToken>()).Returns(_ => throw new AccessDeniedException("No."));

        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.SaveAsync(new SaveProgramRequest(Bba, null, null, "BBA", "BBA degree"), Token));
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task FRACA01_Registrar_adds_the_program_of_a_department_that_has_none()
    {
        await _service.SaveAsync(new SaveProgramRequest(Bba, null, null, "  BBA ", " Bachelor of Business Administration (BBA) "), Token);

        var added = _programs.Single(p => p.DepartmentId == Bba);
        Assert.Equal(("BBA", "Bachelor of Business Administration (BBA)", true), (added.Code, added.Name, added.IsActive));
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task FRACA01_Registrar_changes_code_and_name_of_the_active_program()
    {
        await _service.SaveAsync(new SaveProgramRequest(Cse, 1, Convert.ToBase64String([1]), "BSC-CSE", "B.Sc. (Engineering) in CSE"), Token);

        Assert.Equal("B.Sc. (Engineering) in CSE", _programs[0].Name);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task FRACA01_A_change_made_in_another_window_is_detected()
    {
        await Assert.ThrowsAsync<ConcurrencyException>(() =>
            _service.SaveAsync(new SaveProgramRequest(Cse, 1, Convert.ToBase64String([9]), "BSC-CSE", "New name"), Token));
        Assert.Equal("B.Sc. (Engg.) in CSE", _programs[0].Name);
    }

    [Fact]
    public async Task FRACA01_A_second_active_program_for_a_department_is_refused()
    {
        await Assert.ThrowsAsync<ConcurrencyException>(() => _service.SaveAsync(new SaveProgramRequest(Cse, null, null, "BSC-CSE2", "Another"), Token));
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("OLD-CSE", "New program")]
    [InlineData("BBA", "Old CSE degree")]
    [InlineData("  ", "Bachelor of Business Administration")]
    [InlineData("BBA", "")]
    [InlineData("A-CODE-LONGER-THAN-20", "Bachelor of Business Administration")]
    public async Task FRACA01_Empty_too_long_or_used_code_and_name_are_refused(string code, string name)
    {
        var error = await Assert.ThrowsAsync<BusinessRuleException>(() => _service.SaveAsync(new SaveProgramRequest(Bba, null, null, code, name), Token));

        Assert.Equal("FR-ACA-01", error.RuleId);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task FRACA01_A_program_of_another_department_cannot_be_changed_through_this_one()
    {
        await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.SaveAsync(new SaveProgramRequest(Bba, 1, Convert.ToBase64String([1]), "BSC-CSE", "Moved"), Token));
    }
}
