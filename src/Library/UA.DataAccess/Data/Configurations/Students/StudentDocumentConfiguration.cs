using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Students;

namespace UA.DataAccess.Data.Configurations.Students;

internal sealed class StudentDocumentConfiguration : AuditableEntityConfiguration<StudentDocument>
{
    protected override void ConfigureEntity(EntityTypeBuilder<StudentDocument> builder)
    {
        builder.ToTable("StudentDocument", "stu");
        builder.Property(e => e.Title).HasMaxLength(200);
        builder.Property(e => e.IsActive).HasDefaultValue(true);

        builder.HasIndex(e => e.StudentId);
        builder.HasIndex(e => e.UploadedDocumentId).IsUnique();

        builder.HasOne(e => e.Student).WithMany(e => e.Documents).HasForeignKey(e => e.StudentId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.UploadedDocument).WithMany().HasForeignKey(e => e.UploadedDocumentId).OnDelete(DeleteBehavior.NoAction);
    }
}
