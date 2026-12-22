using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Faculty;
using UA.Entities.Faculty.Enums;

namespace UA.DataAccess.Data.Configurations.Faculty;

internal sealed class ExternalExaminerConfiguration : AuditableEntityConfiguration<ExternalExaminer>
{
    protected override void ConfigureEntity(EntityTypeBuilder<ExternalExaminer> builder)
    {
        builder.ToTable("ExternalExaminer", "fac", table =>
            table.HasCheckConstraint("CK_ExternalExaminer_Designation", Checks.In<Designation>("Designation")));
        builder.Property(e => e.NameEnglish).HasMaxLength(200);
        builder.Property(e => e.University).HasMaxLength(200);
        builder.Property(e => e.DepartmentName).HasMaxLength(150);
        builder.Property(e => e.IsActive).HasDefaultValue(true);

        builder.HasIndex(e => e.UserAccountId).IsUnique();
        builder.HasIndex(e => e.NameEnglish);

        builder.HasOne(e => e.UserAccount).WithMany().HasForeignKey(e => e.UserAccountId).OnDelete(DeleteBehavior.NoAction);
    }
}
