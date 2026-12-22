using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Academics;

namespace UA.DataAccess.Data.Configurations.Academics;

internal sealed class AcademicTermConfiguration : AuditableEntityConfiguration<AcademicTerm>
{
    protected override void ConfigureEntity(EntityTypeBuilder<AcademicTerm> builder)
    {
        builder.ToTable("AcademicTerm", "aca", table =>
        {
            table.HasCheckConstraint("CK_AcademicTerm_CalendarYear", "[CalendarYear] BETWEEN 2000 AND 2100");
            table.HasCheckConstraint("CK_AcademicTerm_SemesterNo", "[SemesterNo] IN (1, 2)");
        });

        builder.HasIndex(e => new { e.CalendarYear, e.SemesterNo }).IsUnique();
    }
}
