using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Facade.DTO.Administration;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Rules.Administration;
using UA.Facade.Rules.Common;
using UA.Framework.Common;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Administration;

internal sealed class NoticeService(
    IRepository<Notice> notices, IRepository<NoticeVersion> versions, IRepository<UserAccount> accounts, IReferenceDataService reference,
    INoticeDeliveryService delivery, IUnitOfWork unitOfWork, IAccessService access, ICurrentUser currentUser, AuditContext auditContext, IClock clock) : INoticeService
{
    private const string RuleId = "FR-SEC-10";
    private const string Withdrawn = "Withdrawn";
    private const int PageSize = ListPaging.PageSize;

    public async Task<PagedResult<NoticeListItemDto>> ListAsync(string? status, int pageNumber, CancellationToken cancellationToken = default)
    {
        var scope = await access.RequireAsync(Permissions.NoticeEdit, cancellationToken);
        var query = Within(Newest(), scope);
        if (status == Withdrawn)
            query = query.Where(v => v.Notice.WithdrawnAt != null);
        else if (Enum.TryParse<NoticeStatus>(status, out var wanted))
            query = query.Where(v => v.Status == wanted && v.Notice.WithdrawnAt == null);

        var total = await query.CountAsync(cancellationToken);
        pageNumber = ListPaging.PageFor(pageNumber, total);
        var page = await query.OrderByDescending(v => v.CreatedAt).ThenByDescending(v => v.Id)
            .Skip((pageNumber - 1) * PageSize).Take(PageSize)
            .Include(v => v.Department).Include(v => v.Notice).ToListAsync(cancellationToken);
        return new PagedResult<NoticeListItemDto>(await ToItemsAsync(page, cancellationToken), pageNumber, PageSize, total);
    }

    public async Task<IReadOnlyList<NoticeListItemDto>?> ListWaitingAsync(CancellationToken cancellationToken = default)
    {
        var approve = await access.FindScopeAsync(Permissions.NoticeApprove, cancellationToken);
        var open = await access.FindScopeAsync(Permissions.NoticeEdit, cancellationToken); // the page of the notice asks for it
        if (!Reaches(approve) || !Reaches(open))
            return null;

        var waiting = await Within(Within(Newest(), approve), open).Where(v => v.Status == NoticeStatus.PendingApproval && v.Notice.WithdrawnAt == null)
            .OrderBy(v => v.CreatedAt).ThenBy(v => v.Id).Include(v => v.Department).Include(v => v.Notice).ToListAsync(cancellationToken);
        return await ToItemsAsync([.. waiting.Where(v => SeparationOfDuties.FindApprovalProblem(currentUser.UserId, v.CreatedBy) is null)], cancellationToken);

        static bool Reaches(AccessScopeDto scope) => scope.IsUniversityWide || scope.DepartmentIds.Count > 0;
    }

    private IQueryable<NoticeVersion> Newest() =>
        versions.Query().AsNoTracking().Where(v => v.VersionNo == v.Notice.Versions.Max(other => other.VersionNo));

    /// <summary>As <see cref="RequireForNoticeAsync"/>: the readers of the newest and of the published version.</summary>
    private static IQueryable<NoticeVersion> Within(IQueryable<NoticeVersion> query, AccessScopeDto scope) => scope.IsUniversityWide
        ? query
        : query.Where(v => v.DepartmentId != null && scope.DepartmentIds.Contains(v.DepartmentId.Value)
            && !v.Notice.Versions.Any(other => other.Status == NoticeStatus.Published
                && (other.DepartmentId == null || !scope.DepartmentIds.Contains(other.DepartmentId.Value))));

    private async Task<IReadOnlyList<NoticeListItemDto>> ToItemsAsync(List<NoticeVersion> newest, CancellationToken cancellationToken)
    {
        var names = await NamesAsync(newest.Select(v => v.CreatedBy), cancellationToken);
        return
        [
            .. newest.Select(v => new NoticeListItemDto(
                v.NoticeId, v.Title, v.Department?.Name, v.IsPublic, v.Notice.WithdrawnAt is null ? v.Status.ToString() : Withdrawn,
                NameOf(names, v.CreatedBy), v.CreatedAt, v.ExpiresOn, NoticeRule.FindChangeProblem(v.Notice, v, currentUser.UserId) is null))
        ];
    }

    public async Task<NoticeDetailsDto> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        var scope = await access.RequireAsync(Permissions.NoticeEdit, cancellationToken);
        var notice = await notices.Query().AsNoTracking().Include(n => n.Versions).ThenInclude(v => v.Department)
            .SingleOrDefaultAsync(n => n.Id == id, cancellationToken) ?? throw NotFound();
        await RequireForNoticeAsync(Permissions.NoticeEdit, notice, cancellationToken);
        var latest = Latest(notice);

        var mayDecide = notice.WithdrawnAt is null && latest.Status == NoticeStatus.PendingApproval
            && SeparationOfDuties.FindApprovalProblem(currentUser.UserId, latest.CreatedBy) is null
            && await MayApproveAsync(notice, cancellationToken);
        var names = await NamesAsync(notice.Versions.SelectMany(v => new[] { v.CreatedBy, v.DecidedBy }), cancellationToken);
        var published = notice.Versions.SingleOrDefault(v => v.Status == NoticeStatus.Published);
        return new NoticeDetailsDto(notice.Id, notice.WithdrawnAt,
            published is null ? null : await delivery.GetProgressAsync(published.Id, cancellationToken),
            NoticeRule.FindChangeProblem(notice, latest, currentUser.UserId) is null, mayDecide,
            [.. notice.Versions.Where(v => Covers(scope, v.DepartmentId)).OrderByDescending(v => v.VersionNo).Select(v => new NoticeVersionDto(
                v.Id, v.VersionNo, v.Title, v.Body, v.DepartmentId, v.Department?.Name, v.IsPublic, v.ExpiresOn, v.Status.ToString(),
                NameOf(names, v.CreatedBy), v.CreatedAt, v.DecidedBy is null ? null : NameOf(names, v.DecidedBy), v.DecidedAt,
                v.DecisionNote, v.PublishedAt, Convert.ToBase64String(v.RowVersion)))]);
    }

    public async Task<NoticeAudienceDto> GetAudienceAsync(CancellationToken cancellationToken = default)
    {
        var scope = await access.RequireAsync(Permissions.NoticeEdit, cancellationToken);
        var departments = await reference.GetDepartmentsAsync(cancellationToken);
        return new NoticeAudienceDto(scope.IsUniversityWide,
            [.. departments.Where(d => scope.IsUniversityWide || scope.DepartmentIds.Contains(d.Id))]);
    }

    public async Task<int> SaveAsync(SaveNoticeRequest request, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.NoticeEdit, request.DepartmentId, cancellationToken);
        if (request.DepartmentId is { } departmentId
            && (await reference.GetDepartmentsAsync(cancellationToken)).All(d => d.Id != departmentId))
            throw new NotFoundException("This department does not exist or is not active. Choose one from the list.");
        if (NoticeRule.FindExpiryProblem(request.ExpiresOn, clock.Today) is { } wrongExpiry)
            throw new BusinessRuleException(RuleId, wrongExpiry);

        Notice notice = null!;
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            NoticeVersion version;
            if (request.NoticeId is { } id)
            {
                notice = await FindAsync(id, cancellationToken);
                version = await NextVersionAsync(notice, request, cancellationToken);
            }
            else
            {
                notice = new Notice();
                version = new NoticeVersion { VersionNo = 1 };
                notice.Versions.Add(version);
                await notices.AddAsync(notice, cancellationToken);
            }

            version.Title = request.Title.Trim();
            version.Body = request.Body.Trim();
            version.DepartmentId = request.DepartmentId;
            version.IsPublic = request.IsPublic;
            version.ExpiresOn = request.ExpiresOn;
            if (!request.Submit)
                return;
            if (NoticeRule.Submitted(request.IsPublic) == NoticeStatus.Published)
                await PublishAsync(notice, version, cancellationToken);
            else
                version.Status = NoticeStatus.PendingApproval;
        }, cancellationToken);
        return notice.Id;
    }

    public async Task DecideAsync(NoticeDecision decision, CancellationToken cancellationToken = default)
    {
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var notice = await FindAsync(decision.NoticeId, cancellationToken);
            var version = Latest(notice);
            await RequireForNoticeAsync(Permissions.NoticeApprove, notice, cancellationToken);
            if (notice.WithdrawnAt is not null)
                throw new BusinessRuleException(RuleId, "This notice is withdrawn. Nothing needs to be decided.");
            if (version.Id != decision.VersionId || version.Status != NoticeStatus.PendingApproval)
                throw new BusinessRuleException(RuleId, "This version does not wait for approval any more. Open the notice again.");
            if (SeparationOfDuties.FindApprovalProblem(currentUser.UserId, version.CreatedBy) is { } ownEntry)
                throw new BusinessRuleException(SeparationOfDuties.RuleId, ownEntry);
            var note = string.IsNullOrWhiteSpace(decision.Note) ? null : decision.Note.Trim();
            if (!decision.Approve && note is null)
                throw new BusinessRuleException(RuleId, "The reason is missing. Enter what the author must change.");
            if (decision.Approve && NoticeRule.FindExpiryProblem(version.ExpiresOn, clock.Today) is not null)
                throw new BusinessRuleException(RuleId, "The last day of this notice has passed. Reject it, so that the author can choose a later date.");

            version.DecidedBy = currentUser.UserId;
            version.DecidedAt = clock.Now;
            version.DecisionNote = note;
            if (decision.Approve)
                await PublishAsync(notice, version, cancellationToken);
            else
                version.Status = NoticeStatus.Rejected;
        }, cancellationToken);
    }

    public async Task WithdrawAsync(int id, string reason, CancellationToken cancellationToken = default)
    {
        var notice = await FindAsync(id, cancellationToken);
        await RequireForNoticeAsync(Permissions.NoticeEdit, notice, cancellationToken);
        if (notice.WithdrawnAt is not null)
            throw new BusinessRuleException(RuleId, "This notice is withdrawn already. Nothing needs to be done.");

        notice.WithdrawnAt = clock.Now;
        auditContext.Summary = reason.Trim();
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    /// <summary>The draft to go on with, or a new version after a decision. Also checks what the user saw (SR-12).</summary>
    private async Task<NoticeVersion> NextVersionAsync(Notice notice, SaveNoticeRequest request, CancellationToken cancellationToken)
    {
        var latest = Latest(notice);
        await RequireForNoticeAsync(Permissions.NoticeEdit, notice, cancellationToken);
        if (latest.Id != request.LatestVersionId || Convert.ToBase64String(latest.RowVersion) != request.RowVersion)
            throw new ConcurrencyException();
        if (NoticeRule.FindChangeProblem(notice, latest, currentUser.UserId) is { } problem)
            throw new BusinessRuleException(RuleId, problem);
        if (latest.Status == NoticeStatus.Draft)
            return latest;

        var next = new NoticeVersion { VersionNo = latest.VersionNo + 1 };
        notice.Versions.Add(next);
        return next;
    }

    private async Task PublishAsync(Notice notice, NoticeVersion version, CancellationToken cancellationToken)
    {
        if (notice.Versions.SingleOrDefault(v => v.Status == NoticeStatus.Published) is { } old)
        {
            old.Status = NoticeStatus.Replaced;
            await unitOfWork.SaveChangesAsync(cancellationToken); // only one version of a notice may be published
        }

        version.Status = NoticeStatus.Published;
        version.PublishedAt = clock.Now;
    }

    /// <summary>
    /// SR-04: an action on a notice also replaces or removes its published version, so the role must cover the readers of
    /// both, and not only those of the newest version.
    /// </summary>
    private async Task RequireForNoticeAsync(string permission, Notice notice, CancellationToken cancellationToken)
    {
        foreach (var departmentId in Audiences(notice))
            await access.RequireForAsync(permission, departmentId, cancellationToken);
    }

    private static IEnumerable<int?> Audiences(Notice notice) => notice.Versions
        .Where(v => v == Latest(notice) || v.Status == NoticeStatus.Published).Select(v => v.DepartmentId).Distinct();

    private static bool Covers(AccessScopeDto scope, int? departmentId) =>
        scope.IsUniversityWide || (departmentId is { } id && scope.DepartmentIds.Contains(id));

    private async Task<bool> MayApproveAsync(Notice notice, CancellationToken cancellationToken)
    {
        if (!await access.IsAllowedAsync([Permissions.NoticeApprove], cancellationToken))
            return false;

        var scope = await access.RequireAsync(Permissions.NoticeApprove, cancellationToken);
        return Audiences(notice).All(departmentId => Covers(scope, departmentId));
    }

    private async Task<Notice> FindAsync(int id, CancellationToken cancellationToken) =>
        await notices.Query().Include(n => n.Versions).SingleOrDefaultAsync(n => n.Id == id, cancellationToken) ?? throw NotFound();

    private async Task<Dictionary<int, string>> NamesAsync(IEnumerable<int?> userIds, CancellationToken cancellationToken)
    {
        var ids = userIds.OfType<int>().Distinct().ToList();
        return await accounts.Query().AsNoTracking().Where(a => ids.Contains(a.Id)).Select(a => new { a.Id, a.DisplayName })
            .ToDictionaryAsync(a => a.Id, a => a.DisplayName, cancellationToken);
    }

    private static string NameOf(Dictionary<int, string> names, int? userId) =>
        userId is { } id ? names.GetValueOrDefault(id, "Unknown") : "System";

    private static NoticeVersion Latest(Notice notice) => notice.Versions.MaxBy(v => v.VersionNo)!;

    private static NotFoundException NotFound() => new("This notice does not exist. Choose one from the list.");
}
