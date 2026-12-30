using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Entities.Faculty;
using UA.Entities.Students;
using UA.Facade.DTO.Administration;
using UA.Facade.Implementation.Common;
using UA.Facade.Implementation.Students;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Rules.Administration;
using UA.Facade.Rules.Common;
using UA.Facade.Rules.Students;
using UA.Framework.Common;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Administration;

internal sealed class UserAccountService(
    IRepository<UserAccount> accounts, IRepository<UserRole> userRoles, IRepository<Role> roles,
    IRepository<Department> departments, IRepository<VerificationToken> tokens,
    IRepository<Employee> employees, IRepository<ExternalExaminer> externals, IRepository<Student> students, StudentRecordApproval studentApproval, IApprovalReferenceService approvals, IUnitOfWork unitOfWork, IAccessService access,
    INotificationQueue notifications, AuditContext auditContext, ICurrentUser currentUser, IClock clock) : IUserAccountService
{
    private const string RuleId = "FR-SEC-04";
    private const int PageSize = ListPaging.PageSize;

    public async Task<PagedResult<UserListItemDto>> SearchAsync(UserSearchRequest request, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.UserView, departmentId: null, cancellationToken);

        var query = accounts.Query().AsNoTracking();
        if (Clean(request.Text) is { } text)
            query = query.Where(a => a.UserName.Contains(text) || a.DisplayName.Contains(text)
                || a.Email!.Contains(text) || a.MobileNumber!.Contains(text));
        if (Enum.TryParse<UserAccountStatus>(request.Status, out var status))
            query = query.Where(a => a.Status == status);
        if (Clean(request.RoleCode) is { } roleCode)
        {
            var holders = userRoles.Query().Where(RoleInForce.On(clock.Today)).Where(r => r.Role.Code == roleCode).Select(r => r.UserAccountId);
            query = query.Where(a => holders.Contains(a.Id));
        }

        var total = await query.CountAsync(cancellationToken);
        var pageNumber = ListPaging.PageFor(request.PageNumber, total);
        var page = await Sort(query, request.Sort)
            .Skip((pageNumber - 1) * PageSize).Take(PageSize)
            .Select(a => new { a.Id, a.UserName, a.DisplayName, a.Status })
            .ToListAsync(cancellationToken);

        var ids = page.Select(a => a.Id).ToList();
        var roleNames = (await userRoles.Query().AsNoTracking().Where(RoleInForce.On(clock.Today))
                .Where(r => ids.Contains(r.UserAccountId))
                .Select(r => new { r.UserAccountId, r.Role.Name, Department = r.Department == null ? null : r.Department.Code })
                .ToListAsync(cancellationToken))
            .ToLookup(r => r.UserAccountId, r => r.Department is null ? r.Name : $"{r.Name} ({r.Department})");
        return new PagedResult<UserListItemDto>(
            [.. page.Select(a => new UserListItemDto(a.Id, a.UserName, a.DisplayName, a.Status.ToString(), [.. roleNames[a.Id].Order()]))],
            pageNumber, PageSize, total);
    }

    public async Task<UserDetailsDto> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.UserView, departmentId: null, cancellationToken);
        var account = await accounts.Query().AsNoTracking()
            .Include(a => a.Roles).ThenInclude(r => r.Role)
            .Include(a => a.Roles).ThenInclude(r => r.Department)
            .SingleOrDefaultAsync(a => a.Id == id, cancellationToken) ?? throw AccountNotFound();

        return new UserDetailsDto(account.Id, Convert.ToBase64String(account.RowVersion), account.UserName, account.DisplayName,
            account.Email, account.MobileNumber, account.Status.ToString(), account.ExpiresOn, account.PasswordHash is not null,
            account.LastSignInAt, account.CreatedAt,
            [.. account.Roles.OrderByDescending(r => r.StartDate).ThenByDescending(r => r.Id).Select(r => new UserRoleDto(
                r.Id, r.Role.Name, r.Department?.Name, r.StartDate, r.EndDate, StateOf(r), r.RevocationReason))],
            await students.Query().AnyAsync(s => s.UserAccountId == account.Id, cancellationToken));
    }

    public async Task<int> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.UserManage, departmentId: null, cancellationToken);

        UserAccount account = null!;
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var userName = request.UserName.Trim();
            if (await accounts.Query().AnyAsync(a => a.UserName == userName, cancellationToken))
                throw new BusinessRuleException(RuleId, $"The user name {userName} is in use. Choose another one.");

            account = new UserAccount
            {
                UserName = userName,
                DisplayName = request.DisplayName.Trim(),
                Email = Clean(request.Email),
                MobileNumber = Clean(request.MobileNumber),
                ExpiresOn = request.ExpiresOn,
                Status = UserAccountStatus.Active,
                SecurityStamp = Guid.NewGuid()
            };
            RequireContact(account);
            RequireFutureExpiry(request.ExpiresOn);
            if (request.Role is not null)
                account.Roles.Add(await NewUserRoleAsync(request.Role, null, [], cancellationToken));
            await accounts.AddAsync(account, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken); // the messages need the ID of the account

            await notifications.EnqueueAsync(account, NotificationEventCodes.AccountCreated, "AccountCreated",
                new Dictionary<string, string> { ["UserName"] = account.UserName }, cancellationToken: cancellationToken);
            await notifications.EnqueueAsync(account, NotificationEventCodes.PasswordResetRequested, "AccountCreated",
                new Dictionary<string, string>(), VerificationPurpose.PasswordReset, cancellationToken);
        }, cancellationToken);
        return account.Id;
    }

    public async Task UpdateAsync(UpdateUserRequest request, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.UserManage, departmentId: null, cancellationToken);
        var account = await FindAsync(request.Id, cancellationToken);
        if (Convert.ToBase64String(account.RowVersion) != request.Version)
            throw new ConcurrencyException();

        // SEC1, open point 3: the name of a person with a profile is kept there, so that the two stay the same.
        if (request.DisplayName.Trim() != account.DisplayName
            && (await employees.Query().AnyAsync(e => e.UserAccountId == account.Id, cancellationToken)
                || await externals.Query().AnyAsync(e => e.UserAccountId == account.Id, cancellationToken)
                || await students.Query().AnyAsync(s => s.UserAccountId == account.Id, cancellationToken)))
            throw new BusinessRuleException(RuleId,
                $"The name comes from this person's profile. Keep {account.DisplayName} here, and ask the office that keeps the profile, for example the Registrar's Office, to change it there.");

        var email = Clean(request.Email);
        var mobileNumber = Clean(request.MobileNumber);
        await ApproveEmailOfStudentAsync(account, email, request, cancellationToken);
        if (email != account.Email)
            account.EmailVerifiedAt = null;
        if (mobileNumber != account.MobileNumber)
            account.MobileVerifiedAt = null;
        if (request.ExpiresOn != account.ExpiresOn)
        {
            if (SeparationOfDuties.FindOwnAccessProblem(currentUser.UserId, account.Id) is { } ownAccess)
                throw new BusinessRuleException(SeparationOfDuties.RuleId, ownAccess);
            RequireFutureExpiry(request.ExpiresOn);
            if (request.ExpiresOn is not null && IsAdministrator(account))
                await RequireOtherAdministratorAsync(account.Id, cancellationToken);
        }

        var contactChanged = email != account.Email || mobileNumber != account.MobileNumber;

        account.DisplayName = request.DisplayName.Trim();
        account.Email = email;
        account.MobileNumber = mobileNumber;
        account.ExpiresOn = request.ExpiresOn;
        RequireContact(account);
        if (contactChanged)
        {
            // A link or code sent to the old address may be in the hands of someone else.
            await tokens.VoidAsync(account.Id, clock.Now, [VerificationPurpose.PasswordReset, VerificationPurpose.SignIn], cancellationToken);
            if (account.PasswordHash is null && AccountStanding.IsUsable(account, clock.Today))
                await notifications.EnqueueAsync(account, NotificationEventCodes.PasswordResetRequested,
                    $"ContactChanged:{Guid.NewGuid():N}", new Dictionary<string, string>(), VerificationPurpose.PasswordReset, cancellationToken);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task AddRoleAsync(int userId, NewRole role, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.UserManage, departmentId: null, cancellationToken);
        if (SeparationOfDuties.FindOwnAccessProblem(currentUser.UserId, userId) is { } ownAccess)
            throw new BusinessRuleException(SeparationOfDuties.RuleId, ownAccess);
        var account = await FindAsync(userId, cancellationToken);
        if (await externals.Query().AnyAsync(e => e.UserAccountId == userId, cancellationToken))
            throw new BusinessRuleException("FR-FAC-06", "This account belongs to an external examiner, who opens only the assigned scripts and committees. Make another account for the other work.");
        account.Roles.Add(await NewUserRoleAsync(role, account.Id, account.Roles, cancellationToken));
        account.SecurityStamp = Guid.NewGuid(); // also makes two changes at the same moment conflict (SR-12)
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task RevokeRoleAsync(int userId, int userRoleId, string reason, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.UserManage, departmentId: null, cancellationToken);
        var account = await FindAsync(userId, cancellationToken);
        var held = account.Roles.SingleOrDefault(r => r.Id == userRoleId)
            ?? throw new NotFoundException("This person does not have the role. Open the account again.");
        if (held.RevokedAt is not null || held.EndDate < clock.Today)
            throw new BusinessRuleException(RuleId, "This role has ended already. Nothing needs to be done.");
        if (held.Role.Code == Roles.SystemAdministrator)
            await RequireOtherAdministratorAsync(userId, cancellationToken);

        held.RevokedAt = clock.Now;
        held.RevocationReason = reason.Trim();
        account.SecurityStamp = Guid.NewGuid();
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public Task DeactivateAsync(int id, string reason, CancellationToken cancellationToken = default) =>
        SetStatusAsync(id, UserAccountStatus.Deactivated, reason, cancellationToken);

    public Task ReactivateAsync(int id, string reason, CancellationToken cancellationToken = default) =>
        SetStatusAsync(id, UserAccountStatus.Active, reason, cancellationToken);

    private async Task SetStatusAsync(int id, UserAccountStatus status, string reason, CancellationToken cancellationToken)
    {
        await access.RequireForAsync(Permissions.UserManage, departmentId: null, cancellationToken);
        var account = await FindAsync(id, cancellationToken);
        if (account.Status == status)
            throw new BusinessRuleException(RuleId, $"This account is {status.ToString().ToLowerInvariant()} already. Nothing needs to be done.");
        if (account.Status == UserAccountStatus.PendingVerification)
            throw new BusinessRuleException(RuleId,
                "This person has not confirmed the email address or mobile number yet, so the account cannot be used. They confirm it themselves with the code they received.");
        if (status == UserAccountStatus.Deactivated && IsAdministrator(account))
            await RequireOtherAdministratorAsync(id, cancellationToken);

        account.Status = status;
        account.SecurityStamp = Guid.NewGuid();
        auditContext.Summary = reason.Trim();
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private bool IsAdministrator(UserAccount account) => account.Roles.AsQueryable()
        .Where(RoleInForce.On(clock.Today)).Any(r => r.Role.Code == Roles.SystemAdministrator);

    /// <summary>Without a System Administrator who can sign in, nobody could create one.</summary>
    private async Task RequireOtherAdministratorAsync(int userId, CancellationToken cancellationToken)
    {
        var today = clock.Today;
        if (!await userRoles.Query().Where(RoleInForce.On(today)).AnyAsync(r => r.Role.Code == Roles.SystemAdministrator
                && r.UserAccountId != userId && r.UserAccount.Status == UserAccountStatus.Active && r.UserAccount.PasswordHash != null
                && (r.UserAccount.ExpiresOn == null || r.UserAccount.ExpiresOn >= today), cancellationToken))
            throw new BusinessRuleException(RuleId,
                "This is the only active System Administrator. Give the role to another account first; that person must also have set a password.");
    }

    /// <param name="request">The role to give.</param>
    /// <param name="accountId">The account; null while it is being created.</param>
    /// <param name="existing">The roles the person has or had.</param>
    /// <param name="cancellationToken">Ends the queries.</param>
    private async Task<UserRole> NewUserRoleAsync(NewRole request, int? accountId, IEnumerable<UserRole> existing, CancellationToken cancellationToken)
    {
        var role = await roles.Query().AsNoTracking().SingleOrDefaultAsync(r => r.Code == request.RoleCode, cancellationToken)
            ?? throw new NotFoundException($"The role {request.RoleCode} does not exist. Choose one from the list.");
        if (RoleAssignment.FindProblem(role, request.DepartmentId, request.StartDate, request.EndDate, clock.Today, existing) is { } problem)
            throw new BusinessRuleException(RuleId, problem);
        if (request.DepartmentId is { } departmentId
            && !await departments.Query().AnyAsync(d => d.Id == departmentId && d.IsActive, cancellationToken))
            throw new NotFoundException("This department does not exist or is not active. Choose one from the list.");

        // Q-10: a privileged role, with or without a last day, only on an independent written order that names the person.
        int? orderLineId = null;
        if (role.NeedsAuthorization)
        {
            if (accountId is null)
                throw new BusinessRuleException(RuleId,
                    $"The role {role.Name} is given only on a written order that names the account. Create the account without this role, have the order recorded under Approval records, then add the role.");
            if (string.IsNullOrWhiteSpace(request.OrderReferenceNo))
                throw new BusinessRuleException(RuleId,
                    $"The role {role.Name} is given only on a written order. Enter the reference number of the order (type ROLE) that names this person.");
            orderLineId = await approvals.RequireRoleOrderAsync(request.OrderReferenceNo, accountId.Value, role, request.DepartmentId, cancellationToken);
        }

        return new UserRole
        {
            RoleId = role.Id,
            DepartmentId = request.DepartmentId,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            ApprovalRecordRoleId = orderLineId
        };
    }

    private async Task<UserAccount> FindAsync(int id, CancellationToken cancellationToken) =>
        await accounts.Query().Include(a => a.Roles).ThenInclude(r => r.Role).SingleOrDefaultAsync(a => a.Id == id, cancellationToken)
        ?? throw AccountNotFound();

    private static IQueryable<UserAccount> Sort(IQueryable<UserAccount> query, SortOrder? sort) => sort?.Column switch
    {
        UserSort.Name => query.SortBy(a => a.DisplayName, sort).ThenBy(a => a.Id),
        UserSort.UserName => query.SortBy(a => a.UserName, sort),
        UserSort.Status => query.SortBy(a => a.Status, sort).ThenBy(a => a.DisplayName).ThenBy(a => a.Id),
        _ => query.OrderBy(a => a.DisplayName).ThenBy(a => a.Id)
    };

    private static NotFoundException AccountNotFound() => new("This account does not exist. Search for it in the list of users.");

    /// <summary>STU1, open point 10: the address can receive the link for a new password, and FR-STU-16 asks for a paper approval.</summary>
    private async Task ApproveEmailOfStudentAsync(UserAccount account, string? email, UpdateUserRequest request, CancellationToken cancellationToken)
    {
        var student = await students.Query().Where(s => s.UserAccountId == account.Id)
            .Select(s => new { s.StudentId, IsMigrated = s.ImportBatchId != null, s.Section.Batch.Program.DepartmentId }).SingleOrDefaultAsync(cancellationToken);
        if (student is not null)
            await studentApproval.ApproveAsync(new ChangedRecord(student.StudentId, student.IsMigrated, student.DepartmentId), request.ApprovalReferenceNo,
                request.ApprovalReason, [new RecordValue("email address", account.Email, email, IsRequired: true)], cancellationToken);
    }

    private static void RequireContact(UserAccount account)
    {
        if (account.Email is null && account.MobileNumber is null)
            throw new BusinessRuleException(RuleId,
                "The account has no email address and no mobile number. Enter one of them: the link to set the password is sent there.");
    }

    private void RequireFutureExpiry(DateOnly? expiresOn)
    {
        if (expiresOn < clock.Today)
            throw new BusinessRuleException(RuleId, "The last day of the account has passed. Choose today or a later date, or deactivate the account.");
    }

    private string StateOf(UserRole role) =>
        role.RevokedAt is not null ? "Revoked"
        : role.StartDate > clock.Today ? "Upcoming"
        : role.EndDate < clock.Today ? "Ended"
        : "In force";

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
