using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;

namespace UA.DataAccess.Data.Configurations.Academics;

internal sealed class CalendarEventConfiguration : AuditableEntityConfiguration<CalendarEvent>
{
    protected override void ConfigureEntity(EntityTypeBuilder<CalendarEvent> builder)
    {
        builder.ToTable("CalendarEvent", "aca", table =>
        {
            table.HasCheckConstraint("CK_CalendarEvent_EventType", Checks.In<CalendarEventType>("EventType"));
            table.HasCheckConstraint("CK_CalendarEvent_EndDate", "[EndDate] >= [StartDate]");
            table.HasCheckConstraint("CK_CalendarEvent_SingleDay",
                "[EventType] NOT IN (N'LastRegistrationDay', N'AttendanceLock', N'ResultDue', N'SemesterFeeDue', N'ExaminationFeeDue') OR [EndDate] = [StartDate]");
            table.HasCheckConstraint("CK_CalendarEvent_Cancelled", "[CancelledAt] IS NULL OR [EventType] = N'Holiday'");
            table.HasCheckConstraint("CK_CalendarEvent_Title",
                "([EventType] = N'Holiday' AND [Title] IS NOT NULL) OR ([EventType] <> N'Holiday' AND [Title] IS NULL)");
        });
        builder.Property(e => e.Title).HasMaxLength(200);

        builder.HasIndex(e => new { e.AcademicTermId, e.EventType }, "UX_CalendarEvent_AcademicTermId_EventType")
            .IsUnique().HasFilter("[EventType] <> N'Holiday'");
        builder.HasIndex(e => new { e.AcademicTermId, e.StartDate, e.Title }, "UX_CalendarEvent_Holiday")
            .IsUnique().HasFilter("[EventType] = N'Holiday' AND [CancelledAt] IS NULL");
        builder.HasIndex(e => new { e.AcademicTermId, e.StartDate });
        builder.HasIndex(e => e.StartDate);

        builder.HasOne(e => e.AcademicTerm).WithMany(t => t.Events).HasForeignKey(e => e.AcademicTermId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
