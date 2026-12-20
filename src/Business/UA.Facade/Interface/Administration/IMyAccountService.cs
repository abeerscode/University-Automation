using UA.Facade.DTO.Administration;

namespace UA.Facade.Interface.Administration;

/// <summary>The signed-in person's own account: what the side menu and the page My account show (UI-11, UI-24).</summary>
public interface IMyAccountService
{
    /// <summary>The account of the signed-in person, with the roles in force today.</summary>
    /// <returns>Null for a visitor.</returns>
    Task<MyAccountDto?> GetAsync(CancellationToken cancellationToken = default);
}
