using NSubstitute;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Finance.Enums;
using UA.Entities.Students.Enums;
using UA.Facade.Implementation.Academics;
using UA.Facade.Tests.Fakes;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using static UA.Facade.Tests.Fakes.Campus;

namespace UA.Facade.Tests.Services.Academics;

/// <summary>FR-ACA-08, FR-ACA-09, FR-STU-04, FR-FIN-03, FR-FIN-04, FR-FIN-10, FR-FIN-14: the registration with its courses and its dues.</summary>
public class RegistrationBookTests
{
    private readonly Campus _campus = new();
    private readonly FakeUser _user = new(NusratUser);
    private readonly MyRegistrationService _mine;

    public RegistrationBookTests()
    {
        _mine = new MyRegistrationService(_campus.Students.AsRepository(), _campus.Registrations.AsRepository(), _campus.Accounts.AsRepository(), _campus.Registration, _campus.Ledger, _user,
            _campus.Clock, _campus.UnitOfWork);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private async Task ChangeStatusAsync(StudentStatus status, string reason = "Suspended by the disciplinary committee")
    {
        _campus.Student(Nusrat).Status = status;
        await _campus.Registration.FollowStatusAsync(_campus.Student(Nusrat), reason, Token);
        _campus.Save();
    }

    [Fact]
    public async Task FRACA08_A_student_gets_the_courses_of_the_section_and_the_semester_fee_once()
    {
        _campus.AddOffering(_campus.Mathematics, _campus.SectionB);

        var registration = await _campus.OpenRegistrationAsync(Nusrat);

        Assert.Equal(RegistrationStatus.Provisional, registration.Status);
        Assert.Equal([_campus.Algorithms.Id, _campus.AlgorithmsLab.Id], registration.Courses.Select(c => c.Offering.CurriculumCourseId));
        Assert.Equal((SemesterFee, new DateOnly(2027, 1, 15), "Semester fee, Year 2, Semester 1"),
            (registration.SemesterFeeDue!.Amount, registration.SemesterFeeDue.DueDate, registration.SemesterFeeDue.Description));
        Assert.Null(await _campus.OpenRegistrationAsync(Nusrat)); // SR-15: a second run changes nothing
        Assert.Equal(SemesterFee, _campus.Balance(Nusrat));
    }

    [Theory]
    [InlineData(2026, 12, 31)] // the calendar of that day belongs to another semester
    [InlineData(2027, 1, 16)]
    public async Task BR09_Nobody_gets_a_registration_outside_its_days(int year, int month, int day)
    {
        _campus.Clock.Now = At(year, month, day);
        var term = await _campus.Registration.FindTermAsync(Token);
        if (term is not null)
            Assert.Null(await _campus.Registration.EnsureAsync(Nusrat, term, Token));
        Assert.Empty(_campus.Registrations);
    }

    [Fact]
    public async Task FRACA08_A_batch_after_its_eight_semesters_and_a_student_who_is_not_Active_get_none()
    {
        _campus.Student(Rafid).Status = StudentStatus.Suspended;
        Assert.Null(await _campus.OpenRegistrationAsync(Rafid));
        _campus.Batch.AdmissionYear = 2022;
        Assert.Null(await _campus.OpenRegistrationAsync(Nusrat));
    }

    [Fact]
    public async Task FRACA08_The_student_submits_and_the_payment_confirms()
    {
        await _campus.OpenRegistrationAsync(Nusrat);

        Assert.Equal("Submitted", await _mine.SubmitAsync(null, Token));
        var registration = _campus.RegistrationOf(Nusrat);
        await _campus.PayAsync(Nusrat, SemesterFee, registration.SemesterFeeDue!);

        Assert.Equal(RegistrationStatus.Confirmed, registration.Status);
        Assert.False(registration.IsLate);
        await _campus.Notifications.Received(1).EnqueueAsync(_campus.Student(Nusrat).UserAccount, NotificationEventCodes.RegistrationConfirmed, Arg.Any<string>(),
            Arg.Any<IReadOnlyDictionary<string, string>>(), null, Arg.Any<CancellationToken>());
        await Assert.ThrowsAsync<BusinessRuleException>(() => _mine.SubmitAsync(null, Token));
    }

    [Fact]
    public async Task FRACA08_A_fee_that_was_paid_before_confirms_at_once()
    {
        var registration = await _campus.OpenRegistrationAsync(Nusrat);
        await _campus.PayAsync(Nusrat, SemesterFee, registration.SemesterFeeDue!);
        Assert.Equal(RegistrationStatus.Provisional, registration.Status);

        Assert.Equal("Confirmed", await _mine.SubmitAsync(null, Token));
    }

    [Fact]
    public async Task FRFIN14_The_late_days_cost_the_fine_that_the_page_showed()
    {
        var registration = await _campus.OpenRegistrationAsync(Nusrat);
        _campus.Clock.Now = At(2027, 1, 6);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _mine.SubmitAsync(null, Token)); // the page was opened before
        Assert.Equal(LateFine, (await _mine.GetAsync(Token))!.LateFine);
        await _mine.SubmitAsync(LateFine, Token);

        Assert.True(registration.IsLate);
        Assert.Equal(SemesterFee + LateFine, _campus.Balance(Nusrat));
        await _campus.PayAsync(Nusrat, SemesterFee, registration.SemesterFeeDue!);
        Assert.Equal(RegistrationStatus.Submitted, registration.Status); // the fine is still open
        await _campus.PayAsync(Nusrat, LateFine, registration.LateFineDue!);
        Assert.Equal(RegistrationStatus.Confirmed, registration.Status);
    }

