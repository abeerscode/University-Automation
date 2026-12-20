namespace UA.Facade.Interface.Administration;

/// <summary>Makes the first System Administrator, who creates all other staff accounts (FR-SEC-04).</summary>
public interface IFirstAdministratorService
{
    /// <summary>
    /// When a System Administrator exists already, it only gives the account of the settings their email address, and only
    /// when that account has no address at all: without one it cannot receive the code of FR-SEC-02.
    /// </summary>
    /// <returns>False when there is no System Administrator and the settings to make one are missing or name a user name in use.</returns>
    Task<bool> EnsureExistsAsync(CancellationToken cancellationToken = default);
}
