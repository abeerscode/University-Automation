using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;

namespace UA.Facade.Implementation.Administration;

internal static class OpenVerificationTokens
{
    /// <summary>
    /// Every open link or code of the account with one of these purposes stops working, the ones still waiting to be sent
    /// included. The caller saves.
    /// </summary>
    public static async Task VoidAsync(this IRepository<VerificationToken> tokens, int accountId, DateTimeOffset now,
        VerificationPurpose[] purposes, CancellationToken cancellationToken)
    {
        var openTokens = await tokens.Query()
            .Where(t => t.UserAccountId == accountId && purposes.Contains(t.Purpose) && t.UsedAt == null)
            .ToListAsync(cancellationToken);
        foreach (var token in openTokens)
            token.UsedAt = now;
    }
}