    [Fact]
    public async Task BR09_After_day_10_nobody_submits_and_after_day_15_nobody_is_confirmed()
    {
        var registration = await _campus.OpenRegistrationAsync(Nusrat);
        await _campus.OpenRegistrationAsync(Rafid);
        await _mine.SubmitAsync(null, Token);
        _campus.Clock.Now = At(2027, 1, 11);
        _user.UserId = RafidUser;
        await Assert.ThrowsAsync<BusinessRuleException>(() => _mine.SubmitAsync(LateFine, Token));

        _campus.Clock.Now = At(2027, 1, 16);
        await _campus.PayAsync(Nusrat, SemesterFee, registration.SemesterFeeDue!);

        Assert.Equal(RegistrationStatus.Submitted, registration.Status);
        _user.UserId = NusratUser;
        Assert.Equal("Unregistered", (await _mine.GetAsync(Token))!.State); // FR-ACA-09
    }

    [Fact]
    public async Task FRFIN10_An_older_overdue_due_blocks_the_registration_until_it_is_paid()
    {
        var old = await _campus.ChargeAsync(Nusrat, dueDate: new DateOnly(2027, 1, 2));
        await _campus.OpenRegistrationAsync(Nusrat);

        var page = (await _mine.GetAsync(Token))!;
        Assert.Equal(old.Id, Assert.Single(page.Blocking).Id);
        Assert.NotNull(page.CannotSubmit);
        await Assert.ThrowsAsync<BusinessRuleException>(() => _mine.SubmitAsync(null, Token));

        await _campus.PayAsync(Nusrat, RetakeFee, old);
        Assert.Equal("Submitted", await _mine.SubmitAsync(null, Token));
    }

