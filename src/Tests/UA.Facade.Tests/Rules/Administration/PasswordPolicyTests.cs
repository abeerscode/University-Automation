using UA.Facade.Rules.Administration;

namespace UA.Facade.Tests.Rules.Administration;

public class PasswordPolicyTests
{
    [Theory]
    [InlineData("Abcdefgh1z")] // exactly 10 characters
    [InlineData("Correct-Horse-1")]
    [InlineData("Aa1বাংলাবাংলা")]
    public void FRSEC01_Strong_password_is_accepted(string password) =>
        Assert.Empty(PasswordPolicy.FindProblems(password));

    [Theory]
    [InlineData("Abcdefg1z", "at least 10 characters")] // 9 characters
    [InlineData("abcdefgh1z", "upper case")]
    [InlineData("ABCDEFGH1Z", "lower case")]
    [InlineData("Abcdefghiz", "digit")]
    [InlineData("Password123", "common passwords")]
    [InlineData("Qwerty123456", "common passwords")]
    [InlineData("#1Princess", "common passwords")] // the list escapes a leading "#"
    public void FRSEC01_Weak_password_is_refused_for_one_reason(string password, string reason) =>
        Assert.Contains(reason, Assert.Single(PasswordPolicy.FindProblems(password)), StringComparison.Ordinal);

    [Fact]
    public void FRSEC01_Every_missing_part_is_named() =>
        Assert.Equal(4, PasswordPolicy.FindProblems("").Count);
}
