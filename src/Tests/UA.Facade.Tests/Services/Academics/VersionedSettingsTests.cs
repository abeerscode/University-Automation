using NSubstitute;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Entities.Common;
using UA.Facade.DTO.Academics;
using UA.Facade.Implementation.Academics;
using UA.Facade.Interface.Common;
using UA.Facade.Tests.Fakes;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using static UA.Facade.Tests.Fakes.Campus;
using static UA.Facade.Tests.Fakes.TeachingCampus;

namespace UA.Facade.Tests.Services.Academics;

/// <summary>SR-03, BR-06, BR-12: class periods and attendance scales change with the next semester, and the version in force stays.</summary>
public class VersionedSettingsTests
{
    private static readonly TimeOnly[] Theory = [new(9, 0), new(10, 0), new(11, 0)];
    private static readonly TimeOnly[] Sessional = [new(9, 0), new(10, 30)];
    private static readonly DateOnly Next = new(2027, 7, 1);
    private static readonly ScaleBandDto[] Bands = [new(80, 10), new(0, 0)];

    private readonly TeachingCampus _teaching = new();
    private readonly ClassPeriodService _periods;
    private readonly AttendanceScaleService _scaleService;
    private readonly List<AttendanceScale> _scales = [new() { Id = 1, DepartmentId = Cse, VersionNo = 1, EffectiveFrom = new(2020, 1, 1), MaximumMarks = 10 }];

    public VersionedSettingsTests()
    {
        _scales[0].Bands.Add(new AttendanceScaleBand { LowerBound = 0, Marks = 0 });
        _teaching.Campus.Allow(Permissions.ClassPeriodManage, Permissions.AttendanceScaleManage);
        _periods = new ClassPeriodService(_teaching.PeriodSets.AsRepository(), _teaching.Slots.AsRepository(), Empty<UserAccount>(), _teaching.Campus.Access, _teaching.Campus.Clock,
            _teaching.Campus.UnitOfWork);
        _scaleService = new AttendanceScaleService(_scales.AsRepository(), Empty<UserAccount>(), _teaching.Campus.Access, _teaching.Campus.Clock, _teaching.Campus.UnitOfWork);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task SR03_New_periods_hold_from_the_next_semester()
    {
        Assert.Equal(Next, await _periods.SaveAsync(Cse, 1, Theory, Sessional, "A third period", Token));

        var set = _teaching.PeriodSets[1];
        Assert.Equal((2, Next, true, null), (set.VersionNo, set.EffectiveFrom, set.IsCurrent, set.SupersedesId));
        Assert.Equal(new TimeOnly(12, 0), set.Periods.Single(p => p.PeriodType == ClassPeriodType.Theory && p.PeriodNo == 3).EndTime);
        Assert.Equal(new TimeOnly(12, 0), set.Periods.Single(p => p.PeriodType == ClassPeriodType.Sessional && p.PeriodNo == 2).EndTime);
        Assert.Equal(1, ClassPeriodService.InForce(_teaching.PeriodSets, new(2027, 6, 30))!.VersionNo);
        Assert.Equal(2, ClassPeriodService.InForce(_teaching.PeriodSets, Next)!.VersionNo);
    }

    [Fact]
    public async Task SR03_A_second_change_before_the_semester_replaces_the_first()
    {
        await _periods.SaveAsync(Cse, 1, Theory, Sessional, "A third period", Token);
        await Assert.ThrowsAsync<ConcurrencyException>(() => _periods.SaveAsync(Cse, 1, Theory[..1], Sessional, "An old page", Token));
        await _periods.SaveAsync(Cse, 2, Theory[..1], Sessional, "Only one", Token);

        Assert.Equal([true, false, true], _teaching.PeriodSets.Select(s => s.IsCurrent));
        Assert.Equal(_teaching.PeriodSets[1].Id, _teaching.PeriodSets[2].SupersedesId);
        Assert.Equal(3, ClassPeriodService.InForce(_teaching.PeriodSets, Next)!.VersionNo);
    }

    [Fact]
    public async Task BR06_The_periods_are_checked()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => _periods.SaveAsync(Cse, 1, Theory[..2], Sessional, "Nothing changes", Token));
        await Assert.ThrowsAsync<BusinessRuleException>(() => _periods.SaveAsync(Cse, 1, Theory, Sessional, " ", Token));
        await Assert.ThrowsAsync<BusinessRuleException>(() => _periods.SaveAsync(Cse, 1, [new(9, 0), new(9, 30)], Sessional, "They overlap", Token));
        _teaching.Campus.Allow();
        await Assert.ThrowsAsync<AccessDeniedException>(() => _periods.SaveAsync(Cse, 1, Theory, Sessional, "Another department", Token));
        Assert.Single(_teaching.PeriodSets);
    }

    [Fact]
    public async Task FRACA11_Periods_that_the_coming_routine_uses_do_not_change()
    {
        _teaching.Campus.Clock.Now = At(2026, 12, 30); // the next semester is the one with the routine
        var slot = _teaching.AddSlot(_teaching.AddRoutine(_teaching.Campus.SectionA, null), _teaching.Theory, Sultana, DayOfWeek.Monday);

        var problem = await Assert.ThrowsAsync<BusinessRuleException>(() => _periods.SaveAsync(Cse, 1, Theory, Sessional, "A third period", Token));
        Assert.Contains("CSE-2101, batch 2026, section A, Monday", problem.Message);
        slot.CancelledAt = At(2026, 12, 30);
        Assert.Equal(new DateOnly(2027, 1, 1), await _periods.SaveAsync(Cse, 1, Theory, Sessional, "A third period", Token));
    }

    [Fact]
    public async Task BR12_A_new_scale_holds_from_the_next_semester()
    {
        Assert.Equal(Next, await _scaleService.SaveAsync(Cse, 1, 10, Bands, "Decision of the academic council", Token));
        Assert.Equal((2, true, 2), (_scales[1].VersionNo, _scales[0].IsCurrent, _scales[1].Bands.Count));

        await Assert.ThrowsAsync<ConcurrencyException>(() => _scaleService.SaveAsync(Cse, 1, 10, [new(0, 1)], "An old page", Token));
        await Assert.ThrowsAsync<BusinessRuleException>(() => _scaleService.SaveAsync(Cse, 2, 10, Bands, "Nothing changes", Token));
        await Assert.ThrowsAsync<BusinessRuleException>(() => _scaleService.SaveAsync(Cse, 2, 10, [new(60, 5)], "Nothing below 60", Token));
        await Assert.ThrowsAsync<BusinessRuleException>(() => _scaleService.SaveAsync(Cse, 2, 10, [new(0, 1)], "", Token));
        await _scaleService.SaveAsync(Cse, 2, 10, [new(0, 1)], "Corrected", Token);
        Assert.Equal([true, false, true], _scales.Select(s => s.IsCurrent));
    }
}

