using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Academics;

namespace UA.DataAccess.Data.Configurations.Academics;

internal sealed class ClassSessionCorrectionConfiguration : AuditableEntityConfiguration<ClassSessionCorrection>
{
    protected override void ConfigureEntity(EntityTypeBuilder<ClassSessionCorrection> builder)
    {
        builder.ToTable("ClassSessionCorrection", "aca");
        builder.Property(e => e.Reason).HasMaxLength(500);

        builder.HasIndex(e => e.ClassSessionId);

        builder.HasOne(e => e.ClassSession).WithMany(p => p.Corrections).HasForeignKey(e => e.ClassSessionId).OnDelete(DeleteBehavior.NoAction);
    }
}
