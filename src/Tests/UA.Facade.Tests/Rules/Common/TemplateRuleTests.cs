using UA.DataAccess.Interface.Common;
using UA.Entities.Administration.Enums;
using UA.Facade.Rules.Common;

namespace UA.Facade.Tests.Rules.Common;

public class TemplateRuleTests
{
    private const string Reset = "SEC.PasswordResetRequested";

    private static string? Find(NotificationChannel channel, string? subject, string body, bool isEnabled = true, string code = "EXM.ResultPublished") =>
        TemplateRule.FindProblem(code, channel, subject, body, isEnabled, code == "Test" ? ["TotalMarks", "Amount"] : NotificationPlaceholders.For(code));

    [Fact]
    public void FRSEC15_A_text_with_known_placeholders_is_accepted()
    {
        Assert.Null(Find(NotificationChannel.Email, "ফলাফল", "Dear {{RecipientName}}, {{Examination}} is out."));
        Assert.Null(Find(NotificationChannel.Sms, null, "{{Examination}} is out.", isEnabled: false));
    }

    [Theory]
    [InlineData("{{Wrong}}", "no placeholder {{Wrong}}")]
    [InlineData("{{ Examination }}", "not written correctly")]
    [InlineData("{{Examination}", "not written correctly")]
    [InlineData("", "needs a text")]
    public void FRSEC15_A_wrong_text_is_refused(string body, string cause) => Assert.Contains(cause, Find(NotificationChannel.Email, "Title", body));

    [Fact]
    public void FRSEC15_Only_an_SMS_has_no_title() => Assert.Contains("title", Find(NotificationChannel.Email, "", "Text"));

    [Fact]
    public void NFRPRV04_Marks_and_amounts_are_not_sent_by_SMS()
    {
        Assert.Contains("never sent by SMS", Find(NotificationChannel.Sms, null, "You have {{TotalMarks}}", code: "Test"));
        Assert.Contains("never sent by SMS", Find(NotificationChannel.Sms, null, "Pay {{Amount}}", code: "Test"));
        Assert.Null(Find(NotificationChannel.Email, "Due", "Pay {{Amount}}", code: "Test"));
    }

    [Fact]
    public void NFRINT08_The_message_in_the_portal_stays_on() =>
        Assert.Contains("cannot be switched off", Find(NotificationChannel.InApp, "Title", "Text", isEnabled: false));

    [Fact]
    public void FRSEC01_The_reset_link_stands_only_in_the_text_to_the_person()
    {
        Assert.Null(Find(NotificationChannel.Email, "Password", "Open {{Link}}", code: Reset));
        Assert.Contains("Add it to the text", Find(NotificationChannel.Email, "Password", "Hello", code: Reset));
        Assert.Contains("must not stand in the title", Find(NotificationChannel.Email, "{{Link}}", "Open {{Link}}", code: Reset));
        Assert.Contains("not shown in the portal", Find(NotificationChannel.InApp, "Password", "Open {{Link}}", code: Reset));
        Assert.Contains("Leave it switched on", Find(NotificationChannel.Email, "Password", "Open {{Link}}", isEnabled: false, code: Reset));
        Assert.Contains("{{Code}}", Find(NotificationChannel.Sms, null, "Hello", code: "SEC.VerificationCode"));
        Assert.Contains("Leave it switched on", Find(NotificationChannel.Sms, null, "{{Code}}", isEnabled: false, code: "SEC.VerificationCode")); // FR-SEC-02
        Assert.Null(Find(NotificationChannel.Sms, null, "{{Code}}", code: "SEC.VerificationCode"));
    }

    [Fact]
    public void NFRINT08_A_long_title_is_cut_to_one_line_of_200_characters()
    {
        var title = MessageTemplate.RenderTitle("New: {{NoticeTitle}}", new Dictionary<string, string> { ["NoticeTitle"] = "a\nb" + new string('x', 300) });

        Assert.Equal(200, title.Length);
        Assert.StartsWith("New: a b", title);
        Assert.EndsWith("…", title);
    }
}
