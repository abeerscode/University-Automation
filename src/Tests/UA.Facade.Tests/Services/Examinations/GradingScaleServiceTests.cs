using NSubstitute;
using UA.Entities.Academics;
using UA.Entities.Administration;
using UA.Entities.Examinations;
using UA.Facade.DTO.Examinations;
using UA.Facade.Implementation.Examinations;
using UA.Facade.Tests.Fakes;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using static UA.Facade.Tests.Fakes.Campus;

namespace UA.Facade.Tests.Services.Examinations;

/// <summary>FR-EXM-26, BR-18, SR-03: a changed grading scale is a new version from the next semester.</summary>
public class GradingScaleServiceTests
{
    private readonly Campus _campus = new();
    private readonly List<GradingScale> _scales = [];
    private readonly GradingScaleService _service;

    public GradingScaleServiceTests()
    {
        var first = new GradingScale { Id = 1, DepartmentId = Cse, Department = _campus.Program.Department, VersionNo = 1, EffectiveFrom = new(2020, 1, 1) };
        foreach (var line in Scale(80))
            first.Grades.Add(new GradingScaleGrade { LetterGrade = line.Letter, GradePoint = line.Point, LowerBound = line.LowerBound });
        _scales.Add(first);
        _campus.Saving = () => _scales.ForEach(s => s.Department = _campus.Program.Department);
        _campus.Allow(Permissions.GradingScaleManage);
        _campus.Approvals.RequireAsync("CSE-PAR-2027-0001", ApprovalTypeCodes.ParameterChange, Cse, null, Arg.Any<CancellationToken>()).Returns(31);
        _service = new GradingScaleService(_scales.AsRepository(), new List<UserAccount>().AsRepository(), _campus.Approvals, _campus.Access, _campus.Clock, _campus.UnitOfWork);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static GradeLineDto[] Scale(decimal best) => [new("A+", 4, best), new("B", 3, 60), new("D", 2, 40), new("F", 0, 0)];

    private Task<DateOnly> ChangeAsync(decimal best, int version = 1, string reason = "Decision of the Academic Council", string? reference = "CSE-PAR-2027-0001") =>
        _service.ChangeAsync(new ChangeGradingScaleRequest(Cse, version, Scale(best), reason, reference), Token);

    [Fact]
    public async Task SR03_A_change_starts_with_the_next_semester_and_a_correction_replaces_it()
    {
        Assert.Equal(new DateOnly(2027, 7, 1), await ChangeAsync(85));
        await ChangeAsync(82, 2);

        Assert.Equal([(1, true, null), (2, false, 31), (3, true, 31)], _scales.Select(s => (s.VersionNo, s.IsCurrent, s.ApprovalRecordId)));
        Assert.Equal(["Upcoming", "Replaced", "In force"], Assert.Single(await _service.ListAsync(Token)).Versions.Select(v => v.State));
    }

    [Fact]
    public async Task FREXM26_A_change_needs_a_difference_a_reason_and_the_version_that_was_shown()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => ChangeAsync(80));
        await Assert.ThrowsAsync<BusinessRuleException>(() => ChangeAsync(85, reason: " "));
        await Assert.ThrowsAsync<BusinessRuleException>(() => ChangeAsync(50)); // A+ below B
        await ChangeAsync(85);
        await Assert.ThrowsAsync<ConcurrencyException>(() => ChangeAsync(90));
        Assert.Equal(2, _scales.Count);
    }

    [Fact]
    public async Task SR04_Only_the_Controller_changes_a_scale()
    {
        _campus.Allow();
        await Assert.ThrowsAsync<AccessDeniedException>(() => ChangeAsync(85));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.ListAsync(Token));
    }
}
