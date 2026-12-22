using UA.Facade.DTO.Common;

namespace UA.Facade.Interface.Common;

/// <summary>The first page after sign-in (UI-26): the boxes of every role the user holds (UI-23) and the latest notices.</summary>
public interface IDashboardService
{
    Task<DashboardDto> GetAsync(CancellationToken cancellationToken = default);
}
