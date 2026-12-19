using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Administration;

namespace UA.DataAccess.Data.Configurations.Administration;

internal sealed class NoticeConfiguration : AuditableEntityConfiguration<Notice>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Notice> builder)
    {
        builder.ToTable("Notice", "sec");
    }
}
