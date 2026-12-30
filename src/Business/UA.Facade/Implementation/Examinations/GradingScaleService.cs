using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Administration;
using UA.Entities.Examinations;
using UA.Facade.DTO.Examinations;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Interface.Examinations;
using UA.Facade.Rules.Examinations;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Examinations;

/// <summary>FR-EXM-26, BR-18, SR-03: a change makes a new version from the next semester, so the grades of an earlier one stay.</summary>
internal sealed class GradingScaleService(
    IRepository<GradingScale> scales, IRepository<UserAccount> accounts, IApprovalReferenceService approvals, IAccessService access, IClock clock, IUnitOfWork unitOfWork)
    : IGradingScaleService
{
    public async Task<IReadOnlyList<GradingScaleDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.GradingScaleManage, null, cancellationToken);
        var rows = await scales.Query().AsNoTracking().Include(s => s.Department).Include(s => s.Grades).Include(s => s.ApprovalRecord)
            .Where(s => s.Department.IsActive).ToListAsync(cancellationToken);
        var authors = rows.Select(s => s.CreatedBy).Distinct().ToList();
        var names = await accounts.Query().Where(a => authors.Contains(a.Id)).ToDictionaryAsync(a => a.Id, a => a.DisplayName, cancellationToken);
        return
        [
            .. rows.GroupBy(s => s.DepartmentId).OrderBy(g => g.Key).Select(g =>
            {
                var inForce = g.Where(s => s.IsCurrent && s.EffectiveFrom <= clock.Today).MaxBy(s => s.EffectiveFrom);
                return new GradingScaleDto(g.Key, g.First().Department.Name, MarkSchemeVersioning.StartOfChange(clock.Today),
                [
                    .. g.OrderByDescending(s => s.VersionNo).Select(s => new GradingScaleVersionDto(
                        s.VersionNo, s.EffectiveFrom, !s.IsCurrent ? "Replaced" : s.EffectiveFrom > clock.Today ? "Upcoming" : s == inForce ? "In force" : "Past",
                        [.. s.Grades.OrderByDescending(l => l.LowerBound).Select(l => new GradeLineDto(l.LetterGrade, l.GradePoint, l.LowerBound))],
                        s.CreatedBy is { } author ? names.GetValueOrDefault(author, "Unknown") : "System", s.Reason, s.ApprovalRecord?.ReferenceNo))
                ]);
            })
        ];
    }

    public async Task<DateOnly> ChangeAsync(ChangeGradingScaleRequest request, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.GradingScaleManage, null, cancellationToken);
        List<GradeLine> lines = [.. request.Grades.Select(g => new GradeLine(g.Letter, g.Point, g.LowerBound)).OrderByDescending(l => l.LowerBound)];
        if (GradingScaleRule.FindProblem(lines) is { } problem)
            throw Refuse(problem);
        if (string.IsNullOrWhiteSpace(request.Reason))
            throw Refuse("The reason is missing. Say why the scale changes.");
        var start = MarkSchemeVersioning.StartOfChange(clock.Today);
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var last = await scales.Query().Include(s => s.Grades).Where(s => s.DepartmentId == request.DepartmentId).OrderByDescending(s => s.VersionNo).FirstOrDefaultAsync(cancellationToken)
                ?? throw new NotFoundException("This department has no grading scale.");
            if (last.VersionNo != request.VersionNo)
                throw new ConcurrencyException();
            if (last.Grades.OrderByDescending(l => l.LowerBound).Select(l => new GradeLine(l.LetterGrade, l.GradePoint, l.LowerBound)).SequenceEqual(lines))
                throw Refuse("This is the present scale. Change a grade, or go back.");
            var approvalId = string.IsNullOrWhiteSpace(request.ReferenceNo) ? (int?)null
                : await approvals.RequireAsync(request.ReferenceNo, ApprovalTypeCodes.ParameterChange, request.DepartmentId, cancellationToken: cancellationToken);
            var replaced = last.EffectiveFrom == start ? last : null;
            if (replaced is not null)
            {
                replaced.IsCurrent = false;
                await unitOfWork.SaveChangesAsync(cancellationToken); // only one version may start on a day
            }

            var scale = new GradingScale
            {
                DepartmentId = request.DepartmentId, VersionNo = last.VersionNo + 1, EffectiveFrom = start, SupersedesId = replaced?.Id, ApprovalRecordId = approvalId, Reason = request.Reason.Trim()
            };
            foreach (var line in lines)
                scale.Grades.Add(new GradingScaleGrade { LetterGrade = line.Letter, GradePoint = line.Point, LowerBound = line.LowerBound });
            await scales.AddAsync(scale, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }, cancellationToken);
        return start;
    }

    private static BusinessRuleException Refuse(string message) => new(GradingScaleRule.RuleId, message);
}
