using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Facade.DTO.Administration;
using UA.Facade.Interface.Administration;
using UA.Facade.Rules.Common;
using UA.Framework.Exceptions;
using UA.Framework.Security;

namespace UA.Facade.Implementation.Administration;

internal sealed class TemplateService(IRepository<NotificationTemplate> templates, IUnitOfWork unitOfWork, IAccessService access) : ITemplateService
{
    public async Task<IReadOnlyList<TemplateEventDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        await access.RequireAsync(Permissions.TemplateManage, cancellationToken);
        var rows = await templates.Query().AsNoTracking().OrderBy(t => t.NotificationEventId).ThenBy(t => t.Id)
            .Select(t => new { t.Id, t.Channel, t.IsEnabled, t.NotificationEvent.Code, t.NotificationEvent.Name }).ToListAsync(cancellationToken);
        return [.. rows.GroupBy(t => (t.Code, t.Name)).Select(group => new TemplateEventDto(
            group.Key.Code[..group.Key.Code.IndexOf('.', StringComparison.Ordinal)], group.Key.Name,
            [.. group.Select(t => new TemplateListItemDto(t.Id, t.Channel.ToString(), t.IsEnabled))]))];
    }

    public async Task<TemplateDto> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        await access.RequireAsync(Permissions.TemplateManage, cancellationToken);
        var template = await FindAsync(templates.Query().AsNoTracking(), id, cancellationToken);
        return new TemplateDto(template.Id, template.NotificationEvent.Name, template.Channel.ToString(), template.Subject, template.Body,
            template.IsEnabled, NotificationPlaceholders.For(template.NotificationEvent.Code), Convert.ToBase64String(template.RowVersion));
    }

    public async Task SaveAsync(SaveTemplateRequest request, CancellationToken cancellationToken = default)
    {
        await access.RequireAsync(Permissions.TemplateManage, cancellationToken);
        var template = await FindAsync(templates.Query(), request.Id, cancellationToken);
        if (Convert.ToBase64String(template.RowVersion) != request.RowVersion)
            throw new ConcurrencyException();

        var subject = template.Channel == NotificationChannel.Sms ? null : request.Subject?.Trim();
        var body = request.Body.ReplaceLineEndings("\n").Trim();
        var code = template.NotificationEvent.Code;
        if (TemplateRule.FindProblem(code, template.Channel, subject, body, request.IsEnabled, NotificationPlaceholders.For(code)) is { } problem)
            throw new BusinessRuleException("FR-SEC-15", problem);

        template.Subject = subject;
        template.Body = body;
        template.IsEnabled = request.IsEnabled;
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static async Task<NotificationTemplate> FindAsync(IQueryable<NotificationTemplate> query, int id, CancellationToken cancellationToken) =>
        await query.Include(t => t.NotificationEvent).SingleOrDefaultAsync(t => t.Id == id, cancellationToken)
        ?? throw new NotFoundException("This template does not exist. Choose one from the list.");
}
