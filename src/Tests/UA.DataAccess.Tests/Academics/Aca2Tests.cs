using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Tests.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Examinations.Enums;
using UA.Entities.Faculty;
using UA.Framework.Security;

namespace UA.DataAccess.Tests.Academics;

/// <summary>The migrated database matches ACA2 (registration, routine and attendance) and FAC2 (teachers of offerings and mentors).</summary>
[Collection("Audit log")]
public sealed class Aca2Tests(SqlServerFixture fixture) : CampusTests(fixture)
{
    [Fact]
    public async Task BR12_Every_department_starts_with_the_attendance_scale_of_the_specification()
    {
        var scales = await Context.Set<AttendanceScale>().AsNoTracking().Include(s => s.Bands).ToListAsync(Token);

        Assert.Equal([1, 2, 3, 4], scales.Select(s => s.DepartmentId).Order());
        Assert.All(scales, s =>
        {
            Assert.Equal(10m, s.MaximumMarks);
            Assert.Equal([(90m, 10m), (85m, 9m), (80m, 8m), (75m, 7m), (70m, 6m), (65m, 5m), (60m, 4m), (0m, 0m)], s.Bands.OrderByDescending(b => b.LowerBound).Select(b => (b.LowerBound, b.Marks)));
        });
    }

    [Fact]
    public async Task BR43_The_coordinator_enters_an_excused_absence_and_the_chairman_approves_it()
    {
        Assert.Equal([Roles.DepartmentCoordinator], await AllowedRolesAsync(Permissions.ExcusedAbsenceRequest));
        Assert.Equal([Roles.DepartmentChairman], await AllowedRolesAsync(Permissions.ExcusedAbsenceApprove));
        Assert.Equal([Roles.Teacher], await AllowedRolesAsync(Permissions.AttendanceRecord));
    }

    [Fact]
    public async Task BR09_A_student_has_one_registration_per_semester_that_is_not_cancelled()
    {
        var first = NewRegistration();
        await SaveAsync(first);

        await AssertRefusedAsync("UX_Registration_StudentId_AcademicTermId", NewRegistration());
        await AssertRefusedAsync("UX_RegistrationCourse_RegistrationId_OfferingId", new RegistrationCourse { RegistrationId = first.Id, AcademicTermId = Term.Id, OfferingId = Offering.Id });

        var saved = await Context.Set<Registration>().SingleAsync(r => r.Id == first.Id, Token);
        (saved.Status, saved.CancelledAt, saved.CancellationReason) = (RegistrationStatus.Cancelled, Clock.Now, "Suspended");
        await Context.SaveChangesAsync(Token);
        Context.ChangeTracker.Clear();
        await SaveAsync(NewRegistration());
    }

    [Fact]
    public async Task BR09_The_state_of_a_registration_agrees_with_its_times()
    {
        var registration = NewRegistration();
        registration.SubmittedAt = null;
        await AssertRefusedAsync("CK_Registration_Submitted", registration);
        registration = NewRegistration();
        registration.ConfirmedAt = null;
        await AssertRefusedAsync("CK_Registration_Confirmed", registration);
        registration = NewRegistration();
        registration.CancellationReason = "Left";
        await AssertRefusedAsync("CK_Registration_Cancelled", registration);
    }

    [Fact]
    public async Task FRACA12_A_class_and_the_attendance_of_a_registered_student_round_trip_once()
    {
        var registration = NewRegistration();
        await SaveAsync(registration);
        var held = NewClass(9);
        held.Records.Add(new AttendanceRecord { OfferingId = Offering.Id, RegistrationCourseId = registration.Courses.Single().Id, Status = AttendanceStatus.Late });
        await SaveAsync(held);

        Assert.Equal(AttendanceStatus.Late, (await Context.Set<AttendanceRecord>().AsNoTracking().SingleAsync(r => r.ClassSessionId == held.Id, Token)).Status);
        await AssertRefusedAsync("UX_AttendanceRecord_ClassSessionId_RegistrationCourseId",
            new AttendanceRecord { ClassSessionId = held.Id, OfferingId = Offering.Id, RegistrationCourseId = registration.Courses.Single().Id, Status = AttendanceStatus.Present });
        await AssertRefusedAsync("UX_ClassSession_OfferingId_ClassDate_StartTime", NewClass(9));
    }

    [Fact]
    public async Task BR10_A_class_has_a_time_and_a_cancelled_one_a_reason()
    {
        var wrongTime = NewClass(10);
        wrongTime.EndTime = wrongTime.StartTime;
        await AssertRefusedAsync("CK_ClassSession_Times", wrongTime);
        var cancelled = NewClass(10);
        cancelled.Status = ClassStatus.Cancelled;
        await AssertRefusedAsync("CK_ClassSession_Cancelled", cancelled);
        var unrecorded = NewClass(10);
        unrecorded.RecordedAt = null;
        await AssertRefusedAsync("CK_ClassSession_Recorded", unrecorded);
    }

