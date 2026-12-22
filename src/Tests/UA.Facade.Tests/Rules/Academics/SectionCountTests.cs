using UA.Facade.Rules.Academics;

namespace UA.Facade.Tests.Rules.Academics;

public class SectionCountTests
{
    [Fact]
    public void BR03_Default_120_seats_in_sections_of_40_are_3_sections() => Assert.Equal(3, SectionCount.For(120, 40));

    [Theory]
    [InlineData(80, 40, 2)]
    [InlineData(121, 40, 4)]
    [InlineData(119, 40, 3)]
    [InlineData(40, 40, 1)]
    [InlineData(1, 40, 1)]
    [InlineData(0, 40, 0)]
    public void BR03_Seats_are_split_by_the_configured_section_size_and_the_last_section_takes_the_rest(int seats, int size, int sections) =>
        Assert.Equal(sections, SectionCount.For(seats, size));

    [Fact]
    public void BR03_Section_size_must_be_positive() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => SectionCount.For(120, 0));
}
