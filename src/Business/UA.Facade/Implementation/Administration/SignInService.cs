using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Administration;
using UA.Facade.DTO.Administration;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Interface.Integration;
using UA.Facade.Rules.Administration;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Administration;

internal sealed class SignInService(
    IRepository<UserAccount> accounts, IRepository<UserRole> userRoles, IRepository<ActingAppointment> appointments, IUnitOfWork unitOfWork,
    IConfigurationParameterService parameters, IPasswordHasher passwordHasher, IClock clock) : ISignInService
{
    private const string RuleId = "FR-SEC-01";
    private const int MaxAttempts = 5;

    public async Task<SignInResultDto> SignInAsync(SignInRequest request, CancellationToken cancellationToken = default)
    {
        var userName = request.UserName.Trim();
        var account = await accounts.Query().AsNoTracking().SingleOrDefaultAsync(a => a.UserName == userName, cancellationToken);
        if (account?.PasswordHash is null)
        {
            // As slow as checking a password, so the time taken does not show that the account is missing.
            passwordHasher.Hash(request.Password);
            throw WrongCredentials();
        }

        if (SignInLockout.IsLocked(account.LockedUntil, clock.Now))
            throw Locked(account.LockedUntil!.Value);

        // Read before the save, so that a failure here leaves no recorded sign-in without a session.
        var timeout = await GetSessionTimeoutAsync(cancellationToken);
        var isRightPassword = passwordHasher.Verify(request.Password, account.PasswordHash);
        await RecordAttemptAsync(account, isRightPassword, cancellationToken);
        return new SignInResultDto(await ToSignedInUserAsync(account, cancellationToken), timeout);
    }

    public async Task<SignedInUserDto?> GetSessionAsync(int userId, Guid securityStamp, CancellationToken cancellationToken = default)
    {
        var account = await accounts.Query().AsNoTracking().SingleOrDefaultAsync(a => a.Id == userId, cancellationToken);
        return account is not null && account.SecurityStamp == securityStamp && AccountStanding.IsUsable(account, clock.Today)
            ? await ToSignedInUserAsync(account, cancellationToken)
            : null;
    }

    public async Task<TimeSpan> GetSessionTimeoutAsync(CancellationToken cancellationToken = default) => TimeSpan.FromMinutes(
        await parameters.GetIntAsync(ParameterCodes.SessionTimeoutMinutes, cancellationToken: cancellationToken));

    /// <summary>
    /// Saves the outcome, or throws the reason for refusing it. Two attempts at the same moment (a double click, or
    /// guesses sent in parallel) conflict on the row; the later one is checked again on fresh data, so that a right
    /// password is not refused and no wrong one escapes the count.
    /// </summary>
    private async Task RecordAttemptAsync(UserAccount checkedAccount, bool isRightPassword, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                BusinessRuleException? refusal = null;
                await unitOfWork.ExecuteInTransactionAsync(
                    async () => refusal = await ApplyAttemptAsync(checkedAccount, isRightPassword, cancellationToken), cancellationToken);
                if (refusal is not null)
                    throw refusal;
                return;
            }
            catch (ConcurrencyException) when (attempt < MaxAttempts)
            {
                // The unit of work dropped the old data; the next round reads the row again.
            }
        }
    }

    /// <summary>Returns the reason for refusing the sign-in, or null when it succeeds.</summary>
    private async Task<BusinessRuleException?> ApplyAttemptAsync(
        UserAccount checkedAccount, bool isRightPassword, CancellationToken cancellationToken)
    {
        var account = await accounts.Query().SingleAsync(a => a.Id == checkedAccount.Id, cancellationToken);
        if (SignInLockout.IsLocked(account.LockedUntil, clock.Now))
            return Locked(account.LockedUntil!.Value);

        // The password was changed after it was checked.
        if (account.PasswordHash != checkedAccount.PasswordHash)
            return WrongCredentials();

        if (!isRightPassword)
        {
            var limit = await parameters.GetIntAsync(ParameterCodes.LockoutFailedAttempts, cancellationToken: cancellationToken);
            var lockMinutes = await parameters.GetIntAsync(ParameterCodes.LockoutMinutes, cancellationToken: cancellationToken);
            (account.FailedSignInCount, account.LockedUntil) =
                SignInLockout.RegisterFailure(account.FailedSignInCount, limit, lockMinutes, clock.Now);
            return account.LockedUntil is { } lockedUntil ? Locked(lockedUntil) : WrongCredentials();
        }

        // Only someone who knows the password learns the state of the account.
        if (!AccountStanding.IsUsable(account, clock.Today))
            return new BusinessRuleException(RuleId,
                "This account is not active or has expired. Ask the System Administrator to check it.");

        account.FailedSignInCount = 0;
        account.LockedUntil = null;
        account.LastSignInAt = clock.Now;
        return null;
    }

    private async Task<SignedInUserDto> ToSignedInUserAsync(UserAccount account, CancellationToken cancellationToken)
    {
        var roles = await userRoles.Query().AsNoTracking()
            .Where(role => role.UserAccountId == account.Id)
            .Where(RoleInForce.On(clock.Today))
            .Select(role => new HeldRole(role.Role.Code, role.DepartmentId, null))
            .ToListAsync(cancellationToken);
        roles.AddRange(await appointments.Query().AsNoTracking()
            .Where(appointment => appointment.UserAccountId == account.Id)
            .Where(ActingAppointmentRule.InForceOn(clock.Today))
            .Select(appointment => new HeldRole(appointment.Role.Code, appointment.DepartmentId, appointment.Id))
            .ToListAsync(cancellationToken));
        return new SignedInUserDto(account.Id, account.UserName, account.DisplayName, account.SecurityStamp, roles);
    }

    private static BusinessRuleException WrongCredentials() => new(RuleId,
        "The user name or password is wrong. Check both and try again, or use \"Forgot your password?\".");

    private static BusinessRuleException Locked(DateTimeOffset until) => new(RuleId,
        $"This account is locked after too many failed sign-ins. Try again after {until:HH:mm}.");
}
