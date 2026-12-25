using UA.Facade.Rules.Academics;

namespace UA.Facade.Tests.Rules.Academics;

public class EquivalenceRuleTests
{
    [Theory]
    [InlineData(1, 1, true, 1, 2, true, null)]
    [InlineData(1, 1, true, 1, 3, true, null)]
    [InlineData(1, 1, true, 2, 2, true, "different programs")]
    [InlineData(1, 2, true, 1, 1, true, "older version to a newer one")]
    [InlineData(1, 1, true, 1, 1, true, "older version to a newer one")]
    [InlineData(1, 1, false, 1, 2, true, "must be approved")]
    [InlineData(1, 1, true, 1, 2, false, "must be approved")]
    public void FRACA04_A_table_leads_from_an_older_to_a_newer_approved_version_of_one_program(
        int oldProgram, int oldNo, bool oldApproved, int newProgram, int newNo, bool newApproved, string? expected)
    {
        var problem = EquivalenceRule.FindPairProblem(oldProgram, oldNo, oldApproved, newProgram, newNo, newApproved);

        if (expected is null)
            Assert.Null(problem);
        else
            Assert.Contains(expected, problem);
    }

    [Fact]
    public void FRACA04_Proposes_only_the_courses_that_kept_their_code()
    {
        var proposal = EquivalenceRule.Propose([new(1, 10, "CSE 1101"), new(2, 11, "CSE 1102")], [new(5, 10, "CSE 1101"), new(6, 12, "CSE 1103")]);

        Assert.Equal([new KeyValuePair<int, int>(1, 5)], proposal);
    }

    [Fact]
    public void FRACA04_Names_the_courses_without_a_decision()
    {
        VersionCourse[] courses = [new(1, 10, "CSE 1101"), new(2, 11, "CSE 1102"), new(3, 12, "CSE 1103")];

        Assert.Contains("CSE 1101, CSE 1103", EquivalenceRule.FindOpenProblem(courses, new HashSet<int> { 2 }));
        Assert.Null(EquivalenceRule.FindOpenProblem(courses, new HashSet<int> { 1, 2, 3 }));
    }
}
