using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Tests.Common;
using UA.Entities.Examinations;
using UA.Entities.Examinations.Enums;
using UA.Entities.Faculty.Enums;
using UA.Framework.Security;

namespace UA.DataAccess.Tests.Examinations;

/// <summary>The migrated database matches docs/database/schema/04-examination-results.md (EXM1).</summary>
[Collection("Audit log")]
public sealed class Exm1Tests(SqlServerFixture fixture) : CampusTests(fixture)
{
    [Fact]
    public async Task BR18_Every_department_starts_with_the_UGC_scale()
    {
        var scales = await Context.Set<GradingScale>().AsNoTracking().Include(s => s.Grades).ToListAsync(Token);

        Assert.Equal([1, 2, 3, 4], scales.Select(s => s.DepartmentId).Order());
        Assert.All(scales, s => Assert.Equal(
            [
                ("A+", 4.00m, 80m), ("A", 3.75m, 75m), ("A-", 3.50m, 70m), ("B+", 3.25m, 65m), ("B", 3.00m, 60m), ("B-", 2.75m, 55m), ("C+", 2.50m, 50m), ("C", 2.25m, 45m), ("D", 2.00m, 40m),
                ("F", 0m, 0m)
            ], s.Grades.OrderByDescending(g => g.LowerBound).Select(g => (g.LetterGrade, g.GradePoint, g.LowerBound))));
    }

    [Fact]
    public async Task BR32_Only_the_Controller_creates_examinations_and_publishes_results()
    {
        foreach (var permission in new[] { Permissions.ExamEventManage, Permissions.GradingScaleManage, Permissions.ResultPublish, Permissions.ResultCorrect })
            Assert.Equal([Roles.ControllerOfExaminations], await AllowedRolesAsync(permission));
        Assert.Equal([Roles.DepartmentChairman], await AllowedRolesAsync(Permissions.ExamCommitteeManage));
        Assert.Equal([Roles.ExaminationCommitteeChairman], await AllowedRolesAsync(Permissions.ExamDutyAssign));
    }

    [Fact]
    public async Task FREXM01_A_semester_has_one_examination_of_a_kind_that_is_not_cancelled()
    {
        var first = NewEvent();
        await SaveAsync(first);

        await AssertRefusedAsync("UX_ExamEvent_AcademicTermId_EventType", NewEvent("Another name"));
        var saved = await Context.Set<ExamEvent>().SingleAsync(e => e.Id == first.Id, Token);
        (saved.CancelledAt, saved.CancellationReason) = (Clock.Now, "Wrong semester");
        await Context.SaveChangesAsync(Token);
        Context.ChangeTracker.Clear();
        await SaveAsync(NewEvent());
    }

    [Fact]
    public async Task BR30_A_committee_has_one_chairman_and_one_external_member()
    {
        var (_, committee, _) = await NewExaminationAsync();
        var (second, third) = (NewTeacher("EMP-9002"), NewTeacher("EMP-9003"));
        await SaveAsync(second, third);

        await SaveAsync(Seat(CommitteeRole.Chairman, Teacher.Id), Seat(CommitteeRole.External, second.Id));
        await AssertRefusedAsync("UX_ExamCommitteeMember_Chairman", Seat(CommitteeRole.Chairman, third.Id));
        await AssertRefusedAsync("UX_ExamCommitteeMember_External", Seat(CommitteeRole.External, third.Id));
        await AssertRefusedAsync("UX_ExamCommitteeMember_Faculty", Seat(CommitteeRole.Internal, Teacher.Id));
        await AssertRefusedAsync("CK_ExamCommitteeMember_Person", Seat(CommitteeRole.Internal, null));
        await AssertRefusedAsync("UX_ExamCommittee_BatchId_AcademicTermId",
            new ExamCommittee { BatchId = Section.BatchId, AcademicTermId = Term.Id, ApprovalRecordId = await NewApprovalAsync(8) });

        ExamCommitteeMember Seat(CommitteeRole role, int? facultyId) =>
            new() { ExamCommitteeId = committee, MemberRole = role, FacultyId = facultyId, Designation = Designation.Professor, Affiliation = "CSE", AppointedAt = Clock.Now };
    }

    [Fact]
    public async Task FREXM03_Scripts_have_one_first_examiner_and_a_tabulator_has_no_course()
    {
        var (_, committee, course) = await NewExaminationAsync();
        var second = NewTeacher("EMP-9004");
        await SaveAsync(second);

        await SaveAsync(Duty(ExamDutyType.FirstExaminer, Teacher.Id), Duty(ExamDutyType.QuestionSetter, Teacher.Id), Duty(ExamDutyType.QuestionSetter, second.Id));
        await AssertRefusedAsync("UX_ExamDuty_Examiner", Duty(ExamDutyType.FirstExaminer, second.Id));
        await AssertRefusedAsync("CK_ExamDuty_Course", Duty(ExamDutyType.Tabulator, second.Id));
        var section = Duty(ExamDutyType.QuestionSetter, second.Id);
        section.SectionId = Section.Id;
        await AssertRefusedAsync("CK_ExamDuty_Section", section);
        var part = Duty(ExamDutyType.SecondExaminer, second.Id);
        part.PaperPart = "C";
        await AssertRefusedAsync("CK_ExamDuty_PaperPart", part);

        ExamDuty Duty(ExamDutyType type, int facultyId) => new() { ExamCommitteeId = committee, ExamCourseId = course, DutyType = type, FacultyId = facultyId, AssignedAt = Clock.Now };
    }

