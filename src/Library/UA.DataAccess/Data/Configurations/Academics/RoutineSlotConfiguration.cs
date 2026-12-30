using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Academics;

namespace UA.DataAccess.Data.Configurations.Academics;

internal sealed class RoutineSlotConfiguration : AuditableEntityConfiguration<RoutineSlot>
{
    protected override void ConfigureEntity(EntityTypeBuilder<RoutineSlot> builder)
    {
        builder.ToTable("RoutineSlot", "aca", table =>
        {
            table.HasCheckConstraint("CK_RoutineSlot_DayOfWeek", Checks.In<DayOfWeek>("DayOfWeek"));
            table.HasCheckConstraint("CK_RoutineSlot_EffectiveTo", "[EffectiveTo] IS NULL OR [EffectiveTo] >= [EffectiveFrom]");
        });

        builder.HasAlternateKey(e => new { e.Id, e.OfferingId }).HasName("UX_RoutineSlot_Id_OfferingId");
        builder.HasIndex(e => new { e.ClassRoutineId, e.AcademicTermId });
        builder.HasIndex(e => new { e.OfferingId, e.AcademicTermId });
        builder.HasIndex(e => new { e.AcademicTermId, e.DayOfWeek });
        builder.HasIndex(e => new { e.FacultyId, e.AcademicTermId });
        builder.HasIndex(e => new { e.RoomId, e.AcademicTermId });
        builder.HasIndex(e => e.FirstPeriodId);
        builder.HasIndex(e => e.LastPeriodId);

        builder.HasOne(e => e.Faculty).WithMany().HasForeignKey(e => e.FacultyId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Room).WithMany().HasForeignKey(e => e.RoomId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.FirstPeriod).WithMany().HasForeignKey(e => e.FirstPeriodId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.LastPeriod).WithMany().HasForeignKey(e => e.LastPeriodId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ClassRoutine).WithMany(p => p.Slots).HasForeignKey(e => new { e.ClassRoutineId, e.AcademicTermId })
            .HasPrincipalKey(p => new { p.Id, p.AcademicTermId }).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Offering).WithMany().HasForeignKey(e => new { e.OfferingId, e.AcademicTermId })
            .HasPrincipalKey(p => new { p.Id, p.AcademicTermId }).OnDelete(DeleteBehavior.NoAction);
    }
}
