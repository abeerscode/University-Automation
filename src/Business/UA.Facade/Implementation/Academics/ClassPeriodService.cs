using System.Globalization;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Administration;
using UA.Facade.DTO.Academics;
using UA.Facade.Interface.Academics;
using UA.Facade.Interface.Administration;
using UA.Facade.Rules.Academics;
using UA.Facade.Rules.Common;
using UA.Facade.Rules.Examinations;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Academics;

/// <summary>FR-ACA-11, SR-03: a change makes a new version from the next semester, so an earlier routine keeps its times.</summary>
internal sealed class ClassPeriodService(
    IRepository<ClassPeriodSet> sets, IRepository<RoutineSlot> slots, IRepository<UserAccount> accounts, IAccessService access, IClock clock, IUnitOfWork unitOfWork) : IClassPeriodService
{
    public async Task<IReadOnlyList<ClassPeriodsDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        var scope = await access.RequireAsync(Permissions.ClassPeriodManage, cancellationToken);
        var own = scope.DepartmentIds.ToList();
        var rows = await sets.Query().AsNoTracking().Include(s => s.Department).Include(s => s.Periods)
            .Where(s => s.Department.IsActive && (scope.IsUniversityWide || own.Contains(s.DepartmentId))).ToListAsync(cancellationToken);
        var authors = rows.Select(s => s.CreatedBy).Distinct().ToList();
        var names = await accounts.Query().Where(a => authors.Contains(a.Id)).ToDictionaryAsync(a => a.Id, a => a.DisplayName, cancellationToken);
        return
        [
            .. rows.GroupBy(s => s.DepartmentId).OrderBy(g => g.Key).Select(g =>
            {
                var inForce = InForce(g, clock.Today);
                return new ClassPeriodsDto(g.Key, g.First().Department.Name, MarkSchemeVersioning.StartOfChange(clock.Today),
                [
                    .. g.OrderByDescending(s => s.VersionNo).Select(s => new ClassPeriodVersionDto(
                        s.VersionNo, s.EffectiveFrom, !s.IsCurrent ? "Replaced" : s.EffectiveFrom > clock.Today ? "Upcoming" : s == inForce ? "In force" : "Past",
                        Starts(s, ClassPeriodType.Theory), Starts(s, ClassPeriodType.Sessional), s.CreatedBy is { } author ? names.GetValueOrDefault(author, "Unknown") : "System",
                        s.CreatedAt, s.Reason))
                ]);
            })
        ];
    }

    public async Task<DateOnly> SaveAsync(
        int departmentId, int versionNo, IReadOnlyCollection<TimeOnly> theory, IReadOnlyCollection<TimeOnly> sessional, string reason, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.ClassPeriodManage, departmentId, cancellationToken);
        if ((ClassPeriodRule.FindProblem(ClassPeriodType.Theory, theory) ?? ClassPeriodRule.FindProblem(ClassPeriodType.Sessional, sessional)) is { } problem)
            throw new BusinessRuleException(ClassPeriodRule.RuleId, problem);
        if (string.IsNullOrWhiteSpace(reason))
            throw new BusinessRuleException(ClassPeriodRule.RuleId, "The reason is missing. Say why the class periods change.");
        var start = MarkSchemeVersioning.StartOfChange(clock.Today);
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var all = await sets.Query().Include(s => s.Periods).Where(s => s.DepartmentId == departmentId).ToListAsync(cancellationToken);
            var last = all.MaxBy(s => s.VersionNo) ?? throw new NotFoundException("This department has no class periods.");
            if (last.VersionNo != versionNo)
                throw new ConcurrencyException();
            if (Starts(last, ClassPeriodType.Theory).SequenceEqual(theory.Order()) && Starts(last, ClassPeriodType.Sessional).SequenceEqual(sessional.Order()))
                throw new BusinessRuleException(ClassPeriodRule.RuleId, "These are the present periods. Change a start time, or go back.");
            await RequireUnusedAsync(departmentId, start, cancellationToken);
            var replaced = last.EffectiveFrom == start ? last : null;
            if (replaced is not null)
            {
                replaced.IsCurrent = false;
                await unitOfWork.SaveChangesAsync(cancellationToken); // only one version may start on a day
            }

            var set = new ClassPeriodSet { DepartmentId = departmentId, VersionNo = last.VersionNo + 1, EffectiveFrom = start, SupersedesId = replaced?.Id, Reason = reason.Trim() };
            foreach (var (type, starts) in new[] { (ClassPeriodType.Theory, theory), (ClassPeriodType.Sessional, sessional) })
                foreach (var (time, index) in starts.Order().Select((time, index) => (time, index)))
                    set.Periods.Add(new ClassPeriod
                    {
                        ClassPeriodSet = set, PeriodType = type, PeriodNo = (byte)(index + 1), StartTime = time, EndTime = time.AddMinutes(ClassPeriodRule.MinutesOf(type))
                    });
            await sets.AddAsync(set, cancellationToken);
        }, cancellationToken);
        return start;
    }

    /// <summary>The version of a department in force on a day.</summary>
    public static ClassPeriodSet? InForce(IEnumerable<ClassPeriodSet> versions, DateOnly day) => versions.Where(v => v.IsCurrent && v.EffectiveFrom <= day).MaxBy(v => v.EffectiveFrom);

    /// <summary>ACA2: the routine of the coming semester keeps the periods that it names, so those classes are taken out first.</summary>
    private async Task RequireUnusedAsync(int departmentId, DateOnly start, CancellationToken cancellationToken)
    {
        var (year, semesterNo) = (start.Year, start.Month == 1 ? 1 : 2);
        var used = await slots.Query().Where(s => s.CancelledAt == null && s.FirstPeriod.ClassPeriodSet.DepartmentId == departmentId
                && (s.ClassRoutine.AcademicTerm.CalendarYear > year || (s.ClassRoutine.AcademicTerm.CalendarYear == year && s.ClassRoutine.AcademicTerm.SemesterNo >= semesterNo)))
            .OrderBy(s => s.ClassRoutine.Section.Batch.AdmissionYear).ThenBy(s => s.ClassRoutine.Section.Name)
            .Select(s => new { s.Offering.CurriculumCourse.Course.Code, s.ClassRoutine.Section.Batch.AdmissionYear, s.ClassRoutine.Section.Name, s.DayOfWeek }).ToListAsync(cancellationToken);
        if (used.Count > 0)
            throw new BusinessRuleException(RoutineRule.RuleId, string.Create(CultureInfo.InvariantCulture, $"The routine of the semester from {DateText.Show(start)} uses the present periods in {used.Count} {(used.Count == 1 ? "class" : "classes")}: ")
                + string.Join("; ", used.Take(10).Select(u => string.Create(CultureInfo.InvariantCulture, $"{u.Code}, batch {u.AdmissionYear}, section {u.Name}, {u.DayOfWeek}")))
                + (used.Count > 10 ? " and more" : "") + ". Take them out of the routine first, then change the periods.");
    }

    private static List<TimeOnly> Starts(ClassPeriodSet set, ClassPeriodType type) => [.. set.Periods.Where(p => p.PeriodType == type).Select(p => p.StartTime).Order()];
}
