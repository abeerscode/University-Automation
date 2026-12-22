using UA.Facade.DTO.Academics;
using UA.Framework.Common;

namespace UA.Facade.Interface.Academics;

/// <summary>The room master that class routines and seat plans share (FR-ACA-10, SR-02).</summary>
public interface IRoomService
{
    /// <summary>One page of rooms, by building and name.</summary>
    /// <exception cref="Framework.Exceptions.AccessDeniedException">The user may not maintain rooms.</exception>
    Task<PagedResult<RoomDto>> SearchAsync(RoomSearchRequest request, CancellationToken cancellationToken = default);

    /// <exception cref="Framework.Exceptions.NotFoundException">There is no such room.</exception>
    Task<RoomDto> GetAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Adds or changes a room. A room is never deleted, only taken out of use. Returns its ID.</summary>
    /// <exception cref="Framework.Exceptions.BusinessRuleException">A value is missing or wrong, or the building has a room of this name.</exception>
    /// <exception cref="Framework.Exceptions.ConcurrencyException">Someone changed the room in the meantime.</exception>
    Task<int> SaveAsync(SaveRoomRequest request, CancellationToken cancellationToken = default);
}
