using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;

namespace UA.DataAccess.Data.Configurations.Academics;

internal sealed class ClassSessionConfiguration : AuditableEntityConfiguration<ClassSession>
{
    protected override void ConfigureEntity(EntityTypeBuilder<ClassSession> builder)
    {
        builder.ToTable("ClassSession", "aca", table =>
        {
            table.HasCheckConstraint("CK_ClassSession_Status", Checks.In<ClassStatus>("Status"));
            table.HasCheckConstraint("CK_ClassSession_Planned", "[Status] <> N'Planned' OR [RoutineSlotId] IS NULL");
            table.HasCheckConstraint("CK_ClassSession_MakeUp",
                "[MakesUpForId] IS NULL OR ([RoutineSlotId] IS NULL AND [MakesUpForId] <> [Id])");
            table.HasCheckConstraint("CK_ClassSession_Times", "[EndTime] > [StartTime]");
            table.HasCheckConstraint("CK_ClassSession_Cancelled",
                "([Status] = N'Cancelled' AND [CancellationReason] IS NOT NULL) OR ([Status] <> N'Cancelled' AND [CancellationReason] IS NULL)");
            table.HasCheckConstraint("CK_ClassSession_Recorded",
                "([Status] = N'Planned' AND [RecordedAt] IS NULL) OR ([Status] <> N'Planned' AND [RecordedAt] IS NOT NULL)");
        });
        builder.Property(e => e.StartTime).HasPrecision(0);
        builder.Property(e => e.EndTime).HasPrecision(0);
        builder.Property(e => e.CancellationReason).HasMaxLength(500);

        builder.HasAlternateKey(e => new { e.Id, e.OfferingId }).HasName("UX_ClassSession_Id_OfferingId");
        builder.HasIndex(e => new { e.RoutineSlotId, e.ClassDate }).IsUnique()
            .HasFilter("[RoutineSlotId] IS NOT NULL");
        builder.HasIndex(e => new { e.OfferingId, e.ClassDate, e.StartTime }).IsUnique()
            .HasFilter("[RoutineSlotId] IS NULL AND [Status] <> N'Cancelled'");
        builder.HasIndex(e => e.MakesUpForId).IsUnique()
            .HasFilter("[MakesUpForId] IS NOT NULL AND [Status] <> N'Cancelled'");
        builder.HasIndex(e => new { e.OfferingId, e.ClassDate });
        builder.HasIndex(e => new { e.RoutineSlotId, e.OfferingId });
        builder.HasIndex(e => new { e.MakesUpForId, e.OfferingId });
        builder.HasIndex(e => new { e.ClassDate, e.RoomId });
        builder.HasIndex(e => e.RoomId);
        builder.HasIndex(e => new { e.FacultyId, e.ClassDate });

        builder.HasOne(e => e.Offering).WithMany().HasForeignKey(e => e.OfferingId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Room).WithMany().HasForeignKey(e => e.RoomId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Faculty).WithMany().HasForeignKey(e => e.FacultyId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.RoutineSlot).WithMany().HasForeignKey(e => new { e.RoutineSlotId, e.OfferingId })
            .HasPrincipalKey(p => new { p.Id, p.OfferingId }).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.MakesUpFor).WithMany().HasForeignKey(e => new { e.MakesUpForId, e.OfferingId })
            .HasPrincipalKey(p => new { p.Id, p.OfferingId }).OnDelete(DeleteBehavior.NoAction);
    }
}
