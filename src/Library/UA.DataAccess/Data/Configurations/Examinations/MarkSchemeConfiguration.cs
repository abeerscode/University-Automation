using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.DataAccess.Data.Seed;
using UA.Entities.Academics.Enums;
using UA.Entities.Examinations;

namespace UA.DataAccess.Data.Configurations.Examinations;

internal sealed class MarkSchemeConfiguration : AuditableEntityConfiguration<MarkScheme>
{
    protected override void ConfigureEntity(EntityTypeBuilder<MarkScheme> builder)
    {
        builder.ToTable("MarkScheme", "exm", table =>
            table.HasCheckConstraint("CK_MarkScheme_CourseType", Checks.In<CourseType>("CourseType")));
        builder.Property(e => e.Id).HasReservedSeedIds();
        builder.Property(e => e.Name).HasMaxLength(100);
        builder.Property(e => e.IsActive).HasDefaultValue(true);

        builder.HasIndex(e => new { e.DepartmentId, e.Name }).IsUnique();
        // aca.CurriculumCourse refers to (Id, CourseType).
        builder.HasAlternateKey(e => new { e.Id, e.CourseType }).HasName("UX_MarkScheme_Id_CourseType");
        builder.HasIndex(e => new { e.DepartmentId, e.CourseType });

        builder.HasOne(e => e.Department).WithMany().HasForeignKey(e => e.DepartmentId).OnDelete(DeleteBehavior.NoAction);

        builder.HasData(AcademicsSeed.MarkSchemes);
    }
}
