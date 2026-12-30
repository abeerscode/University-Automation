using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Finance;
using UA.Entities.Finance.Enums;
using UA.Facade.DTO.Finance;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Interface.Finance;
using UA.Facade.Rules.Academics;
using UA.Facade.Rules.Finance;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Finance;

internal sealed class FeeService(
    IRepository<FeeType> feeTypes, IRepository<FeeRate> rates, IRepository<Department> departments, IApprovalReferenceService approvals, IAccessService access,
    IClock clock, IUnitOfWork unitOfWork) : IFeeService
{
    private const string RuleId = FeeRateRule.RuleId;

    public async Task<FeeListDto> ListAsync(int departmentId, CancellationToken cancellationToken = default)
    {
        await access.RequireAsync(Permissions.FeeRateView, cancellationToken);
        var types = await feeTypes.Query().AsNoTracking().Where(t => t.IsActive && t.Code != FeeTypeCodes.OpeningBalance).OrderBy(t => t.Id).ToListAsync(cancellationToken);
        var rows = await rates.Query().AsNoTracking().Include(r => r.ApprovalRecord).Where(r => r.IsCurrent && (r.DepartmentId == departmentId || r.DepartmentId == null))
            .ToListAsync(cancellationToken);
        List<FeeDto> fees = [.. types.Select(t => ToDto(t, [.. rows.Where(r => r.FeeTypeId == t.Id)]))];
        return new FeeListDto(departmentId, fees, await MayChangeAsync(cancellationToken), fees.Any(f => f.Rates.Any(r => r is { IsProvisional: true, State: "In force" })));
    }

    public async Task<FeeHistoryDto> GetAsync(int feeTypeId, int? departmentId, CancellationToken cancellationToken = default)
    {
        await access.RequireAsync(Permissions.FeeRateView, cancellationToken);
        var type = await feeTypes.Query().AsNoTracking().SingleOrDefaultAsync(t => t.Id == feeTypeId, cancellationToken) ?? throw NotFound();
        var ofDepartment = type.ChargeUnit == FeeChargeUnit.PerApplication ? null : departmentId;
        var department = await departments.Query().Where(d => d.Id == ofDepartment).Select(d => d.Code).SingleOrDefaultAsync(cancellationToken);
        if (department is null && type.ChargeUnit != FeeChargeUnit.PerApplication)
            throw new NotFoundException("Choose the department of the fee.");
        var rows = await rates.Query().AsNoTracking().Include(r => r.ApprovalRecord).Where(r => r.FeeTypeId == feeTypeId && r.DepartmentId == ofDepartment).ToListAsync(cancellationToken);
        return new FeeHistoryDto(ToDto(type, [.. rows.Where(r => r.IsCurrent)]), ofDepartment, department,
            [.. rows.OrderByDescending(r => r.EffectiveFrom).ThenByDescending(r => r.FromAdmissionYear).ThenBy(r => r.CourseType).ThenByDescending(r => r.VersionNo).Select(r => ToDto(r, rows))],
            await MayChangeAsync(cancellationToken));
    }

    public Task SetRateAsync(SetFeeRateRequest request, CancellationToken cancellationToken = default) => unitOfWork.ExecuteInTransactionAsync(async () =>
    {
        await access.RequireForAsync(Permissions.FeeRateManage, null, cancellationToken);
        var type = await feeTypes.Query().SingleOrDefaultAsync(t => t.Id == request.FeeTypeId && t.IsActive, cancellationToken) ?? throw NotFound();
        if (type.Code == FeeTypeCodes.OpeningBalance)
            throw Refuse("An opening balance comes from the old accounts and has no rate.");
        int? departmentId = type.ChargeUnit == FeeChargeUnit.PerApplication ? null : request.DepartmentId ?? throw Refuse("Choose the department.");
        CourseType? courseType = null;
        if (!string.IsNullOrEmpty(request.CourseType))
        {
            if (type.Code != FeeTypeCodes.Examination)
                throw Refuse("Only the examination fee can differ by the type of course.");
            courseType = Enum.TryParse<CourseType>(request.CourseType, out var parsed) ? parsed : throw Refuse("Choose the type of course from the list.");
        }
        if (request.Amount < 0 || decimal.Round(request.Amount, 2) != request.Amount)
            throw Refuse("Enter the amount in Taka with at most two decimals. 0 means that there is no fee.");
        if (request.SemesterNo is not (1 or 2) || request.SemesterYear is < 2000 or > 2100 || request.FromAdmissionYear is < 2000 or > 2100)
            throw Refuse("Choose the semester and the first batch.");

        var from = AcademicCalendarRule.Semester(request.SemesterYear, request.SemesterNo).Start;
        var rows = await rates.Query().Where(r => r.FeeTypeId == type.Id && r.DepartmentId == departmentId).ToListAsync(cancellationToken);
        var current = rows.Where(r => r.IsCurrent).ToList();
        var holds = FeeRateRule.InEffect(current, request.FromAdmissionYear, from);
        var sameStart = current.Where(r => r.FromAdmissionYear == request.FromAdmissionYear && r.EffectiveFrom == from).ToList();
        // The other types of course of an examination fee that has just replaced a provisional one belong to the same change.
        var replaced = sameStart.Find(r => r.CourseType == courseType);
        if (FeeRateRule.FindStartProblem(from, clock.Today, replaced?.IsProvisional ?? (holds.Any(r => r.IsProvisional) || sameStart.Count > 0)) is { } late)
            throw new BusinessRuleException("SR-03", late);
        if (FeeRateRule.FindMixProblem(sameStart.Where(r => r != replaced), courseType) is { } mixed)
            throw Refuse(mixed);
        if (from <= clock.Today)
            replaced ??= current.Find(r => r.IsProvisional && r.FromAdmissionYear == request.FromAdmissionYear);

        var approvalId = await approvals.RequireAsync(request.ApprovalReference, ApprovalTypeCodes.FeeApproval, departmentId, ApprovingBodyCodes.Syndicate, cancellationToken);
        if (replaced is not null)
        {
            replaced.IsCurrent = false;
            await unitOfWork.SaveChangesAsync(cancellationToken); // the unique index allows one current row
        }

        await rates.AddAsync(new FeeRate
        {
            FeeTypeId = type.Id, DepartmentId = departmentId, CourseType = courseType, FromAdmissionYear = (short)request.FromAdmissionYear, EffectiveFrom = from,
            Amount = request.Amount, ApprovalRecordId = approvalId, SupersedesId = replaced?.Id, IsCurrent = true,
            VersionNo = 1 + rows.Where(r => r.CourseType == courseType && r.FromAdmissionYear == request.FromAdmissionYear && r.EffectiveFrom == from).Select(r => r.VersionNo).DefaultIfEmpty().Max()
        }, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }, cancellationToken);

    public async Task SetDueDaysAsync(int feeTypeId, string rowVersion, int days, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.FeeRateManage, null, cancellationToken);
        var type = await feeTypes.Query().SingleOrDefaultAsync(t => t.Id == feeTypeId, cancellationToken) ?? throw NotFound();
        if (Convert.ToBase64String(type.RowVersion) != rowVersion)
            throw new ConcurrencyException();
        if (type.DueDays is null)
            throw Refuse("The due date of this fee comes from the academic calendar or the admission circular.");
        if (days is < 0 or > 365)
            throw Refuse("Enter the days to pay, from 0 to 365.");
        type.DueDays = (short)days;
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<bool> MayChangeAsync(CancellationToken cancellationToken) =>
        (await access.FindScopeAsync(Permissions.FeeRateManage, cancellationToken)).IsUniversityWide;

    private FeeDto ToDto(FeeType type, IReadOnlyList<FeeRate> current) => new(type.Id, type.Code, type.Name, type.ChargeUnit.ToString(), type.DueDays, type.LapsesUnpaid,
        [.. current.Select(r => ToDto(r, current)).Where(r => r.State is "In force" or "Upcoming").OrderByDescending(r => r.FromAdmissionYear).ThenBy(r => r.EffectiveFrom)], Convert.ToBase64String(type.RowVersion));

    private FeeRateDto ToDto(FeeRate rate, IReadOnlyList<FeeRate> all) => new(rate.Id, rate.CourseType?.ToString(), rate.FromAdmissionYear, rate.EffectiveFrom, rate.Amount,
        rate.IsProvisional, rate.ApprovalRecord?.ReferenceNo,
        !rate.IsCurrent ? "Replaced" : rate.EffectiveFrom > clock.Today ? "Upcoming"
            : FeeRateRule.InEffect(all, rate.FromAdmissionYear, clock.Today).Contains(rate) ? "In force" : "Past");

    private static NotFoundException NotFound() => new("This fee does not exist. Choose one from the list.");

    private static BusinessRuleException Refuse(string message) => new(RuleId, message);
}
