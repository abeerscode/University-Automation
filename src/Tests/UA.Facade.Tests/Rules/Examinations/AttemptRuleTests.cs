using UA.Entities.Examinations.Enums;
using UA.Facade.Rules.Examinations;

namespace UA.Facade.Tests.Rules.Examinations;

/// <summary>The defaults of Section 13: 2 retakes, C+ or lower, 20 credits of improvement and 15 credits for a special examination.</summary>
public class AttemptRuleTests
{
    private static readonly AttemptLimits Limits = new(2, "C+", 20, 15);

    private static CourseAttempts Course(string? letter, decimal credits = 3, bool isOpen = false, params ExamEntryType[] attempts) =>
        new(1, 1, credits, letter, attempts, isOpen);

    private static ExamEntryType? Offer(CourseAttempts course, ExamEventType examination = ExamEventType.SemesterFinal, params CourseAttempts[] others) =>
        AttemptRule.FindOffer(course, [course, .. others], examination, Limits);

    [Fact]
    public void BR19_A_course_with_F_is_retaken_at_most_twice_a_special_examination_included()
    {
        Assert.Equal(ExamEntryType.Retake, Offer(Course("F")));
        Assert.Null(Offer(Course("F", attempts: [ExamEntryType.Retake, ExamEntryType.Special])));
        Assert.Equal(ExamEntryType.Retake, Offer(Course("F", attempts: [ExamEntryType.Retake])));
    }

    [Fact]
    public void BR19_A_course_that_waits_for_a_result_is_not_offered()
    {
        Assert.Null(Offer(Course("F", isOpen: true, attempts: [ExamEntryType.Retake])));
        Assert.Null(Offer(Course(null)));
    }

    [Theory]
    [InlineData("A+", false)]
    [InlineData("B-", false)]
    [InlineData("C+", true)]
    [InlineData("C", true)]
    [InlineData("D", true)]
    public void BR20_A_passed_course_is_improved_from_C_plus_down(string letter, bool isOffered) =>
        Assert.Equal(isOffered ? ExamEntryType.Improvement : null, Offer(Course(letter)));

    [Fact]
    public void BR20_A_course_is_improved_once_and_the_program_has_a_limit_of_credits()
    {
        Assert.Null(Offer(Course("C", attempts: [ExamEntryType.Improvement])));
        Assert.Equal(ExamEntryType.Improvement, Offer(Course("C"), others: Course("B", 17, attempts: [ExamEntryType.Improvement]))); // 17 + 3 = 20
        Assert.Null(Offer(Course("C"), others: Course("B", 17.5m, attempts: [ExamEntryType.Improvement])));
        Assert.Null(AttemptRule.FindCreditProblem(14, 6, 20));
        Assert.Contains("used 14.5 and chose 6", AttemptRule.FindCreditProblem(14.5m, 6, 20), StringComparison.Ordinal);
    }

    [Fact]
    public void BR21_A_special_examination_takes_failed_courses_of_at_most_15_credits_and_no_improvement()
    {
        Assert.Equal(ExamEntryType.Special, Offer(Course("F"), ExamEventType.Special, Course("F", 12), Course("D", 30)));
        Assert.Null(Offer(Course("F"), ExamEventType.Special, Course("F", 12.5m)));
        Assert.Null(Offer(Course("C"), ExamEventType.Special));
        Assert.Null(Offer(Course("F", attempts: [ExamEntryType.Retake, ExamEntryType.Retake]), ExamEventType.Special));
    }

    [Fact]
    public void FREXM19_The_backlog_is_the_courses_with_F() =>
        Assert.Equal([4m, 2m], AttemptRule.Backlog([Course("F", 4), Course("D"), Course(null), Course("F", 2)]).Select(c => c.Credits));
}
