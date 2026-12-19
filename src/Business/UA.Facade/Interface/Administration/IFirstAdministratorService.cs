namespace UA.Facade.Interface.Administration;

/// <summary>Makes the first System Administrator, who creates all other staff accounts (FR-SEC-04).</summary>
public interface IFirstAdministratorService
{
    /// <summary>Does nothing when a System Administrator exists already.</summary>
    /// <returns>False when there is no System Administrator and the settings to make one are missing or name a user name in use.</returns>
    Task<bool> EnsureExistsAsync(CancellationToken cancellationToken = default);
}
