using NSubstitute;
using NSubstitute.ExceptionExtensions;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Administration;
using UA.Entities.Faculty;
using UA.Entities.Administration.Enums;
using UA.Facade.DTO.Administration;
using UA.Facade.Implementation.Administration;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Tests.Fakes;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;

namespace UA.Facade.Tests.Services.Administration;

public class ActingAppointmentServiceTests
{
    private const string Order = "REG-ACT-2027-0001";

    private readonly FixedClock _clock = new();
    private readonly FakeUser _user = new(99);
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IAccessService _access = Substitute.For<IAccessService>();
    private readonly IApprovalReferenceService _approvals = Substitute.For<IApprovalReferenceService>();
    private readonly UserAccount _account = new()
    {
        Id = 7, UserName = "rahim", DisplayName = "Rahim", Status = UserAccountStatus.Active, SecurityStamp = Guid.NewGuid()
    };
    private readonly Role _chairman = new()
    {
        Id = 5, Code = Roles.DepartmentChairman, Name = "Department Chairman", ScopeType = RoleScopeType.Department, CanBeActing = true
    };
    private readonly List<ActingAppointment> _appointments = [];
    private readonly List<ExternalExaminer> _externals = [];
    private readonly ActingAppointmentService _service;

    public ActingAppointmentServiceTests()
    {
        _unitOfWork.ExecuteInTransactionAsync(Arg.Any<Func<Task>>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<Func<Task>>()());
        _approvals.RequireActingOrderAsync(Order, 7, 5, 2, Arg.Any<CancellationToken>()).Returns(31);
        _service = new ActingAppointmentService(_appointments.AsRepository(), new List<UserAccount> { _account }.AsRepository(),
            new List<Role> { _chairman }.AsRepository(),
            new List<Department> { new() { Id = 2, IsActive = true }, new() { Id = 3, IsActive = false } }.AsRepository(),
            _externals.AsRepository(), _approvals, _unitOfWork, _access, _user, _clock);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private NewActingAppointment Request() =>
        new(" rahim ", Roles.DepartmentChairman, 2, _clock.Today, _clock.Today.AddDays(14), Order);

    private ActingAppointment Existing(int start, int end)
    {
        var appointment = new ActingAppointment
        {
            Id = 1, UserAccountId = 7, UserAccount = _account, RoleId = 5, Role = _chairman, DepartmentId = 2,
            StartDate = _clock.Today.AddDays(start), EndDate = _clock.Today.AddDays(end), ApprovalRecord = new ApprovalRecord { ReferenceNo = Order }
        };
        _appointments.Add(appointment);
        return appointment;
    }

    [Fact]
    public async Task FRFAC06_An_external_examiner_gets_no_acting_appointment()
    {
        _externals.Add(new ExternalExaminer { UserAccountId = 7 });

        var refused = await Assert.ThrowsAsync<BusinessRuleException>(() => _service.RecordAsync(Request(), Token));

        Assert.Equal("FR-FAC-06", refused.RuleId);
        Assert.Empty(_appointments);
    }

    [Fact]
    public async Task FRSEC05_An_appointment_is_recorded_with_its_written_order()
    {
        var stamp = _account.SecurityStamp;

        await _service.RecordAsync(Request(), Token);

        var appointment = Assert.Single(_appointments);
        Assert.Equal((7, 5, 2, 31, _clock.Today, _clock.Today.AddDays(14)),
            (appointment.UserAccountId, appointment.RoleId, appointment.DepartmentId, appointment.ApprovalRecordId, appointment.StartDate, appointment.EndDate));
        Assert.NotEqual(stamp, _account.SecurityStamp);
        await _unitOfWork.Received(1).ExecuteInTransactionAsync(Arg.Any<Func<Task>>(), Token);
    }

    [Fact]
    public async Task BR41_Without_an_approval_record_there_is_no_appointment()
    {
        _approvals.RequireActingOrderAsync("REG-ACT-2027-0002", 7, 5, 2, Arg.Any<CancellationToken>()).ThrowsAsync(new BusinessRuleException("BR-41", "none"));

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.RecordAsync(Request() with { ReferenceNo = "REG-ACT-2027-0002" }, Token));

        Assert.Empty(_appointments);
    }

    [Fact]
    public async Task BR43_Nobody_records_their_own_appointment()
    {
        _user.UserId = _account.Id;

        Assert.Equal("BR-43", (await Assert.ThrowsAsync<BusinessRuleException>(() => _service.RecordAsync(Request(), Token))).RuleId);
        Assert.Empty(_appointments);
    }

    [Fact]
    public async Task FRSEC05_An_unknown_or_expiring_account_a_closed_department_and_an_overlap_are_refused()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.RecordAsync(Request() with { UserName = "nobody" }, Token));
        await Assert.ThrowsAsync<NotFoundException>(() => _service.RecordAsync(Request() with { DepartmentId = 3 }, Token));

        _account.ExpiresOn = _clock.Today.AddDays(13);
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.RecordAsync(Request(), Token));
        _account.ExpiresOn = null;
        Assert.Empty(_appointments);

        Existing(-3, 0);
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.RecordAsync(Request(), Token));
        Assert.Single(_appointments);
    }

    [Fact]
    public async Task SR04_Only_who_may_manage_appointments_gets_anything()
    {
        Existing(0, 5);
        _access.RequireForAsync(Permissions.ActingAppointmentManage, null, Arg.Any<CancellationToken>()).ThrowsAsync(new AccessDeniedException("no"));

        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.RecordAsync(Request(), Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.RevokeAsync(1, "x", Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.ListAsync(1, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.GetAsync(1, Token));
        Assert.Null(Assert.Single(_appointments).RevokedAt);
    }

    [Theory]
    [InlineData(0, 5, "In force")]
    [InlineData(2, 5, "Upcoming")]
    public async Task FRSEC05_A_current_or_coming_appointment_can_be_revoked_once(int start, int end, string state)
    {
        var appointment = Existing(start, end);
        Assert.Equal(state, (await _service.GetAsync(1, Token)).State);

        await _service.RevokeAsync(1, " came back ", Token);

        Assert.Equal((_clock.Now, "came back"), (appointment.RevokedAt, appointment.RevocationReason));
        Assert.Equal("Revoked", (await _service.GetAsync(1, Token)).State);
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.RevokeAsync(1, "again", Token));
    }

    [Fact]
    public async Task FRSEC05_An_ended_appointment_is_not_revoked()
    {
        Existing(-5, -1);

        Assert.Equal("Ended", Assert.Single((await _service.ListAsync(1, Token)).Items).State);
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.RevokeAsync(1, "x", Token));
    }
}
