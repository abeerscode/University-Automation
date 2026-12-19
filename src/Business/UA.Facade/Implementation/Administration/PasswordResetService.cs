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
using UA.Framework.Time;

namespace UA.Facade.Implementation.Administration;

internal sealed class PasswordResetService(
    IRepository<UserAccount> accounts, IRepository<VerificationToken> tokens, IUnitOfWork unitOfWork,
    INotificationQueue notifications, IVerificationTokenGenerator tokenGenerator, IPasswordHasher passwordHasher,
    IClock clock) : IPasswordResetService
{
    private const string RuleId = "FR-SEC-01";

    public async Task RequestAsync(string userName, CancellationToken cancellationToken = default)
    {
        userName = userName.Trim();
        var account = await accounts.Query().AsNoTracking()
            .SingleOrDefaultAsync(a => a.UserName == userName, cancellationToken);
        if (account is null || !AccountStanding.IsUsable(account, clock.Today))
            return;

        await notifications.EnqueueAsync(account, NotificationEventCodes.PasswordResetRequested,
            $"PasswordReset:{Guid.NewGuid():N}", new Dictionary<string, string>(), VerificationPurpose.PasswordReset,
            cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task ResetAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default)
    {
        var now = clock.Now;
        var hash = tokenGenerator.Hash(request.Token);
        var token = await tokens.Query().Include(t => t.UserAccount)
            .SingleOrDefaultAsync(t => t.TokenHash == hash && t.Purpose == VerificationPurpose.PasswordReset, cancellationToken);
        if (token is null || token.UsedAt is not null || token.ExpiresAt <= now
            || !AccountStanding.IsUsable(token.UserAccount, clock.Today))
            throw new BusinessRuleException(RuleId,
                "This link is not valid any more: it works once and for 30 minutes. Ask for a new one with \"Forgot your password?\".");

        var problems = PasswordPolicy.FindProblems(request.NewPassword);
        if (problems.Count > 0)
            throw new BusinessRuleException(RuleId, $"This password is not strong enough. {string.Join(' ', problems)}");

        var account = token.UserAccount;
        account.PasswordHash = passwordHasher.Hash(request.NewPassword);
        account.PasswordChangedAt = now;
        account.SecurityStamp = Guid.NewGuid();

        // Every other link of this account stops working too, the ones still waiting to be sent included.
        var openTokens = await tokens.Query()
            .Where(t => t.UserAccountId == account.Id && t.Purpose == VerificationPurpose.PasswordReset && t.UsedAt == null)
            .ToListAsync(cancellationToken);
        foreach (var openToken in openTokens)
            openToken.UsedAt = now;
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
