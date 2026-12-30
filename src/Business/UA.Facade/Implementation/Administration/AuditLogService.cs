using System.Globalization;
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Entities.Common;
using UA.Facade.DTO.Administration;
using UA.Facade.DTO.Common;
using UA.Facade.Implementation.Common;
using UA.Facade.Interface.Administration;
using UA.Facade.Rules.Examinations;
using UA.Facade.Rules.Students;
using UA.Framework.Common;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Administration;

internal sealed class AuditLogService(
    IRepository<AuditEntry> entries, IRepository<UserAccount> accounts, IRepository<Role> roles,
    IRepository<Permission> permissions, IRepository<Department> departments, IRepository<ApprovingBody> bodies,
    IAccessService access, Exporter exporter, IClock clock) : IAuditLogService
{
    private const int PageSize = ListPaging.PageSize;

    private static readonly Expression<Func<AuditEntry, AuditListItemDto>> ToListItem = e => new AuditListItemDto(
        e.Id, e.OccurredAt, e.UserAccount == null ? "System" : e.UserAccount.DisplayName + " (" + e.UserAccount.UserName + ")",
        e.ActingAppointment == null ? null : e.ActingAppointment.Role.Name, e.ModuleCode, e.Action.ToString(),
        e.EntityName, e.EntityKey, e.Summary);

    public async Task<PagedResult<AuditListItemDto>> SearchAsync(AuditSearchRequest request, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.AuditView, departmentId: null, cancellationToken);

        var query = Filter(request);
        var total = await query.CountAsync(cancellationToken);
        var pageNumber = ListPaging.PageFor(request.PageNumber, total);
        var page = await Newest(query).Skip((pageNumber - 1) * PageSize).Take(PageSize).Select(ToListItem).ToListAsync(cancellationToken);
        return new PagedResult<AuditListItemDto>(page, pageNumber, PageSize, total);
    }

    public async Task<FileDownload> ExportAsync(AuditSearchRequest request, ExportFormat format, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.AuditView, departmentId: null, cancellationToken);
        var query = Filter(request);
        await exporter.CheckAsync(Permissions.AuditExport, departmentId: null, format,
            await query.CountAsync(cancellationToken), cancellationToken);

        // The list as the page shows it. The changed values stay out: marks in them must be masked first (Q-05).
        var items = await Newest(query).Select(ToListItem).ToListAsync(cancellationToken);
        var filters = FiltersInWords(request);
        var table = new ExportTable("Audit log", "audit-log", [filters, exporter.ExportedOn()],
            [
                new ExportColumn("Time", ExportColumnKind.DateTime), new ExportColumn("Who"), new ExportColumn("Acting for"),
                new ExportColumn("Module"), new ExportColumn("Action"), new ExportColumn("Record type"),
                new ExportColumn("Record"), new ExportColumn("Summary")
            ],
            [.. items.Select(e => (IReadOnlyList<object?>)
                [e.OccurredAt, e.Who, e.ActingFor, e.ModuleCode, e.Action, e.EntityName, e.EntityKey, e.Summary])]);

        // The entries name the people who acted, so the export itself is logged (FR-SEC-07).
        return await exporter.WriteAsync(table, format, ModuleCodes.Administration, ReportCodes.AuditLog, filters,
            hasPersonalData: true, cancellationToken);
    }

    private IQueryable<AuditEntry> Filter(AuditSearchRequest request)
    {
        var query = entries.Query().AsNoTracking();
        if (request.From is { } from)
        {
            var start = StartOf(from);
            query = query.Where(e => e.OccurredAt >= start);
        }

        if (request.To is { } to && to < DateOnly.MaxValue)
        {
            var end = StartOf(to.AddDays(1));
            query = query.Where(e => e.OccurredAt < end);
        }

        if (!string.IsNullOrWhiteSpace(request.ModuleCode))
            query = query.Where(e => e.ModuleCode == request.ModuleCode);

        if (request.ChangesOnly)
            query = query.Where(e => e.Action != AuditAction.Viewed);
        if (!string.IsNullOrWhiteSpace(request.EntityName))
            query = query.Where(e => e.EntityName == request.EntityName);
        if (!string.IsNullOrWhiteSpace(request.EntityKey))
            query = query.Where(e => e.EntityKey == request.EntityKey.Trim());
        if (!string.IsNullOrWhiteSpace(request.Person))
        {
            var person = request.Person.Trim();
            query = query.Where(e => e.UserAccount!.UserName.Contains(person) || e.UserAccount.DisplayName.Contains(person));
        }

        return query;
    }

    private static IQueryable<AuditEntry> Newest(IQueryable<AuditEntry> query) =>
        query.OrderByDescending(e => e.OccurredAt).ThenByDescending(e => e.Id);

    private static string FiltersInWords(AuditSearchRequest request)
    {
        var parts = new List<string>
        {
            "From " + (request.From?.ToString("d MMM yyyy", CultureInfo.InvariantCulture) ?? "the first entry"),
            "to " + (request.To?.ToString("d MMM yyyy", CultureInfo.InvariantCulture) ?? "today")
        };
        if (!string.IsNullOrWhiteSpace(request.ModuleCode))
            parts.Add("module " + request.ModuleCode);
        if (!string.IsNullOrWhiteSpace(request.Person))
            parts.Add($"person \"{request.Person.Trim()}\"");
        if (!string.IsNullOrWhiteSpace(request.EntityName))
            parts.Add("record type " + request.EntityName);
        if (!string.IsNullOrWhiteSpace(request.EntityKey))
            parts.Add("record " + request.EntityKey.Trim());
        return string.Join(", ", parts) + ".";
    }

    public async Task<AuditDetailsDto> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.AuditView, departmentId: null, cancellationToken);
        var query = entries.Query().AsNoTracking().Where(e => e.Id == id);
        var item = await query.Select(ToListItem).SingleOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("This entry does not exist. Search for it in the audit log.");
        var sourceAddress = await query.Select(e => e.SourceAddress).SingleAsync(cancellationToken);
        var changes = await query.SelectMany(e => e.Changes).OrderBy(c => c.Id).ToListAsync(cancellationToken);

        // NFR-PRV-01: whoever reads the log but may not see the personal data of students learns only that it changed.
        var hidesStudentData = changes.Any(c => StudentPersonalData.IsPersonal(item.EntityName, c.FieldName))
            && !(await access.FindScopeAsync(Permissions.StudentPersonalDataView, cancellationToken)).IsUniversityWide;

        // TODO FR-EXM-13: show semester-final marks as "changed" to everyone until both examiners have submitted (Q-05).
        var hidesMarks = changes.Any(c => MarkSecrecy.IsMark(item.EntityName, c.FieldName)) && !MarkSecrecy.MaySee((await access.FindScopeAsync(Permissions.AuditView, cancellationToken)).Roles);
        var names = new Dictionary<string, IReadOnlyDictionary<string, string>>
        {
            [nameof(UserRole.UserAccountId)] = await NamesAsync(accounts, changes, nameof(UserRole.UserAccountId), a => a.UserName, cancellationToken),
            [nameof(UserRole.RoleId)] = await NamesAsync(roles, changes, nameof(UserRole.RoleId), r => r.Name, cancellationToken),
            [nameof(RolePermission.PermissionId)] = await NamesAsync(permissions, changes, nameof(RolePermission.PermissionId), p => p.Code, cancellationToken),
            [nameof(UserRole.DepartmentId)] = await NamesAsync(departments, changes, nameof(UserRole.DepartmentId), d => d.Code, cancellationToken),
            [nameof(AppointingAuthority.ApprovingBodyId)] = await NamesAsync(bodies, changes, nameof(AppointingAuthority.ApprovingBodyId), b => b.Name, cancellationToken),
            [nameof(AppointingAuthorityChange.RequestedById)] = await NamesAsync(accounts, changes, nameof(AppointingAuthorityChange.RequestedById), a => a.UserName, cancellationToken),
            [nameof(AppointingAuthorityChange.DecidedById)] = await NamesAsync(accounts, changes, nameof(AppointingAuthorityChange.DecidedById), a => a.UserName, cancellationToken)
        };
        return new AuditDetailsDto(item, sourceAddress,
            [.. changes.Select(c => (hidesStudentData && StudentPersonalData.IsPersonal(item.EntityName, c.FieldName)) || (hidesMarks && MarkSecrecy.IsMark(item.EntityName, c.FieldName))
                ? new AuditChangeDto(c.FieldName, null, c.OldValue == c.NewValue ? "not changed" : "changed")
                : new AuditChangeDto(c.FieldName, WithName(c.FieldName, c.OldValue), WithName(c.FieldName, c.NewValue)))]);

        string? WithName(string field, string? value) =>
            value is not null && names.GetValueOrDefault(field)?.GetValueOrDefault(value) is { } name ? $"{name} ({value})" : value;
    }

    public async Task<IReadOnlyList<string>> GetEntityNamesAsync(CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.AuditView, departmentId: null, cancellationToken);
        return await entries.Query().Select(e => e.EntityName).Distinct().OrderBy(name => name).ToListAsync(cancellationToken);
    }

    private DateTimeOffset StartOf(DateOnly day) => new(day.ToDateTime(TimeOnly.MinValue), clock.Now.Offset);

    /// <summary>The log holds the ID of a related row; a reader needs its name.</summary>
    private static async Task<IReadOnlyDictionary<string, string>> NamesAsync<T>(
        IRepository<T> repository, IEnumerable<AuditEntryChange> changes, string field, Func<T, string> name,
        CancellationToken cancellationToken)
        where T : EntityBase
    {
        var ids = changes.Where(c => c.FieldName == field).SelectMany(c => new[] { c.OldValue, c.NewValue })
            .Where(value => value is not null).Select(value => int.Parse(value!, CultureInfo.InvariantCulture)).Distinct().ToList();
        if (ids.Count == 0)
            return new Dictionary<string, string>();

        var rows = await repository.Query().AsNoTracking().Where(row => ids.Contains(row.Id)).ToListAsync(cancellationToken);
        return rows.ToDictionary(row => row.Id.ToString(CultureInfo.InvariantCulture), name);
    }
}
