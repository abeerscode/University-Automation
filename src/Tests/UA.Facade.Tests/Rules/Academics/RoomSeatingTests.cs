using UA.Entities.Academics.Enums;
using UA.Facade.Rules.Academics;

namespace UA.Facade.Tests.Rules.Academics;

public class RoomSeatingTests
{
    [Theory]
    [InlineData(RoomType.Classroom, 1, null, null)]
    [InlineData(RoomType.Classroom, 60, 5, 10)] // the seats of another room only serve examinations
    [InlineData(RoomType.Laboratory, 30, null, null)]
    [InlineData(RoomType.ExaminationHall, 100, 10, 10)]
    [InlineData(RoomType.ExaminationHall, 400, 20, 20)]
    public void FRACA10_Accepts_a_room(RoomType type, int capacity, int? rows, int? columns) =>
        Assert.Null(RoomSeating.FindProblem(type, capacity, rows, columns));

    [Theory]
    [InlineData(RoomType.Classroom, 0, null, null, "capacity")]
    [InlineData(RoomType.Classroom, 32768, null, null, "capacity")]
    [InlineData(RoomType.Classroom, 40, 5, null, "belong together")]
    [InlineData(RoomType.Classroom, 40, null, 5, "belong together")]
    [InlineData(RoomType.Classroom, 40, 0, 5, "between 1 and 255")]
    [InlineData(RoomType.Classroom, 40, 5, 256, "between 1 and 255")]
    [InlineData(RoomType.ExaminationHall, 40, null, null, "needs seat rows")]
    [InlineData(RoomType.ExaminationHall, 101, 10, 10, "fewer than the capacity")]
    public void FRACA10_Refuses_wrong_numbers(RoomType type, int capacity, int? rows, int? columns, string expected) =>
        Assert.Contains(expected, RoomSeating.FindProblem(type, capacity, rows, columns));
}
