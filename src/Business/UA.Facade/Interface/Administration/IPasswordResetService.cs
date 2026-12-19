using UA.Facade.DTO.Administration;

namespace UA.Facade.Interface.Administration;

/// <summary>Password reset through a link by email or SMS (FR-SEC-01).</summary>
public interface IPasswordResetService
{
    /// <summary>Sends the link when the account exists and may be used. The caller cannot tell whether it did.</summary>
    Task RequestAsync(string userName, CancellationToken cancellationToken = default);

    /// <summary>Sets the new password, which ends every open session of the account.</summary>
    Task ResetAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default);
}
