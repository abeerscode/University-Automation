using UA.Facade.DTO.Academics;

namespace UA.Facade.Interface.Academics;

/// <summary>The departments and their programs (FR-ACA-01).</summary>
public interface IProgramService
{
    /// <summary>The departments the user may see, in code order, with the values in force today.</summary>
    /// <exception cref="Framework.Exceptions.AccessDeniedException">The user may not see curricula.</exception>
    Task<IReadOnlyList<DepartmentProgramDto>> ListAsync(CancellationToken cancellationToken = default);

    /// <summary>One department, for the form that changes its program.</summary>
    /// <exception cref="Framework.Exceptions.AccessDeniedException">The user may not maintain programs there.</exception>
    /// <exception cref="Framework.Exceptions.NotFoundException">There is no such department.</exception>
    Task<DepartmentProgramDto> GetAsync(int departmentId, CancellationToken cancellationToken = default);

    /// <summary>Adds the department's program, or changes its code and name. The audit log keeps the old values.</summary>
    /// <exception cref="Framework.Exceptions.BusinessRuleException">The code or name is empty, too long or already used.</exception>
    /// <exception cref="Framework.Exceptions.ConcurrencyException">Someone changed the program in the meantime, or added one to the department.</exception>
    Task SaveAsync(SaveProgramRequest request, CancellationToken cancellationToken = default);
}
