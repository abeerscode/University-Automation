using UA.Facade.DTO.Administration;

namespace UA.Facade.Interface.Administration;

/// <summary>The screen of the permission matrix (FR-SEC-03). Changes take effect with the next request of each user.</summary>
public interface IPermissionMatrixService
{
    Task<IReadOnlyList<RoleSummaryDto>> GetRolesAsync(CancellationToken cancellationToken = default);

    Task<RolePermissionsDto> GetRoleAsync(string roleCode, CancellationToken cancellationToken = default);

    Task SaveRoleAsync(SaveRolePermissionsRequest request, CancellationToken cancellationToken = default);
}
