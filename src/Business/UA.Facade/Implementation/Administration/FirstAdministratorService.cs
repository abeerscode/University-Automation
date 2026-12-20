using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using UA.DataAccess.Interface.Common;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Integration;
using UA.Facade.Rules.Administration;
using UA.Framework.Options;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Administration;

internal sealed class FirstAdministratorService(
    IRepository<UserAccount> accounts, IRepository<UserRole> userRoles, IRepository<Role> roles, IUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher, IOptions<FirstAdministratorOptions> options, IClock clock) : IFirstAdministratorService
{
    public async Task<bool> EnsureExistsAsync(CancellationToken cancellationToken = default)
    {
        var today = clock.Today;
        if (await userRoles.Query().Where(RoleInForce.On(today)).AnyAsync(role =>
                role.Role.Code == Roles.SystemAdministrator && role.UserAccount.Status == UserAccountStatus.Active
                && (role.UserAccount.ExpiresOn == null || role.UserAccount.ExpiresOn >= today), cancellationToken))
            return true;

        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.UserName) || string.IsNullOrEmpty(settings.Password))
            return false;

        var problems = PasswordPolicy.FindProblems(settings.Password);
        if (problems.Count > 0)
            throw new InvalidOperationException(
                $"The password in FirstAdministrator__Password is not strong enough. {string.Join(' ', problems)}");

        var userName = settings.UserName.Trim();
        if (await accounts.Query().AnyAsync(a => a.UserName == userName, cancellationToken))
            return false; // not an error: the public pages must still start

        var account = new UserAccount
        {
            UserName = userName,
            DisplayName = string.IsNullOrWhiteSpace(settings.DisplayName) ? "System Administrator" : settings.DisplayName.Trim(),
            Email = string.IsNullOrWhiteSpace(settings.Email) ? null : settings.Email.Trim(),
            PasswordHash = passwordHasher.Hash(settings.Password),
            PasswordChangedAt = clock.Now,
            Status = UserAccountStatus.Active,
            SecurityStamp = Guid.NewGuid()
        };
        account.Roles.Add(new UserRole
        {
            RoleId = await roles.Query().Where(r => r.Code == Roles.SystemAdministrator).Select(r => r.Id).SingleAsync(cancellationToken),
            StartDate = clock.Today
        });
        await accounts.AddAsync(account, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }
}
