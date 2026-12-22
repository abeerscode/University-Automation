using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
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
    IRepository<UserAccount> accounts, IRepository<UserRole> userRoles, IRepository<ActingAppointment> appointments,
    IRepository<VerificationToken> tokens, IUnitOfWork unitOfWork, IConfigurationParameterService parameters,
    INotificationQueue notifications, IPasswordHasher passwordHasher, IClock clock) : ISignInService
{
    private const string RuleId = "FR-SEC-01";
    private const string CodeRuleId = "FR-SEC-02";
    private const int MaxAttempts = 5;

    public async Task<PasswordStepDto> SignInAsync(SignInRequest request, CancellationToken cancellationToken = default)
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
        var roles = await GetRolesAsync(account.Id, cancellationToken);
        var needsCode = roles.Any(role => role.RequiresMfa);
        await SaveAttemptAsync(() => ApplyPasswordAsync(account, isRightPassword, needsCode, cancellationToken), cancellationToken);
        return needsCode
            ? new PasswordStepDto(null, new PendingSignInDto(account.Id, account.SecurityStamp))
            : new PasswordStepDto(new SignInResultDto(ToSignedInUser(account, roles, codeConfirmed: false), timeout), null);
    }

    public async Task<SignInResultDto> ConfirmCodeAsync(
        PendingSignInDto pending, string code, CancellationToken cancellationToken = default)
    {
        var timeout = await GetSessionTimeoutAsync(cancellationToken);
        var digits = string.Concat(code.Where(c => !char.IsWhiteSpace(c)));
        await SaveAttemptAsync(() => ApplyCodeAsync(pending, digits, cancellationToken), cancellationToken);
        var account = await accounts.Query().AsNoTracking().SingleAsync(a => a.Id == pending.UserId, cancellationToken);
        var user = ToSignedInUser(account, await GetRolesAsync(account.Id, cancellationToken), codeConfirmed: true);

        // With the stamp that was checked, a password or role changed at this very moment still ends the session.
        return new SignInResultDto(user with { SecurityStamp = pending.SecurityStamp }, timeout);
    }

    public Task SendNewCodeAsync(PendingSignInDto pending, CancellationToken cancellationToken = default) =>
        SaveAttemptAsync(async () =>
        {
            var account = await FindPendingAsync(pending, cancellationToken);
            if (SignInLockout.IsLocked(account.LockedUntil, clock.Now))
                return Locked(account.LockedUntil!.Value);

            await SendCodeAsync(account, cancellationToken);
            return null;
        }, cancellationToken);

    public async Task<SignedInUserDto?> GetSessionAsync(
        int userId, Guid securityStamp, bool codeConfirmed, DateTimeOffset signedInAt, CancellationToken cancellationToken = default)
    {
        if (SessionLimit.IsPastAbsoluteLimit(signedInAt, clock.Now, await GetSessionLimitAsync(cancellationToken)))
            return null;

        var account = await accounts.Query().AsNoTracking().SingleOrDefaultAsync(a => a.Id == userId, cancellationToken);
        if (account is null || account.SecurityStamp != securityStamp || !AccountStanding.IsUsable(account, clock.Today))
            return null;

        var roles = await GetRolesAsync(userId, cancellationToken);
        return codeConfirmed || !roles.Any(role => role.RequiresMfa) ? ToSignedInUser(account, roles, codeConfirmed) : null;
    }

    public async Task<TimeSpan> GetSessionTimeoutAsync(CancellationToken cancellationToken = default) => TimeSpan.FromMinutes(
        await parameters.GetIntAsync(ParameterCodes.SessionTimeoutMinutes, cancellationToken: cancellationToken));

    public async Task<DateTimeOffset> GetSessionEndAsync(DateTimeOffset signedInAt, CancellationToken cancellationToken = default) =>
        SessionLimit.EndsAt(signedInAt, clock.Now, await GetSessionTimeoutAsync(cancellationToken), await GetSessionLimitAsync(cancellationToken));

    private async Task<TimeSpan> GetSessionLimitAsync(CancellationToken cancellationToken) => TimeSpan.FromHours(
        await parameters.GetIntAsync(ParameterCodes.SessionLimitHours, cancellationToken: cancellationToken));

    /// <summary>
    /// Saves the outcome, or throws the reason for refusing it. Two attempts at the same moment (a double click, or
    /// guesses sent in parallel) conflict on the row; the later one is checked again on fresh data, so that a right
    /// password or code is not refused and no wrong one escapes the count.
    /// </summary>
    /// <param name="applyAsync">Returns the reason for refusing the attempt, or null. What it changed is saved in both cases.</param>
    /// <param name="cancellationToken">Cancels the attempt.</param>
    private async Task SaveAttemptAsync(Func<Task<BusinessRuleException?>> applyAsync, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                BusinessRuleException? refusal = null;
                await unitOfWork.ExecuteInTransactionAsync(async () => refusal = await applyAsync(), cancellationToken);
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

    private async Task<BusinessRuleException?> ApplyPasswordAsync(
        UserAccount checkedAccount, bool isRightPassword, bool needsCode, CancellationToken cancellationToken)
    {
        var account = await accounts.Query().SingleAsync(a => a.Id == checkedAccount.Id, cancellationToken);
        if (SignInLockout.IsLocked(account.LockedUntil, clock.Now))
            return Locked(account.LockedUntil!.Value);

        // The password was changed after it was checked.
        if (account.PasswordHash != checkedAccount.PasswordHash)
            return WrongCredentials();

        if (!isRightPassword)
            return await RegisterFailureAsync(account, WrongCredentials(), cancellationToken);

        // Only someone who knows the password learns the state of the account.
        if (!AccountStanding.IsUsable(account, clock.Today))
            return new BusinessRuleException(RuleId,
                "This account is not active or has expired. Ask the System Administrator to check it.");

        // The failures so far still count: otherwise someone who knows the password could try codes without end.
        if (needsCode)
            await SendCodeAsync(account, cancellationToken);
        else
            RegisterSuccess(account);
        return null;
    }

    private async Task<BusinessRuleException?> ApplyCodeAsync(
        PendingSignInDto pending, string digits, CancellationToken cancellationToken)
    {
        var account = await FindPendingAsync(pending, cancellationToken);
        var now = clock.Now;
        if (SignInLockout.IsLocked(account.LockedUntil, now))
            return Locked(account.LockedUntil!.Value);

        // The email and the SMS each carry a code of their own; either one will do.
        var codes = (await tokens.Query()
                .Where(t => t.UserAccountId == account.Id && t.Purpose == VerificationPurpose.SignIn && t.UsedAt == null)
                .ToListAsync(cancellationToken))
            .FindAll(t => SignInCode.IsInForce(t, now));
        if (codes.Count == 0)
            return new BusinessRuleException(CodeRuleId,
                "No code is in force: it has not been sent yet, or it is older than 10 minutes. Wait a moment for the message, or choose \"Send a new code\".");

        if (!codes.Exists(t => passwordHasher.Verify(digits, t.TokenHash!)))
        {
            foreach (var code in codes)
                code.AttemptCount++;
            return await RegisterFailureAsync(account, new BusinessRuleException(CodeRuleId,
                "This code is wrong. Type the 6 digits of the newest message, or choose \"Send a new code\"."), cancellationToken);
        }

        await tokens.VoidAsync(account.Id, now, [VerificationPurpose.SignIn], cancellationToken);
        RegisterSuccess(account);
        return null;
    }

    /// <summary>The account of someone who gave the right password, as long as nothing about it has changed since.</summary>
    private async Task<UserAccount> FindPendingAsync(PendingSignInDto pending, CancellationToken cancellationToken)
    {
        var account = await accounts.Query().SingleOrDefaultAsync(a => a.Id == pending.UserId, cancellationToken);
        return account is not null && account.SecurityStamp == pending.SecurityStamp && AccountStanding.IsUsable(account, clock.Today)
            ? account
            : throw new BusinessRuleException(CodeRuleId, "Your account has changed since you typed your password. Go back and sign in again.");
    }

    private async Task SendCodeAsync(UserAccount account, CancellationToken cancellationToken)
    {
        await tokens.VoidAsync(account.Id, clock.Now, [VerificationPurpose.SignIn], cancellationToken);
        if (!await notifications.EnqueueAsync(account, NotificationEventCodes.VerificationCode, $"SignIn:{Guid.NewGuid():N}",
                new Dictionary<string, string>(), VerificationPurpose.SignIn, cancellationToken))
            throw new BusinessRuleException(CodeRuleId,
                "Your role needs a code at sign-in, but the account has no email address or mobile number to send it to. Ask the System Administrator to add one.");
    }

    private async Task<BusinessRuleException> RegisterFailureAsync(
        UserAccount account, BusinessRuleException refusal, CancellationToken cancellationToken)
    {
        var limit = await parameters.GetIntAsync(ParameterCodes.LockoutFailedAttempts, cancellationToken: cancellationToken);
        var lockMinutes = await parameters.GetIntAsync(ParameterCodes.LockoutMinutes, cancellationToken: cancellationToken);
        (account.FailedSignInCount, account.LockedUntil) =
            SignInLockout.RegisterFailure(account.FailedSignInCount, limit, lockMinutes, clock.Now);
        return account.LockedUntil is { } lockedUntil ? Locked(lockedUntil) : refusal;
    }

    private void RegisterSuccess(UserAccount account)
    {
        account.FailedSignInCount = 0;
        account.LockedUntil = null;
        account.LastSignInAt = clock.Now;
    }

    /// <summary>The roles in force today. The roles that follow from an assignment are added with their module (FR-EXM-02).</summary>
    private async Task<List<RoleToday>> GetRolesAsync(int accountId, CancellationToken cancellationToken)
    {
        var roles = await userRoles.Query().AsNoTracking()
            .Where(role => role.UserAccountId == accountId)
            .Where(RoleInForce.On(clock.Today))
            .Select(role => new RoleToday(new HeldRole(role.Role.Code, role.DepartmentId, null), role.Role.RequiresMfa))
            .ToListAsync(cancellationToken);
        roles.AddRange(await appointments.Query().AsNoTracking()
            .Where(appointment => appointment.UserAccountId == accountId)
            .Where(ActingAppointmentRule.InForceOn(clock.Today))
            .Select(appointment => new RoleToday(
                new HeldRole(appointment.Role.Code, appointment.DepartmentId, appointment.Id), appointment.Role.RequiresMfa))
            .ToListAsync(cancellationToken));
        return roles;
    }

    private static SignedInUserDto ToSignedInUser(UserAccount account, List<RoleToday> roles, bool codeConfirmed) => new(
        account.Id, account.UserName, account.DisplayName, account.SecurityStamp, [.. roles.Select(role => role.Held)], codeConfirmed);

    private static BusinessRuleException WrongCredentials() => new(RuleId,
        "The user name or password is wrong. Check both and try again, or use \"Forgot your password?\".");

    private static BusinessRuleException Locked(DateTimeOffset until) => new(RuleId,
        $"This account is locked after too many failed sign-ins. Try again after {until:HH:mm}.");

    private sealed record RoleToday(HeldRole Held, bool RequiresMfa);
}
