using UA.Entities.Academics.Enums;
using UA.Entities.Common;

namespace UA.Entities.Academics;

/// <summary>The room master that class routines and seat plans share. (FR-ACA-10, SR-02)</summary>
public class Room : AuditableEntity
{
    public string Building { get; set; } = "";

    public string Name { get; set; } = "";

    public RoomType RoomType { get; set; }

    public short Capacity { get; set; }

    /// <summary>Required for an examination hall.</summary>
    public byte? SeatRows { get; set; }

    public byte? SeatColumns { get; set; }

    public bool IsActive { get; set; } = true;
}
