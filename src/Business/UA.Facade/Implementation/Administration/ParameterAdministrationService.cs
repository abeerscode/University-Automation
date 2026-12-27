using System.Globalization;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Administration;
using UA.Facade.DTO.Administration;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Rules.Academics;
using UA.Facade.Rules.Administration;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Administration;

internal sealed class ParameterAdministrationService(
    IRepository<ConfigurationParameter> parameters, IRepository<ConfigurationParameterValue> values, IRepository<UserAccount> accounts,
    IRepository<Batch> batches, IRepository<Program> programs,
    IReferenceDataService reference, IApprovalReferenceService approvals, IUnitOfWork unitOfWork, IAccessService access, AuditContext auditContext, IClock clock)
    : IParameterAdministrationService
{
    private const string RuleId = "FR-SEC-08";

    public async Task<IReadOnlyList<ParameterListItemDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        await access.RequireAsync(Permissions.ParameterView, cancellationToken);
        var rows = await parameters.Query().AsNoTracking().AsSplitQuery()
            .Include(p => p.OwnerRole).Include(p => p.Values.Where(v => v.IsCurrent)).ThenInclude(v => v.Department)
            .OrderBy(p => p.Id).ToListAsync(cancellationToken);
        var scopes = new Dictionary<string, AccessScopeDto>();
        foreach (var role in rows.Select(p => p.OwnerRole.Code).Distinct())
            scopes[role] = await access.FindScopeAsync(Permissions.ParameterManage, role, cancellationToken);
        return [.. rows.Select(p => new ParameterListItemDto(
            p.Id, p.Code[..p.Code.IndexOf('.', StringComparison.Ordinal)], p.Name, Show(InForce(p.Values, null)!.Value, p.Unit),
            p.OwnerRole.Name, [.. Notes(p)], p.IsPerDepartment,
            scopes[p.OwnerRole.Code].IsUniversityWide || (p.IsPerDepartment && scopes[p.OwnerRole.Code].DepartmentIds.Count > 0)))];
    }

    public async Task<ParameterDetailsDto> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        await access.RequireAsync(Permissions.ParameterView, cancellationToken);
        var parameter = await Detailed().Include(p => p.Values).ThenInclude(v => v.ApprovalRecord)
            .SingleOrDefaultAsync(p => p.Id == id, cancellationToken) ?? throw NotFound();

        var authorIds = parameter.Values.Select(v => v.CreatedBy).Distinct().ToList();
        var authors = await accounts.Query().Where(a => authorIds.Contains(a.Id))
            .Select(a => new { a.Id, a.DisplayName }).ToDictionaryAsync(a => a.Id, a => a.DisplayName, cancellationToken);
        var scope = await access.FindScopeAsync(Permissions.ParameterManage, parameter.OwnerRole.Code, cancellationToken);

        List<ParameterScopeDto> scopes = [ToScope(null, "The whole university")];
        if (parameter.IsPerDepartment)
            scopes.AddRange((await reference.GetDepartmentsAsync(cancellationToken)).Select(d => ToScope(d.Id, d.Name)));
        return new ParameterDetailsDto(parameter.Id, parameter.Code, parameter.Name, parameter.Unit, parameter.OwnerRole.Name,
            parameter.AuthorityBody?.Name, parameter.AppliesFrom.ToString(),
            ParameterRule.EffectiveFrom(parameter.AppliesFrom, clock.Today), parameter.RequirementId, scopes);

        ParameterScopeDto ToScope(int? departmentId, string name)
        {
            var own = parameter.Values.Where(v => v.DepartmentId == departmentId).OrderByDescending(v => v.VersionNo).ToList();
            var inForce = InForce(parameter.Values, departmentId)!;
            return new ParameterScopeDto(departmentId, name, Show(inForce.Value, parameter.Unit), inForce.DepartmentId == departmentId,
                own.Count == 0 ? 0 : own[0].VersionNo,
                scope.IsUniversityWide || (departmentId is { } one && scope.DepartmentIds.Contains(one)),
                [.. own.Select(v => new ParameterVersionDto(v.VersionNo, Show(v.Value, parameter.Unit), v.EffectiveFrom,
                    !v.IsCurrent ? "Replaced" : v.EffectiveFrom > clock.Today ? "Upcoming" : v == inForce ? "In force" : "Past",
                    v.CreatedBy is { } author ? authors.GetValueOrDefault(author, "Unknown") : "System", v.CreatedAt, v.Reason,
                    v.ApprovalRecord?.ReferenceNo))]);
        }
    }

    public async Task<string?> FindWarningAsync(ParameterChange change, CancellationToken cancellationToken = default)
    {
        var parameter = await Detailed().SingleOrDefaultAsync(p => p.Id == change.ParameterId, cancellationToken) ?? throw NotFound();
        await access.RequireRoleForAsync(Permissions.ParameterManage, parameter.OwnerRole.Code, change.DepartmentId, cancellationToken);
        if (ParameterRule.Normalize(parameter.DataType, change.Value) is not { } value
            || ParameterRule.FindProblem(parameter, value, partner: null) is not null)
            return null; // the change itself says what is wrong
        return FindWarning(parameter, change, value, await FindPresentAsync(parameter, change.DepartmentId, cancellationToken));
    }

    public async Task<DateOnly> ChangeAsync(ParameterChange change, CancellationToken cancellationToken = default)
    {
        var parameter = await Detailed().SingleOrDefaultAsync(p => p.Id == change.ParameterId, cancellationToken) ?? throw NotFound();
        if (change.DepartmentId is not null && !parameter.IsPerDepartment)
            throw new BusinessRuleException(RuleId, "This parameter has one value for the whole university. Change that one.");
        await access.RequireRoleForAsync(Permissions.ParameterManage, parameter.OwnerRole.Code, change.DepartmentId, cancellationToken);
        if (change.DepartmentId is { } departmentId
            && (await reference.GetDepartmentsAsync(cancellationToken)).All(d => d.Id != departmentId))
            throw new NotFoundException("This department does not exist or is not active. Open the parameter again.");

        var effectiveFrom = ParameterRule.EffectiveFrom(parameter.AppliesFrom, clock.Today);
        var value = ParameterRule.Normalize(parameter.DataType, change.Value)
            ?? throw new BusinessRuleException(RuleId, $"\"{change.Value.Trim()}\" is not a value for this parameter. Enter a number like the present one.");

        int? approvalRecordId = null;
        if (parameter.AuthorityBody is { } body)
        {
            if (string.IsNullOrWhiteSpace(change.ReferenceNo))
                throw new BusinessRuleException("BR-41", $"The {body.Name} approves a change of this parameter. Enter the reference number of its decision.");
            approvalRecordId = await approvals.RequireAsync(
                change.ReferenceNo, ApprovalTypeCodes.ParameterChange, change.DepartmentId, body.Code, cancellationToken);
        }

        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            foreach (var (department, partner) in await FindPartnersAsync(parameter.Code, change.DepartmentId, effectiveFrom, cancellationToken))
            {
                if (ParameterRule.FindProblem(parameter, value, partner) is { } problem)
                    throw new BusinessRuleException(RuleId, department is null ? problem : $"{department} has a value of its own. {problem}");
            }
            if (parameter.Code is ParameterCodes.SeatsPerIntake or ParameterCodes.SectionSize)
                await CheckBatchesAsync(parameter.Id, change.DepartmentId, effectiveFrom, cancellationToken);
            if (ParameterRule.RegistrationCodes.Contains(parameter.Code))
                await CheckRegistrationAsync(parameter.Code, value, effectiveFrom, cancellationToken);

            var last = await values.Query()
                .Where(v => v.ConfigurationParameterId == parameter.Id && v.DepartmentId == change.DepartmentId)
                .OrderByDescending(v => v.VersionNo).FirstOrDefaultAsync(cancellationToken);
            if ((last?.VersionNo ?? 0) != change.LastVersionNo)
                throw new ConcurrencyException();
            if (last is not null && ParameterRule.Normalize(parameter.DataType, last.Value) == value)
                throw new BusinessRuleException(RuleId, last.EffectiveFrom > clock.Today
                    ? "This value is planned already. Nothing needs to be done."
                    : "This is the present value. Enter another one.");

            // A new version is a new row, so the log would show only the new value (Q-06).
            var present = await FindPresentAsync(parameter, change.DepartmentId, cancellationToken);
            if (FindWarning(parameter, change, value, present) is { } warning)
                throw new BusinessRuleException(RuleId, warning);
            auditContext.Summary = $"{parameter.Name}: {Show(present, parameter.Unit)} changed to {Show(value, parameter.Unit)}, from {Show(effectiveFrom)}";

            var replaced = last?.EffectiveFrom == effectiveFrom ? last : null;
            if (replaced is not null)
            {
                replaced.IsCurrent = false;
                await unitOfWork.SaveChangesAsync(cancellationToken); // only one version may start on a day
            }

            await values.AddAsync(new ConfigurationParameterValue
            {
                ConfigurationParameterId = parameter.Id,
                DepartmentId = change.DepartmentId,
                VersionNo = change.LastVersionNo + 1,
                Value = value,
                EffectiveFrom = effectiveFrom,
                SupersedesId = replaced?.Id,
                ApprovalRecordId = approvalRecordId,
                Reason = string.IsNullOrWhiteSpace(change.Reason) ? null : change.Reason.Trim()
            }, cancellationToken);
        }, cancellationToken);
        return effectiveFrom;
    }

    /// <summary>
    /// FR-ACA-06, SR-03. The programs are written too, and read here before the batches: a batch made at the same moment conflicts (SR-12).
    /// </summary>
    private async Task CheckBatchesAsync(int parameterId, int? departmentId, DateOnly date, CancellationToken cancellationToken)
    {
        foreach (var program in await programs.Query().Where(p => p.IsActive && (departmentId == null || p.DepartmentId == departmentId)).ToListAsync(cancellationToken))
            programs.Update(program);
        if (BatchRule.FindParameterProblem(date.Year, await FindLastBatchYearAsync(parameterId, departmentId, date, cancellationToken)) is { } problem)
            throw new BusinessRuleException(BatchRule.RuleId, departmentId is null
                ? $"{problem} A department that has no such batch yet can get a value of its own."
                : problem);
    }

    /// <summary>The newest batch that this value would have decided. A department with a value of its own does not follow the university's.</summary>
    private async Task<int?> FindLastBatchYearAsync(int parameterId, int? departmentId, DateOnly date, CancellationToken cancellationToken)
    {
        if (departmentId is not null)
            return await batches.Query().Where(b => b.Program.DepartmentId == departmentId).MaxAsync(b => (int?)b.AdmissionYear, cancellationToken);
        var withOwnValue = await values.Query()
            .Where(v => v.ConfigurationParameterId == parameterId && v.DepartmentId != null && v.IsCurrent && v.EffectiveFrom <= date)
            .Select(v => v.DepartmentId!.Value).Distinct().ToListAsync(cancellationToken);
        return await batches.Query().Where(b => !withOwnValue.Contains(b.Program.DepartmentId)).MaxAsync(b => (int?)b.AdmissionYear, cancellationToken);
    }

    private static string? FindWarning(ConfigurationParameter parameter, ParameterChange change, string value, string present) =>
        ParameterRule.IsLargeChange(parameter.DataType, present, value)
        && ParameterRule.Normalize(parameter.DataType, change.ConfirmedValue ?? "") != value
            ? $"This is an unusually large change, from {Show(present, parameter.Unit)} to {Show(value, parameter.Unit)}. Check the value, then confirm it or enter another one."
            : null;

    private async Task<string> FindPresentAsync(ConfigurationParameter parameter, int? departmentId, CancellationToken cancellationToken) =>
        InForce(await values.Query().AsNoTracking().Where(v => v.ConfigurationParameterId == parameter.Id)
            .ToListAsync(cancellationToken), departmentId)!.Value;

    /// <summary>BR-09, Q-26. As for a pair, every change writes one and the same row, so that two at the same moment conflict (SR-12).</summary>
    private async Task CheckRegistrationAsync(string code, string value, DateOnly date, CancellationToken cancellationToken)
    {
        parameters.Update(await parameters.Query().SingleAsync(p => p.Code == ParameterCodes.LastRegistrationDay, cancellationToken));
        var rows = await values.Query().AsNoTracking().Include(v => v.ConfigurationParameter)
            .Where(v => ParameterRule.RegistrationCodes.Contains(v.ConfigurationParameter.Code) && v.IsCurrent).ToListAsync(cancellationToken);
        if (ParameterRule.FindRegistrationProblem(ValueOf(ParameterCodes.RegistrationDays), ValueOf(ParameterCodes.LateRegistrationDays),
                ValueOf(ParameterCodes.LastRegistrationDay)) is { } problem)
            throw new BusinessRuleException("BR-09", problem);

        int ValueOf(string other) => int.Parse(
            other == code ? value : InForce(rows.Where(v => v.ConfigurationParameter.Code == other), null, date)!.Value, CultureInfo.InvariantCulture);
    }

    private IQueryable<ConfigurationParameter> Detailed() =>
        parameters.Query().AsNoTracking().AsSplitQuery().Include(p => p.OwnerRole).Include(p => p.AuthorityBody);

    /// <summary>
    /// The values that the new one is compared with, when the parameter is one of a pair; otherwise one null. A change for the
    /// whole university also counts in a department that has its own value only for the partner (Q-13). Every change of the pair also writes
    /// the same parameter row, read here before the value: of two changes at the same moment the second conflicts (SR-12).
    /// </summary>
    private async Task<List<(string? Department, decimal? Value)>> FindPartnersAsync(
        string code, int? departmentId, DateOnly date, CancellationToken cancellationToken)
    {
        if (ParameterRule.PartnerOf(code) is not { } partnerCode)
            return [(null, null)];

        var firstCode = string.CompareOrdinal(code, partnerCode) < 0 ? code : partnerCode;
        parameters.Update(await parameters.Query().SingleAsync(p => p.Code == firstCode, cancellationToken));
        var rows = await values.Query().AsNoTracking().Include(v => v.ConfigurationParameter).Include(v => v.Department)
            .Where(v => (v.ConfigurationParameter.Code == partnerCode || v.ConfigurationParameter.Code == code)
                && v.IsCurrent && v.EffectiveFrom <= date)
            .ToListAsync(cancellationToken);
        var partners = rows.Where(v => v.ConfigurationParameter.Code == partnerCode).ToList();
        List<(string? Department, decimal? Value)> found = [(null, PartnerFor(departmentId))];
        if (departmentId is null)
        {
            var withOwnValue = rows.Where(v => v.ConfigurationParameter.Code == code).Select(v => v.DepartmentId).ToHashSet();
            found.AddRange(partners.Where(v => v.DepartmentId is not null && !withOwnValue.Contains(v.DepartmentId))
                .DistinctBy(v => v.DepartmentId).Select(v => ((string?)v.Department!.Name, PartnerFor(v.DepartmentId))));
        }

        return found;

        decimal? PartnerFor(int? department) => decimal.Parse(InForce(partners, department, date)!.Value, CultureInfo.InvariantCulture);
    }

    /// <summary>The department's own value when it has one, otherwise the university's.</summary>
    private ConfigurationParameterValue? InForce(IEnumerable<ConfigurationParameterValue> rows, int? departmentId, DateOnly? date = null) =>
        rows.Where(v => v.IsCurrent && v.EffectiveFrom <= (date ?? clock.Today) && (v.DepartmentId is null || v.DepartmentId == departmentId))
            .OrderByDescending(v => v.DepartmentId is not null).ThenByDescending(v => v.EffectiveFrom).FirstOrDefault();

    private IEnumerable<string> Notes(ConfigurationParameter parameter)
    {
        foreach (var value in parameter.Values.OrderBy(v => v.EffectiveFrom))
        {
            var isUpcoming = value.EffectiveFrom > clock.Today;
            if (isUpcoming || (value.DepartmentId is not null && value == InForce(parameter.Values, value.DepartmentId)))
                yield return (value.Department is null ? "" : $"{value.Department.Code}: ") + Show(value.Value, parameter.Unit)
                    + (isUpcoming ? $" from {Show(value.EffectiveFrom)}" : "");
        }
    }

    private static string Show(DateOnly date) => date.ToString("d MMM yyyy", CultureInfo.InvariantCulture);

    private static string Show(string value, string? unit) => unit switch
    {
        null or "grade" => value,
        "%" => value + "%",
        "GPA" or "CGPA" => $"{unit} {decimal.Parse(value, CultureInfo.InvariantCulture).ToString("0.00", CultureInfo.InvariantCulture)}",
        _ => $"{value} {unit}"
    };

    private static NotFoundException NotFound() => new("This parameter does not exist. Choose one from the list.");
}
