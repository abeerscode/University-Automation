using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UA.DataAccess.Data.Configurations.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;

namespace UA.DataAccess.Data.Configurations.Academics;

internal sealed class RoomConfiguration : AuditableEntityConfiguration<Room>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Room> builder)
    {
        builder.ToTable("Room", "aca", table =>
        {
            table.HasCheckConstraint("CK_Room_RoomType", Checks.In<RoomType>("RoomType"));
            table.HasCheckConstraint("CK_Room_Capacity", "[Capacity] >= 1");
            table.HasCheckConstraint("CK_Room_Seats",
                "([SeatRows] IS NULL AND [SeatColumns] IS NULL) OR ([SeatRows] IS NOT NULL AND [SeatColumns] IS NOT NULL AND [SeatRows] >= 1 AND [SeatColumns] >= 1)");
            // The casts matter: tinyint times tinyint would overflow above 255 seats.
            table.HasCheckConstraint("CK_Room_Hall",
                "[RoomType] <> N'ExaminationHall' OR ([SeatRows] IS NOT NULL AND [SeatColumns] IS NOT NULL AND [Capacity] <= CAST([SeatRows] AS int) * CAST([SeatColumns] AS int))");
        });
        builder.Property(e => e.Building).HasMaxLength(100);
        builder.Property(e => e.Name).HasMaxLength(50);
        builder.Property(e => e.IsActive).HasDefaultValue(true);

        builder.HasIndex(e => new { e.Building, e.Name }).IsUnique();
        builder.HasIndex(e => new { e.RoomType, e.IsActive });
    }
}
