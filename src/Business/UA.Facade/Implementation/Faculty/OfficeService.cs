using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Faculty;
using UA.Entities.Faculty.Enums;
using UA.Facade.DTO.Faculty;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Faculty;
using UA.Framework.Exceptions;
using UA.Framework.Security;

namespace UA.Facade.Implementation.Faculty;

/// <summary>FR-FAC-04. Offices belong to the whole university, so the permission has no department scope.</summary>
internal sealed class OfficeService(
    IRepository<Office> offices, IRepository<Staff> staff, IAccessService access, IUnitOfWork unitOfWork) : IOfficeService
{
    private const string RuleId = "FR-FAC-04";

    public async Task<IReadOnlyList<OfficeDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.OfficeManage, null, cancellationToken);
        return [.. (await offices.Query().AsNoTracking().OrderBy(o => o.Name).ToListAsync(cancellationToken)).Select(ToDto)];
    }

    public async Task<OfficeDto> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.OfficeManage, null, cancellationToken);
        return ToDto(await offices.Query().AsNoTracking().SingleOrDefaultAsync(o => o.Id == id, cancellationToken) ?? throw NotFound());
    }

    public async Task<int> SaveAsync(SaveOfficeRequest request, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.OfficeManage, null, cancellationToken);
        var code = request.Code.Trim().ToUpperInvariant();
        var name = request.Name.Trim();
        if (code.Length is 0 or > 10)
            throw new BusinessRuleException(RuleId, "The code must have 1 to 10 characters. Enter a short code, for example REG.");
        if (name.Length is 0 or > 100)
            throw new BusinessRuleException(RuleId, "The name must have 1 to 100 characters. Enter the name of the office.");
        if (await offices.Query().AnyAsync(o => o.Id != request.Id && (o.Code == code || o.Name == name), cancellationToken))
            throw new BusinessRuleException(RuleId, "Another office has this code or name. Change that office, or enter another code and name.");

        Office office;
        if (request.Id is { } id)
        {
            office = await offices.Query().SingleOrDefaultAsync(o => o.Id == id, cancellationToken) ?? throw NotFound();
            if (Convert.ToBase64String(office.RowVersion) != request.RowVersion)
                throw new ConcurrencyException();
            if (office.IsActive && !request.IsActive && await staff.Query().AnyAsync(s => s.OfficeId == id && s.IsActive && s.Employee.Status != EmployeeStatus.Left, cancellationToken))
                throw new BusinessRuleException(RuleId, "Staff members still have a post in this office. Move them to another office first.");
        }
        else
        {
            office = new Office();
            await offices.AddAsync(office, cancellationToken);
        }

        office.Code = code;
        office.Name = name;
        office.IsActive = request.IsActive;
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return office.Id;
    }

    private static NotFoundException NotFound() => new("This office does not exist. Choose one from the list.");

    private static OfficeDto ToDto(Office office) =>
        new(office.Id, office.Code, office.Name, office.IsActive, Convert.ToBase64String(office.RowVersion));
}
