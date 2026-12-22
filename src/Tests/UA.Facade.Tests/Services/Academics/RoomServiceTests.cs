using NSubstitute;
using NSubstitute.ExceptionExtensions;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Facade.DTO.Academics;
using UA.Facade.Implementation.Academics;
using UA.Facade.Interface.Administration;
using UA.Facade.Tests.Fakes;
using UA.Framework.Exceptions;
using UA.Framework.Security;

namespace UA.Facade.Tests.Services.Academics;

public class RoomServiceTests
{
    private static readonly string Stamp = Convert.ToBase64String([1]);
    private readonly List<Room> _rooms =
    [
        new() { Id = 1, Building = "Main", Name = "301", RoomType = RoomType.Classroom, Capacity = 40, RowVersion = [1] },
        new() { Id = 2, Building = "Annex", Name = "Hall A", RoomType = RoomType.ExaminationHall, Capacity = 100, SeatRows = 10, SeatColumns = 10, RowVersion = [1] },
        new() { Id = 3, Building = "Main", Name = "Old lab", RoomType = RoomType.Laboratory, Capacity = 20, IsActive = false, RowVersion = [1] }
    ];
    private readonly IAccessService _access = Substitute.For<IAccessService>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly RoomService _service;

    public RoomServiceTests() => _service = new RoomService(_rooms.AsRepository(), _access, _unitOfWork);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task FRACA10_Lists_rooms_by_building_and_filters_them()
    {
        Assert.Equal([2, 1, 3], (await _service.SearchAsync(new RoomSearchRequest(null, null, null, 1), Token)).Items.Select(r => r.Id));
        Assert.Equal([1], (await _service.SearchAsync(new RoomSearchRequest(" Main ", null, true, 1), Token)).Items.Select(r => r.Id));
        Assert.Equal([2], (await _service.SearchAsync(new RoomSearchRequest(null, "ExaminationHall", null, 1), Token)).Items.Select(r => r.Id));
    }

    [Fact]
    public async Task FRACA10_Adds_a_hall_with_its_seats()
    {
        var id = await _service.SaveAsync(new SaveRoomRequest(null, null, " Annex ", " Hall B ", "ExaminationHall", 300, 20, 15, true), Token);

        var room = _rooms.Single(r => r.Id == id);
        Assert.Equal(("Annex", "Hall B", RoomType.ExaminationHall, (short)300, (byte?)20, (byte?)15, true),
            (room.Building, room.Name, room.RoomType, room.Capacity, room.SeatRows, room.SeatColumns, room.IsActive));
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task FRACA10_Takes_a_room_out_of_use_and_keeps_it()
    {
        await _service.SaveAsync(new SaveRoomRequest(1, Stamp, "Main", "301", "Classroom", 40, null, null, false), Token);

        Assert.False(_rooms.Single(r => r.Id == 1).IsActive);
        Assert.Equal(3, _rooms.Count);
    }

    [Theory]
    [InlineData("Main", "301", "Classroom", 40)] // taken
    [InlineData("", "302", "Classroom", 40)]
    [InlineData("Main", " ", "Classroom", 40)]
    [InlineData("Main", "302", "Garage", 40)]
    [InlineData("Main", "302", "7", 40)]
    [InlineData("Main", "302", "ExaminationHall", 40)] // no seats
    public async Task FRACA10_Refuses_a_wrong_or_duplicate_room(string building, string name, string type, int capacity)
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _service.SaveAsync(new SaveRoomRequest(null, null, building, name, type, capacity, null, null, true), Token));
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SR12_Refuses_an_outdated_change() =>
        await Assert.ThrowsAsync<ConcurrencyException>(() =>
            _service.SaveAsync(new SaveRoomRequest(1, "old", "Main", "301", "Classroom", 45, null, null, true), Token));

    [Fact]
    public async Task SR04_Only_those_who_maintain_rooms_get_in()
    {
        _access.RequireForAsync(Permissions.RoomManage, null, Arg.Any<CancellationToken>()).ThrowsAsync(new AccessDeniedException("No."));

        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.SearchAsync(new RoomSearchRequest(null, null, null, 1), Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.GetAsync(1, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() =>
            _service.SaveAsync(new SaveRoomRequest(null, null, "Main", "302", "Classroom", 40, null, null, true), Token));
    }
}
