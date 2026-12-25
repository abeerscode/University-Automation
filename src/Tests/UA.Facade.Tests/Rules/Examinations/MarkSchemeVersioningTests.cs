using UA.Facade.Rules.Examinations;

namespace UA.Facade.Tests.Rules.Examinations;

public class MarkSchemeVersioningTests
{
    private static readonly SchemeVersion[] Versions =
    [
        new(1, new DateOnly(2000, 1, 1), true), new(2, new DateOnly(2027, 7, 1), false), new(3, new DateOnly(2027, 7, 1), true)
    ];

    [Theory]
    [InlineData("2027-01-01", 1)]
    [InlineData("2027-07-01", 3)] // from this day on, and not the one that was replaced
    [InlineData("2028-01-01", 3)]
    [InlineData("1999-07-01", null)]
    public void FREXM11_A_semester_has_the_version_in_force_on_its_first_day(string start, int? expected) =>
        Assert.Equal(expected, MarkSchemeVersioning.InForce(Versions, DateOnly.Parse(start, null))?.Id);
}
