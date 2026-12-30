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

    [Theory]
    [InlineData("2027-01-01", "2027-07-01", "2027-01-01")] // the semester that starts today has started
    [InlineData("2027-06-30", "2027-07-01", "2027-01-01")]
    [InlineData("2027-07-01", "2028-01-01", "2027-07-01")]
    [InlineData("2027-12-31", "2028-01-01", "2027-07-01")]
    public void SR03_A_change_applies_from_the_next_semester_and_a_new_scheme_from_this_one(string today, string change, string newScheme)
    {
        Assert.Equal(DateOnly.Parse(change, null), MarkSchemeVersioning.StartOfChange(DateOnly.Parse(today, null)));
        Assert.Equal(DateOnly.Parse(newScheme, null), MarkSchemeVersioning.StartOfNewScheme(DateOnly.Parse(today, null)));
    }
}