    [Fact]
    public async Task BR33_A_student_has_one_entry_form_per_examination_and_a_course_once_on_it()
    {
        var (exam, _, course) = await NewExaminationAsync();
        var form = Form();
        form.Courses.Add(Line());
        await SaveAsync(form);

        await AssertRefusedAsync("UX_ExamEntryForm_ExamEventId_StudentId", Form());
        var again = Line();
        again.ExamEntryFormId = form.Id;
        await AssertRefusedAsync("UX_ExamEntryCourse_Line", again);
        var retake = Line();
        (retake.ExamEntryFormId, retake.EntryType, retake.RemovedAt) = (form.Id, ExamEntryType.Retake, Clock.Now); // removed, so that it is no second line
        await AssertRefusedAsync("CK_ExamEntryCourse_Source", retake); // it names the earlier result

        ExamEntryForm Form() => new() { ExamEventId = exam, StudentId = StudentId, SubmittedAt = Clock.Now };
        ExamEntryCourse Line() => new() { ExamEventId = exam, ExamCourseId = course, EntryType = ExamEntryType.Regular, OfferingId = Offering.Id, MarkingSectionId = Section.Id };
    }

    [Fact]
    public async Task BR42_An_attempt_has_one_current_result_and_a_correction_names_the_old_one()
    {
        var batch = await Context.Students.Where(s => s.StudentId == StudentId).Select(s => s.ImportBatchId).SingleAsync(Token);
        var scale = await Context.Set<GradingScale>().Where(s => s.DepartmentId == Cse).Select(s => s.Id).SingleAsync(Token);
        await SaveAsync(Result());

        await AssertRefusedAsync("UX_CourseResult_", Result());
        var second = Result();
        (second.VersionNo, second.IsCurrent) = (2, false);
        await AssertRefusedAsync("CK_CourseResult_Version", second);
        var withoutGrade = Result();
        (withoutGrade.AttemptNo, withoutGrade.LetterGrade) = (2, null);
        await AssertRefusedAsync("CK_CourseResult_Grade", withoutGrade);
        var tooMuch = Result();
        (tooMuch.AttemptNo, tooMuch.TotalMarks) = (2, 100.5m);
        await AssertRefusedAsync("CK_CourseResult_Total", tooMuch);

        CourseResult Result() => new()
        {
            StudentId = StudentId, CurriculumCourseId = Offering.CurriculumCourseId, AcademicTermId = Term.Id, AttemptNo = 1, EntryType = ExamEntryType.Regular, VersionNo = 1,
            Cause = CourseResultCause.Migration, Status = CourseResultStatus.Graded, TotalMarks = 62.25m, LetterGrade = "B", GradePoint = 3, Credits = 3, GradingScaleId = scale, PublishedAt = Clock.Now,
            ImportBatchId = batch
        };
    }

    [Fact]
    public async Task BR16_An_absent_student_has_no_marks_and_a_test_is_entered_once()
    {
        var test = NewTest();
        test.Marks.Add(new InCourseMark { StudentId = StudentId, IsAbsent = true });
        await SaveAsync(test);

        await AssertRefusedAsync("UX_InCourseAssessment_OfferingId_ComponentType_AssessmentNo", NewTest());
        await AssertRefusedAsync("UX_InCourseMark_InCourseAssessmentId_StudentId", new InCourseMark { InCourseAssessmentId = test.Id, StudentId = StudentId, Marks = 10 });
        await AssertChangeRefusedAsync<InCourseMark>("CK_InCourseMark_Marks", test.Marks.Single().Id, m => m.Marks = 12);

        InCourseAssessment NewTest() => new()
        {
            OfferingId = Offering.Id, ComponentType = MarkComponentType.ContinuousAssessment, Kind = AssessmentKind.ClassTest, AssessmentNo = 1, HeldOn = Clock.Today, MaxMarks = 20
        };
    }

    private ExamEvent NewEvent(string name = "Semester final, January to June 2027") => new() { AcademicTermId = Term.Id, EventType = ExamEventType.SemesterFinal, Name = name };

    /// <summary>The IDs of an examination, the committee of the batch and the examined course.</summary>
    private async Task<(int Exam, int Committee, int Course)> NewExaminationAsync()
    {
        var course = new ExamCourse
        {
            ExamEvent = NewEvent(), ExamCommittee = new ExamCommittee { BatchId = Section.BatchId, AcademicTermId = Term.Id, ApprovalRecordId = await NewApprovalAsync(7) },
            CurriculumCourseId = Offering.CurriculumCourseId, MarkSchemeVersionId = TheoryScheme
        };
        await SaveAsync(course);
        return (course.ExamEventId, course.ExamCommitteeId, course.Id);
    }
}
