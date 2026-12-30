using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Examinations;
using UA.Entities.Examinations.Enums;

namespace UA.DataAccess.Data.Configurations.Examinations;

internal sealed class IssuedDocumentConfiguration : AuditableEntityConfiguration<IssuedDocument>
{
    protected override void ConfigureEntity(EntityTypeBuilder<IssuedDocument> builder)
    {
        builder.ToTable("IssuedDocument", "exm", table =>
        {
            table.HasCheckConstraint("CK_IssuedDocument_DocumentType", Checks.In<IssuedDocumentType>("DocumentType"));
            table.HasCheckConstraint("CK_IssuedDocument_Cgpa", "[Cgpa] IS NULL OR [Cgpa] BETWEEN 0 AND 4");
            table.HasCheckConstraint("CK_IssuedDocument_Degree",
                "[DocumentType] NOT IN (N'ProvisionalCertificate', N'OriginalCertificate') OR [DegreeName] IS NOT NULL");
            table.HasCheckConstraint("CK_IssuedDocument_Revoked", Checks.BothOrNeither("RevokedAt", "RevocationReason"));
        });
        builder.Property(e => e.DocumentNo).HasMaxLength(30);
        builder.Property(e => e.QrToken).HasColumnType("char(32)");
        builder.Property(e => e.StudentId).HasColumnType("char(8)");
        builder.Property(e => e.StudentName).HasMaxLength(200);
        builder.Property(e => e.ProgramName).HasMaxLength(200);
        builder.Property(e => e.Cgpa).HasPrecision(3, 2);
        builder.Property(e => e.DegreeName).HasMaxLength(200);
        builder.Property(e => e.RevocationReason).HasMaxLength(500);

        builder.HasIndex(e => e.DocumentNo).IsUnique();
        builder.HasIndex(e => e.QrToken).IsUnique();
        builder.HasIndex(e => new { e.StudentId, e.DocumentType });
        builder.HasIndex(e => e.SemesterResultId);
        builder.HasIndex(e => e.FileDocumentId);
        builder.HasIndex(e => e.ReplacesId);

        builder.HasOne(e => e.Student).WithMany().HasForeignKey(e => e.StudentId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.SemesterResult).WithMany().HasForeignKey(e => e.SemesterResultId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.FileDocument).WithMany().HasForeignKey(e => e.FileDocumentId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Replaces).WithMany().HasForeignKey(e => e.ReplacesId).OnDelete(DeleteBehavior.NoAction);
    }
}
