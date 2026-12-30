using UA.Entities.Academics.Enums;
using UA.Entities.Examinations.Enums;
using UA.Facade.Rules.Examinations;

namespace UA.Facade.Tests.Rules.Examinations;

/// <summary>Teacher 1 teaches sections 1 to 3; 2 to 5 are members of the committee; everybody else is from the panel.</summary>
public class ExamDutyRuleTests
{
    private const int Course = 7;
    private static readonly ExamPerson Teacher = Person(1);
    private static readonly ExamPerson Member = Person(2);
    private static readonly ExamPerson Panel = Person(20);
    private static readonly ExamPerson External = new(null, 1);

    private static ExamPerson Person(int facultyId) => new(facultyId, null);

    private static HeldDuty Duty(ExamDutyType type, ExamPerson person, string? part = null, int? section = null) => new(type, type == ExamDutyType.Tabulator ? null : Course, part, section, person);

    private static string? Problem(HeldDuty duty, CourseType? type = CourseType.Theory, bool twoParts = false, params HeldDuty[] held)
    {
        var context = new DutyContext(type, twoParts, [1, 2, 3], [Teacher], [Member, Person(3), Person(4), Person(5), External], held, 2);
        return ExamDutyRule.FindProblem(duty, context) is { } problem ? $"{problem.RuleId}: {problem.Message}" : null;
    }

    [Fact]
    public void BR31_A_course_has_two_question_setters()
    {
        var first = Duty(ExamDutyType.QuestionSetter, Teacher);

        Assert.Null(Problem(first));
        Assert.Null(Problem(Duty(ExamDutyType.QuestionSetter, Panel), held: first));
        Assert.StartsWith("FR-EXM-03: This person has this duty already", Problem(first, held: first), StringComparison.Ordinal);
        Assert.StartsWith("BR-31: The course has its 2", Problem(Duty(ExamDutyType.QuestionSetter, Member), held: [first, Duty(ExamDutyType.QuestionSetter, Panel)]), StringComparison.Ordinal);
    }

    [Fact]
    public void BR31_A_paper_with_two_parts_has_one_setter_for_each_part()
    {
        var a = Duty(ExamDutyType.QuestionSetter, Teacher, "A");

        Assert.Null(Problem(Duty(ExamDutyType.QuestionSetter, Panel, "B"), twoParts: true, held: a));
        Assert.Contains("Part A has its question setter", Problem(Duty(ExamDutyType.QuestionSetter, Panel, "A"), twoParts: true, held: a), StringComparison.Ordinal);
        Assert.Contains("sets the other part", Problem(Duty(ExamDutyType.QuestionSetter, Teacher, "B"), twoParts: true, held: a), StringComparison.Ordinal);
        Assert.Contains("Choose the part", Problem(Duty(ExamDutyType.QuestionSetter, Panel), twoParts: true), StringComparison.Ordinal);
        Assert.Contains("Choose the part", Problem(Duty(ExamDutyType.QuestionSetter, Panel, "C"), twoParts: true), StringComparison.Ordinal);
        Assert.Contains("no parts", Problem(a), StringComparison.Ordinal);
    }

    [Fact]
    public void BR31_The_first_examiner_is_the_course_teacher_and_the_second_somebody_else()
    {
        var first = Duty(ExamDutyType.FirstExaminer, Teacher);

        Assert.Null(Problem(first));
        Assert.StartsWith("BR-31: The first examiner is the course teacher", Problem(Duty(ExamDutyType.FirstExaminer, Panel)), StringComparison.Ordinal);
        Assert.Null(Problem(Duty(ExamDutyType.SecondExaminer, External), held: first));
        Assert.Contains("same scripts already", Problem(Duty(ExamDutyType.SecondExaminer, Teacher), held: first), StringComparison.Ordinal);
    }

    [Fact]
    public void BR31_Sections_and_parts_are_examined_separately()
    {
        var first = Duty(ExamDutyType.FirstExaminer, Teacher, section: 1);

        Assert.Null(Problem(Duty(ExamDutyType.SecondExaminer, Teacher, section: 2), held: first)); // other scripts
        Assert.Contains("same scripts already", Problem(Duty(ExamDutyType.SecondExaminer, Teacher), held: first), StringComparison.Ordinal); // all sections include section 1
        Assert.Contains("have this examiner already", Problem(Duty(ExamDutyType.FirstExaminer, Teacher), held: first), StringComparison.Ordinal);
        Assert.Contains("does not belong", Problem(Duty(ExamDutyType.SecondExaminer, Panel, section: 9)), StringComparison.Ordinal);
        Assert.Contains("does not belong", Problem(Duty(ExamDutyType.QuestionSetter, Panel, section: 1)), StringComparison.Ordinal);
        Assert.Null(Problem(Duty(ExamDutyType.SecondExaminer, Teacher, "B"), twoParts: true, held: Duty(ExamDutyType.FirstExaminer, Teacher, "A")));
    }

