using UA.Entities.Academics.Enums;

namespace UA.Facade.Rules.Academics;

/// <summary>
/// FR-ACA-10: every room has a capacity; an examination hall also has seat rows and columns, which seat plans use. Another
/// room may have them when it is used for examinations.
/// </summary>
public static class RoomSeating
{
    public const string RuleId = "FR-ACA-10";

    /// <summary>Returns the reason to refuse the numbers of a room, or null.</summary>
    public static string? FindProblem(RoomType type, int capacity, int? seatRows, int? seatColumns)
    {
        if (capacity is < 1 or > short.MaxValue)
            return $"The capacity must be between 1 and {short.MaxValue}. Enter the number of people the room holds.";
        if (seatRows is null != seatColumns is null)
            return "Seat rows and seat columns belong together. Enter both, or leave both empty.";
        if (seatRows is < 1 or > byte.MaxValue || seatColumns is < 1 or > byte.MaxValue)
            return $"Seat rows and seat columns must be between 1 and {byte.MaxValue}. Count the seats of the room again.";
        if (type != RoomType.ExaminationHall)
            return null;
        if (seatRows is null)
            return "An examination hall needs seat rows and seat columns, because seat plans use them. Enter both.";
        return capacity > seatRows * seatColumns
            ? $"{seatRows} rows of {seatColumns} seats give {seatRows * seatColumns} seats, fewer than the capacity of {capacity}. Lower the capacity or correct the rows and columns."
            : null;
    }
}