    [Fact]
    public async Task SR04_Only_a_student_has_an_own_registration()
    {
        await _campus.OpenRegistrationAsync(Nusrat);
        _user.UserId = 9;
        Assert.Null(await _mine.GetAsync(Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _mine.SubmitAsync(null, Token));
        _user.UserId = RafidUser;
        await Assert.ThrowsAsync<BusinessRuleException>(() => _mine.SubmitAsync(null, Token)); // has none, and never touches the one of Nusrat
        Assert.Equal(RegistrationStatus.Provisional, _campus.RegistrationOf(Nusrat).Status);
    }

    [Fact]
    public async Task FRSTU04_Who_is_suspended_loses_the_registration_and_the_unpaid_fee()
    {
        var registration = await _campus.OpenRegistrationAsync(Nusrat);

        await ChangeStatusAsync(StudentStatus.Suspended);

        Assert.Equal((RegistrationStatus.Cancelled, DueStatus.Cancelled, 0m), (registration.Status, registration.SemesterFeeDue!.Status, _campus.Balance(Nusrat)));
        Assert.Equal("Suspended by the disciplinary committee", registration.CancellationReason);
    }

    [Fact]
    public async Task FRFIN04_What_is_paid_stays_paid_and_the_return_in_the_same_semester_brings_the_registration_back()
    {
        var registration = await _campus.OpenRegistrationAsync(Nusrat);
        await _mine.SubmitAsync(null, Token);
        await _campus.PayAsync(Nusrat, SemesterFee, registration.SemesterFeeDue!);
        await ChangeStatusAsync(StudentStatus.Suspended);
        Assert.Equal((RegistrationStatus.Cancelled, DueStatus.Settled), (registration.Status, registration.SemesterFeeDue!.Status));

        _campus.Clock.Now = At(2027, 1, 20); // after the last registration day
        await ChangeStatusAsync(StudentStatus.Active, "The suspension ended");

        Assert.Equal((RegistrationStatus.Confirmed, null), (registration.Status, registration.CancelledAt));
        Assert.Single(_campus.Registrations);
        Assert.Equal(0, _campus.Balance(Nusrat));
    }

    [Fact]
    public async Task FRSTU04_A_returned_student_gets_a_new_fee_with_the_same_free_studentship()
    {
        _campus.Waivers.Add(new Entities.Finance.Waiver { Id = 5, LedgerAccountId = _campus.Account(Nusrat).Id, AcademicTermId = _campus.Term.Id, Share = WaiverShare.Half, ApprovalRecordId = 31 });
        var registration = await _campus.OpenRegistrationAsync(Nusrat);
        var first = registration.SemesterFeeDue!;
        await ChangeStatusAsync(StudentStatus.Suspended);
        Assert.Equal(0, _campus.Balance(Nusrat));

        await ChangeStatusAsync(StudentStatus.Active, "The suspension was lifted");

        Assert.NotSame(first, registration.SemesterFeeDue);
        Assert.Equal((DueStatus.Open, SemesterFee / 2), (registration.SemesterFeeDue!.Status, _campus.Balance(Nusrat)));
        Assert.Equal(31, Assert.Single(_campus.Waivers, w => w.RevokedAt is null).ApprovalRecordId);
    }

    [Fact]
    public async Task FRACA08_Who_becomes_Active_after_day_10_is_submitted_by_the_office_without_a_fine()
    {
        _campus.Student(Nusrat).Status = StudentStatus.Suspended;
        _campus.Clock.Now = At(2027, 1, 12);

        await ChangeStatusAsync(StudentStatus.Active, "Back");

        var registration = _campus.RegistrationOf(Nusrat);
        Assert.Equal((RegistrationStatus.Submitted, false, SemesterFee), (registration.Status, registration.IsLate, _campus.Balance(Nusrat)));
    }

    [Fact]
    public async Task FRSTU04_A_move_to_another_section_exchanges_the_courses_and_keeps_the_old_lines()
    {
        var inB = _campus.AddOffering(_campus.Algorithms, _campus.SectionB);
        var registration = await _campus.OpenRegistrationAsync(Nusrat);
        var student = _campus.Student(Nusrat);
        (student.SectionId, student.Section) = (_campus.SectionB.Id, _campus.SectionB);

        await _campus.Registration.FollowSectionAsync(student, Token);
        _campus.Save();

        Assert.Equal(_campus.SectionB.Id, registration.SectionId);
        Assert.Equal(inB.Id, Assert.Single(registration.Courses, c => c.RemovedAt is null).OfferingId);
        Assert.Equal(3, registration.Courses.Count); // BR-42
        Assert.Equal(SemesterFee, _campus.Balance(Nusrat)); // no second fee
    }

    [Fact]
    public async Task FRACA07_A_new_offering_joins_the_registrations_and_a_cancelled_one_leaves_them()
    {
        var registration = await _campus.OpenRegistrationAsync(Nusrat);
        var added = _campus.AddOffering(_campus.Mathematics);

        await _campus.Registration.AddOfferingsAsync(_campus.Term.Id, [added], Token);
        _campus.Save();
        Assert.Contains(registration.Courses, c => c.OfferingId == added.Id && c.RemovedAt is null);

        await _campus.Registration.EndOfferingAsync(added, "Not enough teachers", Token);
        var line = registration.Courses.Single(c => c.OfferingId == added.Id);
        Assert.Equal("Not enough teachers", line.RemovalReason);

        await _campus.Registration.AddOfferingsAsync(_campus.Term.Id, [added], Token);
        Assert.Null(line.RemovedAt);
        Assert.Equal(3, registration.Courses.Count); // one line per offering
    }

    [Fact]
    public async Task FRACA05_Without_a_published_calendar_there_is_no_registration()
    {
        _campus.Term.PublishedAt = null;

        Assert.Null(await _campus.Registration.FindTermAsync(Token));
        Assert.NotNull((await _mine.GetAsync(Token))!.CannotSubmit);
        await Assert.ThrowsAsync<BusinessRuleException>(() => _mine.SubmitAsync(null, Token));
    }
}
