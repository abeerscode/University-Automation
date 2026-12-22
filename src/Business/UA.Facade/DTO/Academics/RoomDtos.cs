namespace UA.Facade.DTO.Academics;

/// <param name="Text">Part of a room name or building.</param>
/// <param name="RoomType">Classroom, Laboratory or ExaminationHall; null for all.</param>
/// <param name="IsActive">Null for all.</param>
public sealed record RoomSearchRequest(string? Text, string? RoomType, bool? IsActive, int PageNumber);

/// <summary>One room of the room master (FR-ACA-10).</summary>
/// <param name="RowVersion">A change names it, so that two windows do not overwrite each other.</param>
public sealed record RoomDto(
    int Id, string Building, string Name, string RoomType, int Capacity, int? SeatRows, int? SeatColumns, bool IsActive, string RowVersion);

/// <summary>Adds a room, or changes it.</summary>
/// <param name="Id">Null to add a room.</param>
public sealed record SaveRoomRequest(
    int? Id, string? RowVersion, string Building, string Name, string RoomType, int Capacity, int? SeatRows, int? SeatColumns, bool IsActive);
