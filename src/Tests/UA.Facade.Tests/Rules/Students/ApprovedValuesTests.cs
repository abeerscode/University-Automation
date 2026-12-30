using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Entities.Students;
using UA.Facade.Rules.Students;
using UA.Framework.Security;

namespace UA.Facade.Tests.Rules.Students;

public class ApprovedValuesTests
{
    [Fact]
    public void FRSTU16_A_replaced_email_is_named_although_the_log_hides_it()
    {
        var entry = Entry(ApprovedValues.AccountTable, (nameof(UserAccount.Email), AuditContext.HiddenValue, AuditContext.HiddenValue),
            (nameof(UserAccount.EmailVerifiedAt), "2026-01-01", null), (nameof(UserAccount.MobileNumber), AuditContext.HiddenValue, AuditContext.HiddenValue));

        Assert.Equal([new ApprovedValue(null, "Email", AuditContext.HiddenValue, AuditContext.HiddenValue)], ApprovedValues.Read(entry, of: null));
    }

    [Fact]
    public void FRSTU16_A_replaced_identity_number_is_named_although_the_log_hides_it()
    {
        var entry = Entry("stu.Student", (nameof(Student.IdentityNumberCiphertext), AuditContext.HiddenValue, AuditContext.HiddenValue));

        Assert.Equal([new ApprovedValue(null, "IdentityNumber", AuditContext.HiddenValue, AuditContext.HiddenValue)], ApprovedValues.Read(entry, of: null));
    }

    [Fact]
    public void FRSTU16_A_value_that_is_only_logged_with_the_change_is_left_out()
    {
        var entry = Entry("stu.Student", (nameof(Student.FatherName), "Abdul Karim", "Abdul Karim"), (nameof(Student.EarlierReadmissions), "0", "1"));

        Assert.Equal([new ApprovedValue(null, "EarlierReadmissions", "0", "1")], ApprovedValues.Read(entry, of: null));
    }

    private static AuditEntry Entry(string table, params (string Field, string? Old, string? New)[] changes)
    {
        var entry = new AuditEntry { EntityName = table, Action = AuditAction.Updated };
        foreach (var (field, old, @new) in changes)
            entry.Changes.Add(new AuditEntryChange { FieldName = field, OldValue = old, NewValue = @new });
        return entry;
    }
}
