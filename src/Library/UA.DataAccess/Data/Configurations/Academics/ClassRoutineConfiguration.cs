using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Academics;

namespace UA.DataAccess.Data.Configurations.Academics;

internal sealed class ClassRoutineConfiguration : AuditableEntityConfiguration<ClassRoutine>
{
    protected override void ConfigureEntity(EntityTypeBuilder<ClassRoutine> builder)
    {
        builder.ToTable("ClassRoutine", "aca", table =>
        {
            table.HasCheckConstraint("CK_ClassRoutine_Published", Checks.BothOrNeither("PublishedAt", "PublishedBy"));
        });

        builder.HasAlternateKey(e => new { e.Id, e.AcademicTermId }).HasName("UX_ClassRoutine_Id_AcademicTermId");
        builder.HasIndex(e => new { e.AcademicTermId, e.SectionId }).IsUnique();
        builder.HasIndex(e => e.SectionId);
        builder.HasIndex(e => e.PublishedBy);

        builder.HasOne(e => e.AcademicTerm).WithMany().HasForeignKey(e => e.AcademicTermId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Section).WithMany().HasForeignKey(e => e.SectionId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.PublishedByUser).WithMany().HasForeignKey(e => e.PublishedBy).OnDelete(DeleteBehavior.NoAction);
    }
}
