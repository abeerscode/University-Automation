using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Administration;
using UA.Facade.DTO.Administration;
using UA.Facade.Interface.Administration;
using UA.Facade.Rules.Administration;
using UA.Framework.Common;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Administration;

internal sealed class NoticeBoardService(IRepository<NoticeVersion> versions, ICurrentUser currentUser, IClock clock) : INoticeBoardService
{
    private const int PageSize = ListPaging.PageSize;

    public async Task<PagedResult<PublishedNoticeDto>> ListAsync(int pageNumber, CancellationToken cancellationToken = default)
    {
        var query = Visible();
        var total = await query.CountAsync(cancellationToken);
        pageNumber = ListPaging.PageFor(pageNumber, total);
        var page = await query.Include(v => v.Department).OrderByDescending(v => v.PublishedAt).ThenByDescending(v => v.Id)
            .Skip((pageNumber - 1) * PageSize).Take(PageSize).ToListAsync(cancellationToken);
        return new PagedResult<PublishedNoticeDto>([.. page.Select(ToDto)], pageNumber, PageSize, total);
    }

    public async Task<PublishedNoticeDto> GetAsync(int id, CancellationToken cancellationToken = default) =>
        ToDto(await Visible().Include(v => v.Department).SingleOrDefaultAsync(v => v.NoticeId == id, cancellationToken)
            ?? throw new NotFoundException("This notice is not shown any more, or it is for other readers. Sign in if you have an account."));

    /// <summary>
    /// TODO FR-STU-15, FR-FAC-07: the department of a student or teacher comes from their profile, not from a role.
    /// </summary>
    private IQueryable<NoticeVersion> Visible()
    {
        var shown = versions.Query().AsNoTracking().Where(NoticeRule.ShownOn(clock.Today));
        if (!currentUser.IsAuthenticated)
            return shown.Where(v => v.IsPublic);

        var departmentIds = currentUser.HeldRoles.Select(held => held.DepartmentId).OfType<int>().Distinct().ToList();
        return shown.Where(v => v.IsPublic || v.DepartmentId == null || departmentIds.Contains(v.DepartmentId.Value));
    }

    private static PublishedNoticeDto ToDto(NoticeVersion version) =>
        new(version.NoticeId, version.Title, version.Body, version.Department?.Name, version.PublishedAt!.Value);
}
