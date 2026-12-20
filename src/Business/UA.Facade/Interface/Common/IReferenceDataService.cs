using UA.Facade.DTO.Common;

namespace UA.Facade.Interface.Common;

/// <summary>Short lists for the choices on forms. They hold nothing confidential, so every signed-in user may read them.</summary>
public interface IReferenceDataService
{
    /// <summary>The active departments.</summary>
    Task<IReadOnlyList<DepartmentDto>> GetDepartmentsAsync(CancellationToken cancellationToken = default);

    /// <summary>Every role, by name.</summary>
    Task<IReadOnlyList<RoleDto>> GetRolesAsync(CancellationToken cancellationToken = default);

    /// <summary>The roles that a person may hold through an acting appointment (FR-SEC-05).</summary>
    Task<IReadOnlyList<RoleDto>> GetActingRolesAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ApprovalTypeDto>> GetApprovalTypesAsync(CancellationToken cancellationToken = default);

    /// <summary>The roles that the System Administrator gives; the others come with the account or an assignment.</summary>
    Task<IReadOnlyList<RoleDto>> GetAssignableRolesAsync(CancellationToken cancellationToken = default);
}
