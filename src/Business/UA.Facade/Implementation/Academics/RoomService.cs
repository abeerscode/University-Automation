using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Facade.DTO.Academics;
using UA.Facade.Interface.Academics;
using UA.Facade.Interface.Administration;
using UA.Facade.Rules.Academics;
using UA.Framework.Common;
using UA.Framework.Exceptions;
using UA.Framework.Security;

namespace UA.Facade.Implementation.Academics;

/// <summary>FR-ACA-10. Rooms belong to the whole university, so the permission has no department scope.</summary>
internal sealed class RoomService(IRepository<Room> rooms, IAccessService access, IUnitOfWork unitOfWork) : IRoomService
{
    public async Task<PagedResult<RoomDto>> SearchAsync(RoomSearchRequest request, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.RoomManage, null, cancellationToken);
        var query = rooms.Query().AsNoTracking();
        if (!string.IsNullOrWhiteSpace(request.Text))
        {
            var text = request.Text.Trim();
            query = query.Where(r => r.Name.Contains(text) || r.Building.Contains(text));
        }
        if (FindType(request.RoomType) is { } type)
            query = query.Where(r => r.RoomType == type);
        if (request.IsActive is { } isActive)
            query = query.Where(r => r.IsActive == isActive);

        var total = await query.CountAsync(cancellationToken);
        var page = ListPaging.PageFor(request.PageNumber, total);
        var rows = await query.OrderBy(r => r.Building).ThenBy(r => r.Name)
            .Skip((page - 1) * ListPaging.PageSize).Take(ListPaging.PageSize).ToListAsync(cancellationToken);
        return new PagedResult<RoomDto>([.. rows.Select(ToDto)], page, ListPaging.PageSize, total);
    }

    public async Task<RoomDto> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.RoomManage, null, cancellationToken);
        return ToDto(await rooms.Query().AsNoTracking().SingleOrDefaultAsync(r => r.Id == id, cancellationToken) ?? throw NotFound());
    }

    public async Task<int> SaveAsync(SaveRoomRequest request, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.RoomManage, null, cancellationToken);
        var building = request.Building.Trim();
        var name = request.Name.Trim();
        if (building.Length is 0 or > 100)
            throw new BusinessRuleException(RoomSeating.RuleId, "The building must have 1 to 100 characters. Enter its name as people know it.");
        if (name.Length is 0 or > 50)
            throw new BusinessRuleException(RoomSeating.RuleId, "The room name must have 1 to 50 characters. Enter its name or number, for example 301.");
        var type = FindType(request.RoomType)
            ?? throw new BusinessRuleException(RoomSeating.RuleId, "This room type does not exist. Choose one from the list.");
        if (RoomSeating.FindProblem(type, request.Capacity, request.SeatRows, request.SeatColumns) is { } problem)
            throw new BusinessRuleException(RoomSeating.RuleId, problem);
        if (await rooms.Query().AnyAsync(r => r.Id != request.Id && r.Building == building && r.Name == name, cancellationToken))
            throw new BusinessRuleException(RoomSeating.RuleId, $"{building} already has a room {name}. Change that room, or enter another name.");

        Room room;
        if (request.Id is { } id)
        {
            room = await rooms.Query().SingleOrDefaultAsync(r => r.Id == id, cancellationToken) ?? throw NotFound();
            if (Convert.ToBase64String(room.RowVersion) != request.RowVersion)
                throw new ConcurrencyException();
        }
        else
        {
            room = new Room();
            await rooms.AddAsync(room, cancellationToken);
        }

        room.Building = building;
        room.Name = name;
        room.RoomType = type;
        room.Capacity = (short)request.Capacity;
        room.SeatRows = (byte?)request.SeatRows;
        room.SeatColumns = (byte?)request.SeatColumns;
        room.IsActive = request.IsActive;
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return room.Id;
    }

    private static RoomType? FindType(string? text) =>
        Enum.TryParse<RoomType>(text, out var type) && Enum.IsDefined(type) ? type : null;

    private static NotFoundException NotFound() => new("This room does not exist. Choose one from the list.");

    private static RoomDto ToDto(Room room) => new(
        room.Id, room.Building, room.Name, room.RoomType.ToString(), room.Capacity, room.SeatRows, room.SeatColumns, room.IsActive,
        Convert.ToBase64String(room.RowVersion));
}