    [Fact]
    public void BR31_The_third_examiner_is_from_the_panel_and_no_member_or_tabulator()
    {
        Assert.Null(Problem(Duty(ExamDutyType.ThirdExaminer, Panel)));
        Assert.Contains("not a member", Problem(Duty(ExamDutyType.ThirdExaminer, Member)), StringComparison.Ordinal);
        Assert.Contains("tabulates", Problem(Duty(ExamDutyType.ThirdExaminer, Panel), held: Duty(ExamDutyType.Tabulator, Panel)), StringComparison.Ordinal);
        Assert.Contains("has its third examiner", Problem(Duty(ExamDutyType.ThirdExaminer, Person(21)), held: Duty(ExamDutyType.ThirdExaminer, Panel)), StringComparison.Ordinal);
        Assert.Contains("three different persons", Problem(Duty(ExamDutyType.ThirdExaminer, Panel), held: Duty(ExamDutyType.SecondExaminer, Panel)), StringComparison.Ordinal);
    }

    [Fact]
    public void BR32_A_committee_has_two_tabulators_from_this_university()
    {
        var one = Duty(ExamDutyType.Tabulator, Member);

        Assert.Null(Problem(one, null));
        Assert.Null(Problem(Duty(ExamDutyType.Tabulator, Panel), null, held: one));
        Assert.StartsWith("BR-32: The committee has its 2", Problem(Duty(ExamDutyType.Tabulator, Person(3)), null, held: [one, Duty(ExamDutyType.Tabulator, Panel)]), StringComparison.Ordinal);
        Assert.StartsWith("BR-32: A tabulator is a teacher", Problem(Duty(ExamDutyType.Tabulator, External), null), StringComparison.Ordinal);
    }

    [Fact]
    public void BR43_An_examiner_does_not_tabulate_and_a_question_setter_may()
    {
        Assert.StartsWith("BR-43", Problem(Duty(ExamDutyType.Tabulator, Panel), null, held: Duty(ExamDutyType.SecondExaminer, Panel)), StringComparison.Ordinal);
        Assert.StartsWith("BR-43", Problem(Duty(ExamDutyType.SecondExaminer, Panel), held: Duty(ExamDutyType.Tabulator, Panel)), StringComparison.Ordinal);
        Assert.Null(Problem(Duty(ExamDutyType.Tabulator, Panel), null, held: Duty(ExamDutyType.QuestionSetter, Panel)));
    }

    [Fact]
    public void BR15_The_committee_marks_a_viva_voce_and_other_courses_have_no_duty_here()
    {
        Assert.Null(Problem(Duty(ExamDutyType.VivaExaminer, Member), CourseType.VivaVoce));
        Assert.StartsWith("BR-15", Problem(Duty(ExamDutyType.VivaExaminer, Panel), CourseType.VivaVoce), StringComparison.Ordinal);
        Assert.Contains("does not have this duty", Problem(Duty(ExamDutyType.VivaExaminer, Member)), StringComparison.Ordinal);
        Assert.Contains("does not have this duty", Problem(Duty(ExamDutyType.QuestionSetter, Panel), CourseType.Sessional), StringComparison.Ordinal);
        Assert.Empty(ExamDutyRule.DutiesOf(CourseType.ProjectThesis));
    }

    [Fact]
    public void FREXM03_The_open_duties_are_named()
    {
        (int, string)[] sections = [(1, "A"), (2, "B"), (3, "C")];

        Assert.Equal(["2 question setters", "First examiner", "Second examiner"], ExamDutyRule.FindOpen(CourseType.Theory, false, sections, []));
        Assert.Equal(["1 question setter", "First examiner for section B, C"], ExamDutyRule.FindOpen(CourseType.Theory, false, sections,
            [Duty(ExamDutyType.QuestionSetter, Teacher), Duty(ExamDutyType.FirstExaminer, Teacher, section: 1), Duty(ExamDutyType.SecondExaminer, Panel)]));
        Assert.Equal(["First examiner of Part A", "Second examiner of Part A", "1 question setter of Part B", "First examiner of Part B", "Second examiner of Part B"],
            ExamDutyRule.FindOpen(CourseType.Theory, true, sections, [Duty(ExamDutyType.QuestionSetter, Teacher, "A")]));
        Assert.Equal(["Viva examiner"], ExamDutyRule.FindOpen(CourseType.VivaVoce, false, sections, []));
        Assert.Empty(ExamDutyRule.FindOpen(CourseType.Sessional, false, sections, []));
    }
}
