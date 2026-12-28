using UA.Entities.Administration;
using UA.Entities.Students;
using UA.Entities.Students.Enums;
using UA.Facade.Rules.Students;

namespace UA.Facade.Tests.Rules.Students;

public class StudentRuleTests
{
    [Fact]
    public void BR04_The_student_ID_names_year_intake_department_and_roll() =>
        Assert.Equal(new StudentNumber(2025, 1, "01", 1), StudentNumber.Parse("25101001"));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("2510100")]
    [InlineData("251010011")]
    [InlineData("2510100A")]
    [InlineData("২৫১০১০০১")] // Bangla digits
    [InlineData("25101000")] // no roll 0
    public void BR04_Anything_else_is_no_student_ID(string? text) => Assert.Null(StudentNumber.Parse(text));

    [Fact]
    public void BR02_The_last_day_is_31_December_of_the_admission_year_plus_6() =>
        Assert.Equal(new DateOnly(2031, 12, 31), StudyLimit.LastDay(2025, 7));

    [Theory]
    [InlineData(40, true)]
    [InlineData(45, true)]
    [InlineData(46, false)]
    public void BR03_A_section_of_40_holds_at_most_45_students(int students, bool fits) =>
        Assert.Equal(fits, SectionSeats.FindProblem("A", 40, 5, students) is null);

    [Fact]
    public void BR03_Active_and_suspended_students_take_a_seat() =>
        Assert.Equal([StudentStatus.Active, StudentStatus.Suspended], Enum.GetValues<StudentStatus>().Where(SectionSeats.Counts));

    [Theory]
    [InlineData("Dhaka", "Dhaka", false, false, false)] // nothing changed
    [InlineData("Dhaka", "Sylhet", false, false, true)]
    [InlineData("Dhaka", "Sylhet", true, false, true)] // a later change of a migrated student too
    [InlineData(null, "Sylhet", true, false, false)] // the gap of a migrated student
    [InlineData(null, "Sylhet", false, false, true)]
    [InlineData(null, "Rahima", false, true, false)] // the first emergency contact
    [InlineData("Karim", "Rahima", false, true, true)]
    [InlineData("A+", null, true, false, true)]
    public void BR41_A_change_of_the_record_needs_a_paper_approval_but_filling_a_gap_does_not(
        string? old, string? @new, bool isMigrated, bool isEmergency, bool expected) =>
        Assert.Equal(expected, StudentRecordRule.NeedsApproval([new RecordValue("x", old, @new, false, isEmergency)], isMigrated));

    [Fact]
    public void FRSTU01_A_mandatory_value_is_corrected_but_never_emptied()
    {
        Assert.Contains("present address", StudentRecordRule.FindEmptiedProblem([new RecordValue("present address", "Dhaka", null, IsRequired: true)]));
        Assert.Null(StudentRecordRule.FindEmptiedProblem([new RecordValue("present address", null, null, IsRequired: true), new RecordValue("blood group", "A+", null)]));
    }

    [Theory]
    [InlineData("1234567890", true)]
    [InlineData("12345678901234567", true)]
    [InlineData("123456789", false)]
    [InlineData("123456789012345678", false)]
    [InlineData("12345abcde", false)]
    public void FRSTU01_An_identity_number_has_10_to_17_digits_and_is_never_repeated_in_a_message(string number, bool fits)
    {
        var problem = IdentityNumberRule.FindProblem(number);

        Assert.Equal(fits, problem is null);
        Assert.DoesNotContain(number, problem ?? "");
    }

    [Theory]
    [InlineData(ExamLevel.SSC, ExamName.Dakhil, true)]
    [InlineData(ExamLevel.SSC, ExamName.Alim, false)]
    [InlineData(ExamLevel.HSC, ExamName.Alim, true)]
    [InlineData(ExamLevel.HSC, ExamName.Diploma, true)]
    [InlineData(ExamLevel.HSC, ExamName.OLevel, false)]
    [InlineData(ExamLevel.SSC, ExamName.Foreign, true)]
    [InlineData(ExamLevel.HSC, ExamName.Foreign, true)]
    public void BR27_Each_examination_counts_as_its_level(ExamLevel level, ExamName name, bool fits) => Assert.Equal(fits, PriorExamRule.Fits(level, name));

    [Theory]
    [InlineData(ExamName.HSC, "1", "2", 2024, "4.83", true)]
    [InlineData(ExamName.HSC, null, "2", 2024, "4.83", false)]
    [InlineData(ExamName.HSC, "1", null, 2024, "4.83", false)]
    [InlineData(ExamName.ALevel, null, null, 2024, "4.83", true)]
    [InlineData(ExamName.HSC, "1", "2", 1979, "4.83", false)]
    [InlineData(ExamName.HSC, "1", "2", 1980, "0", true)]
    [InlineData(ExamName.HSC, "1", "2", 2027, "5.00", true)]
    [InlineData(ExamName.HSC, "1", "2", 2028, "5.00", false)]
    [InlineData(ExamName.HSC, "1", "2", 2024, "5.01", false)]
    [InlineData(ExamName.HSC, "1", "2", 2024, "4.835", false)]
    public void BR27_An_examination_has_its_numbers_a_possible_year_and_GPA(ExamName name, string? roll, string? registration, int year, string gpa, bool fits) =>
        Assert.Equal(fits, PriorExamRule.FindProblem(ExamLevel.HSC, name, roll, registration, year,
            decimal.Parse(gpa, System.Globalization.CultureInfo.InvariantCulture), new DateOnly(2027, 1, 10)) is null);

    [Fact]
    public void FRSTU01_Subject_grades_are_read_one_per_line()
    {
        var (subjects, problem) = PriorExamRule.ReadSubjects("Physics: A+\r\n\n Higher Mathematics : A \n");

        Assert.Null(problem);
        Assert.Equal([new SubjectGrade("Physics", "A+"), new SubjectGrade("Higher Mathematics", "A")], subjects);
        Assert.Empty(PriorExamRule.ReadSubjects(null).Subjects);
    }

    [Theory]
    [InlineData("Physics")]
    [InlineData("Physics:")]
    [InlineData(": A+")]
    [InlineData("Physics: A+\nphysics: B")]
    [InlineData("Physics: Distinction")]
    public void FRSTU01_A_wrong_subject_line_is_refused(string text) => Assert.NotNull(PriorExamRule.ReadSubjects(text).Problem);

    [Fact]
    public void BR42_A_correction_takes_the_place_of_the_row_it_replaces()
    {
        StudentStatusHistory[] rows =
        [
            new() { Id = 1 }, new() { Id = 2 }, new() { Id = 3, CorrectsId = 2 }, new() { Id = 4, CorrectsId = 3 }
        ];

        Assert.Equal(4, StudentHistory.StatusInForce(rows)!.Id);
        Assert.Equal(5, StudentHistory.StatusInForce([.. rows, new() { Id = 5 }, new() { Id = 6, CorrectsId = 1 }])!.Id);
        Assert.Null(StudentHistory.PlacementInForce([]));
    }

    [Theory]
    [InlineData(2027, "1-1")]
    [InlineData(2024, "4-1")]
    [InlineData(2023, null)] // past the eighth semester
    [InlineData(2028, null)]
    public void BR02_The_semester_of_an_active_student_follows_from_the_batch(int batchYear, string? expected)
    {
        var today = new DateOnly(2027, 1, 10);

        Assert.Equal(expected, StudentSemester.Of(batchYear, today));
        if (expected is not null)
            Assert.Equal(batchYear, StudentSemester.BatchYearFor(expected, today));
    }

    [Fact]
    public void FRSTU17_A_semester_that_no_batch_studies_in_today_finds_nobody()
    {
        Assert.Null(StudentSemester.BatchYearFor("3-2", new DateOnly(2027, 1, 10)));
        Assert.Equal(2025, StudentSemester.BatchYearFor("3-2", new DateOnly(2027, 7, 1)));
        Assert.Null(StudentSemester.BatchYearFor("nonsense", new DateOnly(2027, 1, 10)));
        Assert.Equal(["1-1", "1-2", "2-1", "2-2", "3-1", "3-2", "4-1", "4-2"], StudentSemester.All);
    }

    [Fact]
    public void FRSTU01_The_gaps_of_a_record_are_named_and_found_by_the_list_alike()
    {
        var student = new Student { StudentId = "24101041", EarlierReadmissions = 0, Gender = Gender.Male, UserAccount = new UserAccount() };

        Assert.Equal(12, StudentRecordGaps.Find(student).Count);
        Assert.True(StudentRecordGaps.Any.Compile()(student));

        student.UserAccount.Email = "a@example.com";
        student.UserAccount.MobileNumber = "01712345678";
        (student.NameBangla, student.IdentityNumberType, student.PresentAddress, student.PermanentAddress) = ("নাম", IdentityNumberType.NationalId, "Dhaka", "Dhaka");
        (student.GuardianName, student.GuardianRelation, student.GuardianMobile, student.EmergencyContactName) = ("K", "Father", "01712345678", "S");
        (student.PhotoDocumentId, student.SignatureDocumentId) = (1, 2);
        student.PriorExams.Add(new StudentPriorExam { ExamLevel = ExamLevel.SSC });
        Assert.Equal(["HSC result"], StudentRecordGaps.Find(student));
        Assert.True(StudentRecordGaps.Any.Compile()(student));

        student.PriorExams.Add(new StudentPriorExam { ExamLevel = ExamLevel.HSC });
        Assert.Empty(StudentRecordGaps.Find(student)); // the blood group is optional
        Assert.False(StudentRecordGaps.Any.Compile()(student));
    }

    [Fact]
    public void NFRPRV01_Everything_but_the_header_of_the_record_is_personal_in_the_audit_log()
    {
        Assert.True(StudentPersonalData.IsPersonal("stu.Student", nameof(Student.DateOfBirth)));
        Assert.True(StudentPersonalData.IsPersonal("stu.Student", nameof(Student.BloodGroup)));
        Assert.False(StudentPersonalData.IsPersonal("stu.Student", nameof(Student.Status)));
        Assert.False(StudentPersonalData.IsPersonal("stu.StudentPlacement", nameof(StudentPlacement.SectionId)));
    }
}