/// <summary>FR-ACA-08, SR-07, SR-15: the job that opens the registration for every active student.</summary>
public class RegistrationOpeningServiceTests
{
    private readonly Campus _campus = new();
    private readonly List<BackgroundJob> _jobs = [];
    private readonly RegistrationOpeningService _service;

    public RegistrationOpeningServiceTests() => _service = new RegistrationOpeningService(_campus.Students.AsRepository(), _campus.Registrations.AsRepository(), _campus.Sections.AsRepository(),
        _jobs.AsRepository(), _campus.Registration, Substitute.For<IAuditLogWriter>(), new AuditContext(), _campus.Clock, _campus.UnitOfWork);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task FRACA08_Every_active_student_gets_a_registration_once()
    {
        _campus.Student(Rafid).Status = Entities.Students.Enums.StudentStatus.Suspended;
        Assert.Equal(1, (await _service.RunAsync(isScheduled: true, Token))!.Made);
        Assert.Equal((JobStatus.Completed, 100m, null), (_jobs[0].Status, _jobs[0].ProgressPercent, _jobs[0].ErrorMessage));
        Assert.Equal(Nusrat, Assert.Single(_campus.Registrations).StudentId);

        Assert.Null(await _service.RunAsync(isScheduled: true, Token)); // nothing to do leaves no row
        Assert.Single(_jobs);
        _campus.Student(Rafid).Status = Entities.Students.Enums.StudentStatus.Active;
        Assert.Equal(1, (await _service.RunAsync(isScheduled: true, Token))!.Made);
    }

    [Fact]
    public async Task FRACA08_Before_the_first_day_and_after_the_last_nothing_opens()
    {
        _campus.Clock.Now = At(2026, 12, 31);
        Assert.Null(await _service.RunAsync(isScheduled: true, Token));
        _campus.Clock.Now = At(2027, 1, 16);
        Assert.Null(await _service.RunAsync(isScheduled: true, Token));
        Assert.Empty(_campus.Registrations);
    }

    [Fact]
    public async Task SR15_One_run_at_a_time_and_a_dead_one_is_closed()
    {
        _jobs.Add(new BackgroundJob { Id = 1, JobType = RegistrationOpeningService.JobType, Status = JobStatus.Running, HeartbeatAt = _campus.Clock.Now.AddMinutes(-5) });
        Assert.Null(await _service.RunAsync(isScheduled: true, Token));

        _jobs[0].HeartbeatAt = _campus.Clock.Now.AddMinutes(-11);
        Assert.Equal(2, (await _service.RunAsync(isScheduled: true, Token))!.Made);
        Assert.Equal([JobStatus.Failed, JobStatus.Completed], _jobs.Select(j => j.Status));
    }

    [Fact]
    public async Task SR15_A_request_of_the_Registrar_waits_as_a_job_and_ends_even_with_nothing_to_do()
    {
        Assert.Null(await _service.RunAsync(isScheduled: false, Token));
        Ask(1);
        Assert.Equal(2, (await _service.RunAsync(isScheduled: false, Token))!.Made);
        Ask(2);
        Assert.Equal(0, (await _service.RunAsync(isScheduled: false, Token))!.Made);
        Assert.All(_jobs, j => Assert.Equal(JobStatus.Completed, j.Status));

        void Ask(int id)
        {
            var job = RegistrationOpeningService.NewJob();
            job.Id = id;
            _jobs.Add(job);
        }
    }

    [Fact]
    public async Task SR07_A_section_with_a_problem_does_not_stop_the_others()
    {
        (_campus.Student(Rafid).SectionId, _campus.Student(Rafid).Section) = (_campus.SectionB.Id, _campus.SectionB);
        var calls = 0;
        _campus.UnitOfWork.ExecuteInTransactionAsync(Arg.Any<Func<Task>>(), Arg.Any<CancellationToken>()).Returns(async call =>
        {
            if (++calls == 1)
                throw new BusinessRuleException("BR-34", "No semester fee.");
            await call.Arg<Func<Task>>()();
            _campus.Save();
        });

        var result = (await _service.RunAsync(isScheduled: true, Token))!;
        Assert.Equal((1, "BSc CSE, batch of 2026, section A: No semester fee."), (result.Made, Assert.Single(result.Problems)));
        Assert.Equal(JobStatus.Completed, _jobs[0].Status);
        Assert.Contains("section A", _jobs[0].ErrorMessage);
        Assert.Equal(Rafid, Assert.Single(_campus.Registrations).StudentId);
    }
}
