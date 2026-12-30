using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Entities.Examinations;
using UA.Entities.Faculty;
using UA.Entities.Faculty.Enums;
using UA.Entities.Students;
using UA.Facade.DTO.Common;
using UA.Facade.DTO.Faculty;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Faculty;
using UA.Facade.Rules.Administration;
using UA.Framework.Common;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Faculty;

/// <summary>
/// FR-FAC-06. The System Administrator makes the account (FR-SEC-04); the examination office adds the person. An account with a role would reach more than the
/// assigned scripts, so it is refused here, and nobody can be external and employed at once.
/// </summary>
internal sealed class ExternalExaminerService(
    IRepository<ExternalExaminer> externals, IRepository<Employee> employees, IRepository<Student> students, IRepository<UserAccount> accounts, IRepository<UserRole> userRoles, IRepository<ActingAppointment> appointments,
    IRepository<ExamDuty> duties, IRepository<ExamCommitteeMember> seats, IAccessService access, IClock clock, IUnitOfWork unitOfWork) : IExternalExaminerService
{
    private const string RuleId = "FR-FAC-06";
    private const int MaxAccounts = 20;

    public async Task<PagedResult<ExternalExaminerDto>> SearchAsync(string? text, int pageNumber, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.ExternalManage, null, cancellationToken);
        var query = externals.Query().AsNoTracking();
        if (!string.IsNullOrWhiteSpace(text))
        {
            var part = text.Trim();
            query = query.Where(e => e.NameEnglish.Contains(part) || e.University.Contains(part) || e.DepartmentName.Contains(part));
        }

        var total = await query.CountAsync(cancellationToken);
        var page = ListPaging.PageFor(pageNumber, total);
        var rows = await query.Include(e => e.UserAccount).OrderBy(e => e.NameEnglish).ThenBy(e => e.Id).Skip((page - 1) * ListPaging.PageSize).Take(ListPaging.PageSize).ToListAsync(cancellationToken);
        return new PagedResult<ExternalExaminerDto>(await ToDtosAsync(rows, cancellationToken), page, ListPaging.PageSize, total);
    }

    public async Task<ExternalExaminerDto> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.ExternalManage, null, cancellationToken);
        var row = await externals.Query().AsNoTracking().Include(e => e.UserAccount).SingleOrDefaultAsync(e => e.Id == id, cancellationToken) ?? throw NotFound();
        return (await ToDtosAsync([row], cancellationToken))[0];
    }

    public async Task<IReadOnlyList<AccountChoiceDto>> FindAccountsAsync(string? text, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.ExternalManage, null, cancellationToken);
        if (string.IsNullOrWhiteSpace(text))
            return [];
        var part = text.Trim();
        return await FreeAccounts().AsNoTracking().Where(a => a.UserName.Contains(part) || a.DisplayName.Contains(part)).OrderBy(a => a.DisplayName).ThenBy(a => a.Id).Take(MaxAccounts)
            .Select(a => new AccountChoiceDto(a.Id, a.UserName, a.DisplayName)).ToListAsync(cancellationToken);
    }

    public async Task<AccountChoiceDto> GetAccountAsync(int accountId, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.ExternalManage, null, cancellationToken);
        var account = await RequireFreeAccountAsync(accountId, cancellationToken);
        return new AccountChoiceDto(account.Id, account.UserName, account.DisplayName);
    }

    public async Task<int> AddAsync(int accountId, SaveExternalExaminerRequest request, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.ExternalManage, null, cancellationToken);
        var account = await RequireFreeAccountAsync(accountId, cancellationToken);
        var row = new ExternalExaminer { UserAccountId = account.Id };
        Set(row, account, request with { IsActive = true });
        await externals.AddAsync(row, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return row.Id;
    }

    public async Task SaveAsync(int id, string rowVersion, SaveExternalExaminerRequest request, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.ExternalManage, null, cancellationToken);
        var row = await externals.Query().Include(e => e.UserAccount).SingleOrDefaultAsync(e => e.Id == id, cancellationToken) ?? throw NotFound();
        if (Convert.ToBase64String(row.RowVersion) != rowVersion)
            throw new ConcurrencyException();
        Set(row, row.UserAccount, request);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static void Set(ExternalExaminer row, UserAccount account, SaveExternalExaminerRequest request)
    {
        if (!Enum.TryParse<Designation>(request.Designation, out var designation) || !Enum.IsDefined(designation))
            throw new BusinessRuleException(RuleId, "The designation is missing. Choose one from the list.");
        row.NameEnglish = Text(request.Name, 200, "name");
        row.Designation = designation;
        row.University = Text(request.University, 200, "university");
        row.DepartmentName = Text(request.DepartmentName, 150, "department");
        row.IsActive = request.IsActive;
        account.DisplayName = row.NameEnglish;
    }

    private static string Text(string value, int length, string name) => value.Trim() is { Length: > 0 } text && text.Length <= length ? text
        : throw new BusinessRuleException(RuleId, $"The {name} must have 1 to {length} characters. Correct it.");

    private IQueryable<UserAccount> FreeAccounts()
    {
        var employed = employees.Query().Select(e => e.UserAccountId);
        var external = externals.Query().Select(e => e.UserAccountId);
        var studying = students.Query().Select(s => s.UserAccountId);
        var withRole = userRoles.Query().Where(r => r.RevokedAt == null && (r.EndDate == null || r.EndDate >= clock.Today)).Select(r => r.UserAccountId);
        var acting = appointments.Query().Where(a => a.RevokedAt == null && a.EndDate >= clock.Today).Select(a => a.UserAccountId);
        return accounts.Query().Where(a => a.Status == UserAccountStatus.Active
            && !employed.Contains(a.Id) && !external.Contains(a.Id) && !studying.Contains(a.Id) && !withRole.Contains(a.Id) && !acting.Contains(a.Id));
    }

    private async Task<UserAccount> RequireFreeAccountAsync(int accountId, CancellationToken cancellationToken) =>
        await FreeAccounts().SingleOrDefaultAsync(a => a.Id == accountId, cancellationToken)
        ?? throw new BusinessRuleException(RuleId,
            "This account cannot belong to an external examiner: it has a profile or a role already, or is not active. An external examiner gets a new account without a role from the System Administrator.");

    private async Task<IReadOnlyList<ExternalExaminerDto>> ToDtosAsync(List<ExternalExaminer> rows, CancellationToken cancellationToken)
    {
        var ids = rows.Select(e => e.Id).ToList();
        var work = await duties.Query().Where(d => d.EndedAt == null && d.ExternalExaminerId != null && ids.Contains(d.ExternalExaminerId.Value)).Select(d => d.ExternalExaminerId!.Value).ToListAsync(cancellationToken);
        var chairs = await seats.Query().Where(m => m.EndedAt == null && m.ExternalExaminerId != null && ids.Contains(m.ExternalExaminerId.Value)).Select(m => m.ExternalExaminerId!.Value).ToListAsync(cancellationToken);
        return [.. rows.Select(e => new ExternalExaminerDto(e.Id, Convert.ToBase64String(e.RowVersion), e.NameEnglish, e.Designation.ToString(), e.University, e.DepartmentName, e.IsActive,
            e.UserAccount.UserName, AccountStanding.IsUsable(e.UserAccount, clock.Today), e.UserAccount.ExpiresOn, work.Concat(chairs).Count(id => id == e.Id)))];
    }

    private static NotFoundException NotFound() => new("This external examiner does not exist. Choose one from the list.");
}
