using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Students;
using UA.Entities.Students.Enums;

namespace UA.DataAccess.Data.Configurations.Students;

/// <summary>The key is the student ID (BR-04), so the audit columns are mapped here and not by the common base class.</summary>
internal sealed class StudentConfiguration : IEntityTypeConfiguration<Student>
{
    public void Configure(EntityTypeBuilder<Student> builder)
    {
        builder.ToTable("Student", "stu", table =>
        {
            table.HasCheckConstraint("CK_Student_StudentId",
                "[StudentId] LIKE '[0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9]' AND RIGHT([StudentId], 3) <> '000'");
            table.HasCheckConstraint("CK_Student_Status", Checks.In<StudentStatus>("Status"));
            table.HasCheckConstraint("CK_Student_Gender", Checks.In<Gender>("Gender"));
            table.HasCheckConstraint("CK_Student_BloodGroup",
                "[BloodGroup] IN (N'A+', N'A-', N'B+', N'B-', N'AB+', N'AB-', N'O+', N'O-')");
            table.HasCheckConstraint("CK_Student_IdentityNumberType", Checks.In<IdentityNumberType>("IdentityNumberType"));
            table.HasCheckConstraint("CK_Student_IdentityNumber", Checks.BothOrNeither("IdentityNumberType", "IdentityNumberCiphertext"));
            table.HasCheckConstraint("CK_Student_EmergencyContact",
                "([EmergencyContactName] IS NULL AND [EmergencyContactRelation] IS NULL AND [EmergencyContactMobile] IS NULL) OR "
                + "([EmergencyContactName] IS NOT NULL AND [EmergencyContactRelation] IS NOT NULL AND [EmergencyContactMobile] IS NOT NULL)");
            table.HasCheckConstraint("CK_Student_Complete",
                "[ImportBatchId] IS NOT NULL OR ([NameBangla] IS NOT NULL AND [IdentityNumberType] IS NOT NULL AND "
                + "[PresentAddress] IS NOT NULL AND [PermanentAddress] IS NOT NULL AND [GuardianName] IS NOT NULL AND "
                + "[GuardianRelation] IS NOT NULL AND [GuardianMobile] IS NOT NULL AND [PhotoDocumentId] IS NOT NULL AND "
                + "[SignatureDocumentId] IS NOT NULL)");
        });
        builder.HasKey(e => e.StudentId);
        builder.HasAuditColumns();
        builder.Property(e => e.StudentId).HasMaxLength(8).IsFixedLength().IsUnicode(false);
        builder.Property(e => e.NameEnglish).HasMaxLength(200);
        builder.Property(e => e.NameBangla).HasMaxLength(200);
        builder.Property(e => e.FatherName).HasMaxLength(200);
        builder.Property(e => e.MotherName).HasMaxLength(200);
        builder.Property(e => e.Nationality).HasMaxLength(50).HasDefaultValue("Bangladeshi");
        builder.Property(e => e.BloodGroup).HasMaxLength(3);
        builder.Property(e => e.IdentityNumberCiphertext).HasMaxLength(64);
        builder.Property(e => e.PresentAddress).HasMaxLength(500);
        builder.Property(e => e.PermanentAddress).HasMaxLength(500);
        builder.Property(e => e.GuardianName).HasMaxLength(200);
        builder.Property(e => e.GuardianRelation).HasMaxLength(50);
        builder.Property(e => e.GuardianMobile).HasMaxLength(20);
        builder.Property(e => e.EmergencyContactName).HasMaxLength(200);
        builder.Property(e => e.EmergencyContactRelation).HasMaxLength(50);
        builder.Property(e => e.EmergencyContactMobile).HasMaxLength(20);

        builder.HasIndex(e => e.UserAccountId).IsUnique();
        builder.HasIndex(e => e.AdmissionBatchId);
        builder.HasIndex(e => new { e.SectionId, e.Status });
        builder.HasIndex(e => e.Status);
        builder.HasIndex(e => e.NameEnglish);
        builder.HasIndex(e => e.PhotoDocumentId);
        builder.HasIndex(e => e.SignatureDocumentId);
        builder.HasIndex(e => e.ImportBatchId);

        builder.HasOne(e => e.UserAccount).WithMany().HasForeignKey(e => e.UserAccountId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.AdmissionBatch).WithMany().HasForeignKey(e => e.AdmissionBatchId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.Section).WithMany().HasForeignKey(e => e.SectionId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.PhotoDocument).WithMany().HasForeignKey(e => e.PhotoDocumentId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.SignatureDocument).WithMany().HasForeignKey(e => e.SignatureDocumentId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(e => e.ImportBatch).WithMany().HasForeignKey(e => e.ImportBatchId).OnDelete(DeleteBehavior.NoAction);
    }
}
