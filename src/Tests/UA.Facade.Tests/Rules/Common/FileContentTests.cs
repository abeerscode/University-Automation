using UA.Facade.Rules.Common;

namespace UA.Facade.Tests.Rules.Common;

public class FileContentTests
{
    [Theory]
    [InlineData("255044462D312E37", "application/pdf")]
    [InlineData("FFD8FFE000104A46", "image/jpeg")]
    [InlineData("89504E470D0A1A0A", "image/png")]
    [InlineData("3C68746D6C3E", null)] // <html>
    [InlineData("4D5A9000", null)] // a Windows program
    [InlineData("89504E47", null)]
    [InlineData("", null)]
    public void SR20_The_type_comes_from_the_content(string hex, string? contentType) =>
        Assert.Equal(contentType, FileContent.DetectType(Convert.FromHexString(hex)));
}
