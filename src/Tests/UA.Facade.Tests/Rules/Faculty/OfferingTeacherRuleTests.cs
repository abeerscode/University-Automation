using UA.Entities.Academics.Enums;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Entities.Examinations.Enums;
using UA.Entities.Faculty;
using UA.Entities.Faculty.Enums;
using UA.Facade.Rules.Faculty;
using FacultyMember = UA.Entities.Faculty.Faculty;

namespace UA.Facade.Tests.Rules.Faculty;

/// <summary>Today is 10 January 2027; the semester ends on 30 June.</summary>
public class OfferingTeacherRuleTests
{
    private static readonly DateOnly Today = new(2027, 1, 10);
    private static readonly DateOnly SemesterEnd = new(2027, 6, 30);
    private static readonly MarkComponentType[] TheoryParts = [MarkComponentType.Attendance, MarkComponentType.ContinuousAssessment, MarkComponentType.SemesterFinal];
    private static readonly TeachingDuty Tests = new(MarkComponentType.ContinuousAssessment, null);
    private static readonly TeachingDuty PartA = new(MarkComponentType.SemesterFinal, "A");
    private static readonly TeachingDuty PartB = new(MarkComponentType.SemesterFinal, "B");

    [Fact]
    public void BR31_Two_teachers_divide_the_paper_into_Part_A_and_Part_B()
    {
        Assert.Equal([Tests, PartA, PartB], OfferingTeacherRule.Duties(CourseType.Theory, TheoryParts));
        Assert.Equal([new(MarkComponentType.LabPerformance, null), new TeachingDuty(MarkComponentType.VivaVoce, null)],
            OfferingTeacherRule.Duties(CourseType.Sessional, [MarkComponentType.Attendance, MarkComponentType.LabPerformance, MarkComponentType.VivaVoce]));
        Assert.Empty(OfferingTeacherRule.Duties(CourseType.VivaVoce, [MarkComponentType.VivaVoce]));
    }

    [Fact]
    public void FRFAC05_Every_part_has_a_teacher_and_every_teacher_a_part()
    {
        TeachingDuty[] duties = [Tests, PartA, PartB];

        Assert.Null(Find([1, 2], (Tests, 1), (PartA, 1), (PartB, 2)));
        Assert.Null(Find([1])); // one teacher does all
        Problem("Not every part", Find([1, 2], (Tests, 1), (PartA, 2)));
        Problem("does not belong", Find([1, 2], (Tests, 1), (PartA, 1), (PartB, 3)));
        Problem("no part of the course", Find([1, 2], (Tests, 1), (PartA, 1), (PartB, 1)));
        Problem("at most 3 teachers", Find([1, 2, 3, 4], (Tests, 1), (PartA, 2), (PartB, 3)));

        string? Find(int[] teachers, params (TeachingDuty, int)[] division) =>
            OfferingTeacherRule.FindDivisionProblem(duties, division.ToDictionary(d => d.Item1, d => d.Item2), teachers);
    }

    [Theory]
    [InlineData(EmployeeStatus.Active, true, null, null)]
    [InlineData(EmployeeStatus.Active, true, "2027-06-30", null)]
    [InlineData(EmployeeStatus.Active, true, "2027-06-29", "ends on 29 Jun 2027")]
    [InlineData(EmployeeStatus.OnLeave, true, null, "is on leave")]
    [InlineData(EmployeeStatus.Left, true, null, "no longer teaches")]
    [InlineData(EmployeeStatus.Active, false, null, "no longer teaches")]
    [InlineData(EmployeeStatus.Active, true, "2027-01-09", "is not active")]
    public void FRFAC09_A_new_assignment_needs_an_Active_person_with_an_account_until_the_end(EmployeeStatus status, bool isActive, string? expires, string? problem)
    {
        var account = new UserAccount { Status = UserAccountStatus.Active, ExpiresOn = expires is null ? null : DateOnly.Parse(expires, System.Globalization.CultureInfo.InvariantCulture) };
        var teacher = new FacultyMember { IsActive = isActive, Employee = new Employee { NameEnglish = "Dr. Karim", Status = status, UserAccount = account } };

        Problem(problem, OfferingTeacherRule.FindTeacherProblem(teacher, SemesterEnd, Today));
    }

    [Theory]
    [InlineData("2027-06-30", false, false, false, null)]
    [InlineData("2027-07-01", true, false, true, null)]
    [InlineData("2027-07-01", false, false, true, "Only the Department Chairman")]
    [InlineData("2027-07-01", true, false, false, "no longer change")]
    [InlineData("2027-07-01", true, true, true, "is published")]
    public void FRFAC05_After_the_semester_only_the_Chairman_fills_a_gap(string today, bool isChairman, bool isPublished, bool fillsGap, string? problem) =>
        Problem(problem, OfferingTeacherRule.FindPeriodProblem(SemesterEnd, DateOnly.Parse(today, System.Globalization.CultureInfo.InvariantCulture), isChairman, isPublished, fillsGap));

    [Theory]
    [InlineData(3, 1, 1, 3)]
    [InlineData(3, 1, 2, 1.5)]
    [InlineData(4, 2, 1, 2)]
    [InlineData(1, 1, 3, 0.33)]
    [InlineData(0.5, 2, 2, 0.13)] // 0.125, half up
    public void FRFAC11_The_credits_are_divided_among_the_teachers_and_the_semesters(double credits, int semesters, int teachers, double share) =>
        Assert.Equal((decimal)share, TeachingLoadRule.Share((decimal)credits, semesters, teachers));

    [Fact]
    public void FRFAC11_Who_teaches_at_the_end_of_the_semester_counts()
    {
        Assert.True(TeachingLoadRule.Counts(At(1, 5), null, SemesterEnd));
        Assert.True(TeachingLoadRule.Counts(At(6, 30), At(7, 1), SemesterEnd));
        Assert.False(TeachingLoadRule.Counts(At(1, 5), At(6, 30), SemesterEnd));
        Assert.False(TeachingLoadRule.Counts(At(7, 1), null, SemesterEnd));

        static DateTimeOffset At(int month, int day) => new(2027, month, day, 23, 0, 0, TimeSpan.FromHours(6));
    }

    [Fact]
    public void FRFAC02_Only_a_full_time_teacher_has_full_access()
    {
        Assert.False(TeacherAccess.IsLimited(FacultyType.FullTime));
        Assert.True(TeacherAccess.IsLimited(FacultyType.PartTime));
        Assert.True(TeacherAccess.IsLimited(FacultyType.Guest));
    }

    private static void Problem(string? expected, string? found)
    {
        if (expected is null)
            Assert.Null(found);
        else
            Assert.Contains(expected, found, StringComparison.Ordinal);
    }
}