    [Theory]
    [InlineData(75.0, 75, AttendanceStandingType.NonCollegiate, "CK_AttendanceStanding_Standing")]
    [InlineData(59.99, 75, AttendanceStandingType.NonCollegiate, "CK_AttendanceStanding_Standing")]
    [InlineData(80.0, 74, AttendanceStandingType.Collegiate, "CK_AttendanceStanding_Thresholds")] // never below 75%
    [InlineData(null, 75, AttendanceStandingType.DisCollegiate, "CK_AttendanceStanding_Standing")]
    public async Task BR11_A_standing_agrees_with_its_average_and_thresholds(double? average, int collegiate, AttendanceStandingType standing, string constraint)
    {
        var registration = NewRegistration();
        await SaveAsync(registration);

        await AssertRefusedAsync(constraint, new AttendanceStanding
        {
            RegistrationId = registration.Id, AveragePercent = (decimal?)average, CollegiateThreshold = collegiate, DisCollegiateThreshold = 60, Standing = standing, FixedAt = Clock.Now
        });
    }

    [Fact]
    public async Task BR10_An_excused_absence_is_decided_with_an_approval_by_somebody_else()
    {
        var registration = NewRegistration();
        var chairman = NewAccount();
        await SaveAsync(registration, chairman);
        var approval = await NewApprovalAsync(1);

        await AssertRefusedAsync("CK_ExcusedAbsence_Dates", await NewAsync(a => a.ToDate = a.FromDate.AddDays(-1)));
        await AssertRefusedAsync("CK_ExcusedAbsence_Decided", await NewAsync(a => (a.Status, a.ApprovalRecordId) = (ExcusedAbsenceStatus.Approved, approval)));
        await AssertRefusedAsync("CK_ExcusedAbsence_Approved", await NewAsync(a => (a.Status, a.DecidedBy, a.DecidedAt) = (ExcusedAbsenceStatus.Approved, chairman.Id, Clock.Now)));
        await AssertRefusedAsync("CK_ExcusedAbsence_Refused", await NewAsync(a => (a.Status, a.DecidedBy, a.DecidedAt) = (ExcusedAbsenceStatus.Refused, chairman.Id, Clock.Now)));
        await SaveAsync(await NewAsync(a => (a.Status, a.ApprovalRecordId, a.DecidedBy, a.DecidedAt) = (ExcusedAbsenceStatus.Approved, approval, chairman.Id, Clock.Now)));

        async Task<ExcusedAbsence> NewAsync(Action<ExcusedAbsence> change)
        {
            var absence = new ExcusedAbsence
            {
                RegistrationId = registration.Id, FromDate = Clock.Today, ToDate = Clock.Today.AddDays(6), EndorsedBy = "Dr. Selina Akter", EndorsedOn = Clock.Today,
                CertificateDocument = await NewDocumentAsync()
            };
            change(absence);
            return absence;
        }
    }

    [Fact]
    public async Task FRFAC05_A_teacher_has_an_offering_and_each_part_of_it_once()
    {
        var teacher = new OfferingTeacher { OfferingId = Offering.Id, FacultyId = Teacher.Id, AssignedAt = Clock.Now };
        teacher.Duties.Add(new OfferingTeacherDuty { OfferingId = Offering.Id, ComponentType = MarkComponentType.SemesterFinal, PaperPart = "A", AssignedAt = Clock.Now });
        await SaveAsync(teacher);

        await AssertRefusedAsync("UX_OfferingTeacher_OfferingId_FacultyId_Current", new OfferingTeacher { OfferingId = Offering.Id, FacultyId = Teacher.Id, AssignedAt = Clock.Now });
        await AssertRefusedAsync("UX_OfferingTeacherDuty_OfferingId_ComponentType_PaperPart_Current", Part("A"));
        await AssertRefusedAsync("CK_OfferingTeacherDuty_PaperPart", Part(null));
        await AssertRefusedAsync("CK_OfferingTeacherDuty_PaperPart", Part("C"));
        await SaveAsync(Part("B"));

        OfferingTeacherDuty Part(string? part) =>
            new() { OfferingTeacherId = teacher.Id, OfferingId = Offering.Id, ComponentType = MarkComponentType.SemesterFinal, PaperPart = part, AssignedAt = Clock.Now };
    }

    [Fact]
    public async Task FRFAC10_A_section_has_one_mentor_at_a_time()
    {
        var mentor = new MentorAssignment { SectionId = Section.Id, FacultyId = Teacher.Id, AssignedAt = Clock.Now };
        await SaveAsync(mentor);

        await AssertRefusedAsync("UX_MentorAssignment_SectionId_Current", new MentorAssignment { SectionId = Section.Id, FacultyId = Teacher.Id, AssignedAt = Clock.Now });
        await AssertChangeRefusedAsync<MentorAssignment>("CK_MentorAssignment_Ended", mentor.Id, m => m.EndedAt = Clock.Now);
    }

    private ClassSession NewClass(int hour) => new()
    {
        OfferingId = Offering.Id, ClassDate = Clock.Today, StartTime = new TimeOnly(hour, 0), EndTime = new TimeOnly(hour + 1, 0), FacultyId = Teacher.Id, Status = ClassStatus.Held, RecordedAt = Clock.Now,
        Room = new Room { Building = "Academic Building 9", Name = Guid.NewGuid().ToString("N")[..8], RoomType = RoomType.Classroom, Capacity = 45 }
    };
}
