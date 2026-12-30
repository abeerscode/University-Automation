using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Administration;
using UA.Facade.DTO.Academics;
using UA.Facade.Interface.Academics;
using UA.Facade.Interface.Administration;
using UA.Facade.Rules.Academics;
using UA.Facade.Rules.Examinations;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Academics;

/// <summary>FR-ACA-15, BR-12, SR-03: a change makes a new version from the next semester, so the marks of an earlier one stay.</summary>
internal sealed class AttendanceScaleService(
    IRepository<AttendanceScale> scales, IRepository<UserAccount> accounts, IAccessService access, IClock clock, IUnitOfWork unitOfWork) : IAttendanceScaleService
{
    public async Task<IReadOnlyList<AttendanceScaleDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        var scope = await access.RequireAsync(Permissions.AttendanceScaleManage, cancellationToken);
        var own = scope.DepartmentIds.ToList();
        var rows = await scales.Query().AsNoTracking().Include(s => s.Department).Include(s => s.Bands)
            .Where(s => s.Department.IsActive && (scope.IsUniversityWide || own.Contains(s.DepartmentId))).ToListAsync(cancellationToken);
        var authors = rows.Select(s => s.CreatedBy).Distinct().ToList();
        var names = await accounts.Query().Where(a => authors.Contains(a.Id)).ToDictionaryAsync(a => a.Id, a => a.DisplayName, cancellationToken);
        return
        [
            .. rows.GroupBy(s => s.DepartmentId).OrderBy(g => g.Key).Select(g =>
            {
                var inForce = g.Where(s => s.IsCurrent && s.EffectiveFrom <= clock.Today).MaxBy(s => s.EffectiveFrom);
                return new AttendanceScaleDto(g.Key, g.First().Department.Name, MarkSchemeVersioning.StartOfChange(clock.Today),
                [
                    .. g.OrderByDescending(s => s.VersionNo).Select(s => new AttendanceScaleVersionDto(
                        s.VersionNo, s.EffectiveFrom, !s.IsCurrent ? "Replaced" : s.EffectiveFrom > clock.Today ? "Upcoming" : s == inForce ? "In force" : "Past", s.MaximumMarks, BandsOf(s),
                        s.CreatedBy is { } author ? names.GetValueOrDefault(author, "Unknown") : "System", s.CreatedAt, s.Reason))
                ]);
            })
        ];
    }

    public async Task<DateOnly> SaveAsync(
        int departmentId, int versionNo, decimal maximum, IReadOnlyCollection<ScaleBandDto> bands, string reason, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.AttendanceScaleManage, departmentId, cancellationToken);
        if (AttendanceRule.FindScaleProblem(maximum, [.. bands.Select(b => new AttendanceBand(b.LowerBound, b.Marks))]) is { } problem)
            throw new BusinessRuleException(AttendanceRule.ScaleRuleId, problem);
        if (string.IsNullOrWhiteSpace(reason))
            throw new BusinessRuleException(AttendanceRule.ScaleRuleId, "The reason is missing. Say why the scale changes.");
        var start = MarkSchemeVersioning.StartOfChange(clock.Today);
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var last = await scales.Query().Include(s => s.Bands).Where(s => s.DepartmentId == departmentId).OrderByDescending(s => s.VersionNo).FirstOrDefaultAsync(cancellationToken)
                ?? throw new NotFoundException("This department has no attendance scale.");
            if (last.VersionNo != versionNo)
                throw new ConcurrencyException();
            if (last.MaximumMarks == maximum && BandsOf(last).SequenceEqual(bands.OrderByDescending(b => b.LowerBound)))
                throw new BusinessRuleException(AttendanceRule.ScaleRuleId, "This is the present scale. Change a band, or go back.");
            var replaced = last.EffectiveFrom == start ? last : null;
            if (replaced is not null)
            {
                replaced.IsCurrent = false;
                await unitOfWork.SaveChangesAsync(cancellationToken); // only one version may start on a day
            }

            var scale = new AttendanceScale
            {
                DepartmentId = departmentId, VersionNo = last.VersionNo + 1, EffectiveFrom = start, MaximumMarks = maximum, SupersedesId = replaced?.Id, Reason = reason.Trim()
            };
            foreach (var band in bands)
                scale.Bands.Add(new AttendanceScaleBand { LowerBound = band.LowerBound, Marks = band.Marks });
            await scales.AddAsync(scale, cancellationToken);
        }, cancellationToken);
        return start;
    }

    private static List<ScaleBandDto> BandsOf(AttendanceScale scale) => [.. scale.Bands.OrderByDescending(b => b.LowerBound).Select(b => new ScaleBandDto(b.LowerBound, b.Marks))];
}
