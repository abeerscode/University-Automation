using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Facade.DTO.Common;
using UA.Facade.Interface.Common;

namespace UA.Facade.Implementation.Common;

internal sealed class ReferenceDataService(
    IRepository<Department> departments, IRepository<Role> roles, IRepository<ApprovalType> approvalTypes) : IReferenceDataService
{
    public async Task<IReadOnlyList<DepartmentDto>> GetDepartmentsAsync(CancellationToken cancellationToken = default) =>
        await departments.Query().AsNoTracking().Where(d => d.IsActive).OrderBy(d => d.IdCode)
            .Select(d => new DepartmentDto(d.Id, d.Code, d.Name)).ToListAsync(cancellationToken);

    public Task<IReadOnlyList<RoleDto>> GetRolesAsync(CancellationToken cancellationToken = default) =>
        GetRolesAsync(roles.Query(), cancellationToken);

    public Task<IReadOnlyList<RoleDto>> GetAssignableRolesAsync(CancellationToken cancellationToken = default) =>
        GetRolesAsync(roles.Query().Where(r => r.GrantedThrough == RoleGrant.Administrator), cancellationToken);

    public Task<IReadOnlyList<RoleDto>> GetActingRolesAsync(CancellationToken cancellationToken = default) =>
        GetRolesAsync(roles.Query().Where(r => r.CanBeActing), cancellationToken);

    public async Task<IReadOnlyList<ApprovalTypeDto>> GetApprovalTypesAsync(CancellationToken cancellationToken = default) =>
        await approvalTypes.Query().AsNoTracking().Where(t => t.IsActive).OrderBy(t => t.Name)
            .Select(t => new ApprovalTypeDto(t.Code, t.Name)).ToListAsync(cancellationToken);

    private static async Task<IReadOnlyList<RoleDto>> GetRolesAsync(IQueryable<Role> query, CancellationToken cancellationToken) =>
        await query.AsNoTracking().OrderBy(r => r.Name)
            .Select(r => new RoleDto(r.Code, r.Name, r.ScopeType == RoleScopeType.Department)).ToListAsync(cancellationToken);
}
