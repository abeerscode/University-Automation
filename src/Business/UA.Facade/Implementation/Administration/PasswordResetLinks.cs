using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;

namespace UA.Facade.Implementation.Administration;

internal static class PasswordResetLinks
{
    /// <summary>
    /// Every open link of the account stops working, the ones still waiting to be sent included. The caller saves.
    /// </summary>
    public static async Task VoidAsync(
        this IRepository<VerificationToken> tokens, int accountId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var openTokens = await tokens.Query()
            .Where(t => t.UserAccountId == accountId && t.Purpose == VerificationPurpose.PasswordReset && t.UsedAt == null)
            .ToListAsync(cancellationToken);
        foreach (var token in openTokens)
            token.UsedAt = now;
    }
}
