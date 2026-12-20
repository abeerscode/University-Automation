using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Facade.Implementation.Common;
using UA.Facade.Tests.Fakes;
using UA.Framework.Security;

namespace UA.Facade.Tests.Services.Common;

public class AuditLogWriterTests
{
    [Fact]
    public async Task FRSEC05_An_opened_document_is_logged_with_the_person_and_the_appointment()
    {
        var entries = new List<AuditEntry>();
        var clock = new FixedClock();
        var writer = new AuditLogWriter(entries.AsRepository(), new FakeUser(7),
            new AuditContext { ActingAppointmentId = 9, SourceAddress = "203.0.113.9" }, clock);

        await writer.AddAsync(AuditAction.Viewed, "SEC", "sec.UploadedDocument", "4", new string('x', 600), TestContext.Current.CancellationToken);

        var entry = Assert.Single(entries);
        Assert.Equal((7, 9, AuditAction.Viewed, "SEC", "sec.UploadedDocument", "4", "203.0.113.9", clock.Now, 500),
            (entry.UserAccountId, entry.ActingAppointmentId, entry.Action, entry.ModuleCode, entry.EntityName, entry.EntityKey,
                entry.SourceAddress, entry.OccurredAt, entry.Summary!.Length));
    }
}
