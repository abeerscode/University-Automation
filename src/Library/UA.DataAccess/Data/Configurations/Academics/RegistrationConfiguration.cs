using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;

namespace UA.DataAccess.Data.Configurations.Academics;

internal sealed class RegistrationConfiguration : AuditableEntityConfiguration<Registration>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Registration> builder)
    {
        builder.ToTable("Registration", "aca", table =>
        {
            table.HasCheckConstraint("CK_Registration_Status", Checks.In<RegistrationStatus>("Status"));
            table.HasCheckConstraint("CK_Registration_Submitted",
                "([Status] <> N'Provisional' OR [SubmittedAt] IS NULL) AND ([Status] NOT IN (N'Submitted', N'Confirmed') OR [SubmittedAt] IS NOT NULL)");
            table.HasCheckConstraint("CK_Registration_Confirmed",
                "([Status] <> N'Confirmed' OR [ConfirmedAt] IS NOT NULL) AND ([Status] NOT IN (N'Provisional', N'Submitted') OR [ConfirmedAt] IS NULL)");
            table.HasCheckConstraint("CK_Registration_Late", "[IsLate] = 0 OR [SubmittedAt] IS NOT NULL");
            table.HasCheckConstraint("CK_Registration_Cancelled",
                "([Status] = N'Cancelled' AND [CancelledAt] IS NOT NULL AND [CancellationReason] IS NOT NULL) OR ([Status] <> N'Cancelled' AND [CancelledAt] IS NULL AND [CancellationReason] IS NULL)");
            table.HasCheckConstraint("CK_Registration_LateFine", "[LateFineDueId] IS NULL OR [IsLate] = 1");
        });
        builder.Property(e => e.StudentId).HasColumnType("char(8)");
        builder.Property(e => e.CancellationReason).HasMaxLength(500);

        builder.HasAlternateKey(e => new { e.Id, e.AcademicTermId }).HasName("UX_Registration_Id_AcademicTermId");
        builder.HasIndex(e => new { e.StudentId, e.AcademicTermId }).IsUnique()
            .HasFilter("[Status] <> N'Cancelled'");
        builder.HasIndex(e => e.StudentId);
        builder.HasIndex(e => new { e.AcademicTermId, e.Status });
        builder.HasIndex(e => new { e.SectionId, e.AcademicTermId });

        builder.HasOne(e => e.Student).WithMany().HasForeignKey(e => e.StudentId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.AcademicTerm).WithMany().HasForeignKey(e => e.AcademicTermId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Section).WithMany().HasForeignKey(e => e.SectionId).OnDelete(DeleteBehavior.NoAction);

        // FIN1
        builder.HasIndex(e => e.SemesterFeeDueId).IsUnique().HasFilter("[SemesterFeeDueId] IS NOT NULL");
        builder.HasOne(e => e.SemesterFeeDue).WithOne().HasForeignKey<Registration>(e => e.SemesterFeeDueId).OnDelete(DeleteBehavior.NoAction);
        builder.HasIndex(e => e.LateFineDueId).IsUnique().HasFilter("[LateFineDueId] IS NOT NULL");
        builder.HasOne(e => e.LateFineDue).WithOne().HasForeignKey<Registration>(e => e.LateFineDueId).OnDelete(DeleteBehavior.NoAction);
    }
}
