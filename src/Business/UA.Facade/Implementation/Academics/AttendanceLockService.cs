using System.Globalization;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Facade.Implementation.Finance;
using UA.Facade.Interface.Academics;
using UA.Facade.Interface.Common;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Academics;

/// <summary>
/// FR-ACA-14, FR-ACA-15: on the day after the attendance lock every confirmed registration gets its standing, the marks of its courses and, where it is non-collegiate, the fine.
/// One section per transaction with one audit entry; a second run finds only what is missing (SR-07).
/// </summary>
internal sealed class AttendanceLockService(
    IRepository<Registration> registrations, IRepository<CalendarEvent> events, IRepository<Section> sections, IRepository<AttendanceStanding> standings, IRepository<BackgroundJob> jobs,
    AttendanceBook book, LedgerBook ledger, IAuditLogWriter auditLog, AuditContext auditContext, IClock clock, IUnitOfWork unitOfWork) : IAttendanceLockService
{
    public const string JobType = "Fix attendance standings";
    private const int MaxError = 2000;

    public async Task<int> RunAsync(CancellationToken cancellationToken = default)
    {
        var today = clock.Today;
        var waiting = await registrations.Query().Where(r => r.Status == RegistrationStatus.Confirmed && r.AcademicTerm.PublishedAt != null
                && events.Query().Any(e => e.AcademicTermId == r.AcademicTermId && e.EventType == CalendarEventType.AttendanceLock && e.EndDate < today)
                && !standings.Query().Any(s => s.RegistrationId == r.Id))
            .Select(r => new { r.AcademicTermId, r.SectionId }).Distinct().OrderBy(r => r.AcademicTermId).ThenBy(r => r.SectionId).ToListAsync(cancellationToken);
        if (waiting.Count == 0)
            return 0;

        var started = clock.Now;
        var (made, problems) = (0, new List<string>());
        foreach (var at in waiting)
        {
            var (ofSection, problem) = await FixAsync(at.AcademicTermId, at.SectionId, cancellationToken);
            made += ofSection;
            if (problem is not null)
                problems.Add(problem);
        }

        var text = problems.Count == 0 ? null : string.Join(" ", problems.Prepend("These sections have no standing yet; the next run tries again."));
        await jobs.AddAsync(new BackgroundJob
        {
            JobType = JobType, Status = problems.Count == 0 ? JobStatus.Completed : JobStatus.Failed, StartedAt = started, HeartbeatAt = clock.Now, FinishedAt = clock.Now, AttemptCount = 1,
            ProgressPercent = decimal.Round(100m * (waiting.Count - problems.Count) / waiting.Count, 2), ErrorMessage = text?.Length > MaxError ? text[..MaxError] : text
        }, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return made;
    }

    private async Task<(int Made, string? Problem)> FixAsync(int termId, int sectionId, CancellationToken cancellationToken)
    {
        var name = RoutineBook.NameOf(await sections.Query().AsNoTracking().Include(s => s.Batch).ThenInclude(b => b.Program).SingleAsync(s => s.Id == sectionId, cancellationToken));
        var made = 0;
        try
        {
            auditContext.SkipsNewRows = true; // the entry below stands for the rows of the section
            await unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                made = 0;
                var term = await book.FindTermAsync(termId, cancellationToken) ?? throw new ConcurrencyException();
                var found = (await book.ComputeAsync(term, registrations.Query().Where(r => r.SectionId == sectionId && r.Status == RegistrationStatus.Confirmed), cancellationToken))
                    .Where(s => !s.IsFixed).ToList();
                var counts = new SortedDictionary<AttendanceStandingType, int>();
                foreach (var student in found)
                {
                    var standing = new AttendanceStanding
                    {
                        RegistrationId = student.RegistrationId, AveragePercent = student.Average, Standing = student.Standing, CollegiateThreshold = student.Collegiate,
                        DisCollegiateThreshold = student.DisCollegiate, FixedAt = clock.Now
                    };
                    foreach (var course in student.Courses)
                        standing.Courses.Add(new CourseAttendance
                        {
                            RegistrationCourseId = course.LineId, ClassesCounted = (short)course.Tally.Counted, ClassesAttended = (short)course.Tally.Attended,
                            ClassesExcused = (short)course.Tally.Excused, AttendancePercent = course.Percent, Marks = course.Marks, AttendanceScaleId = course.ScaleId
                        });
                    if (student.Standing == AttendanceStandingType.NonCollegiate) // BR-11, FR-FIN-03
                        standing.FineDue = await ledger.ChargeAsync(await ledger.OpenAsync(student.StudentId, cancellationToken),
                            new Charge(FeeTypeCodes.NonCollegiateFine, termId, term.Start, $"Non-collegiate fine, {term.Name}"), null, cancellationToken);
                    await standings.AddAsync(standing, cancellationToken);
                    counts[student.Standing] = counts.GetValueOrDefault(student.Standing) + 1;
                    made++;
                }

                await book.TellAsync(term, [], found, cancellationToken);
                await auditLog.AddAsync(AuditAction.Created, ModuleCodes.Academics, "aca.AttendanceStanding", null, $"Fixed the attendance of {term.Name} for {name}: "
                    + string.Join(", ", counts.Select(c => string.Create(CultureInfo.InvariantCulture, $"{c.Value} {c.Key}"))), cancellationToken);
            }, cancellationToken);
            return (made, null);
        }
        catch (BusinessRuleException problem)
        {
            return (0, $"{name}: {problem.Message}");
        }
        catch (ConcurrencyException)
        {
            return (0, $"{name}: somebody changed a student at the same moment.");
        }
        finally
        {
            auditContext.SkipsNewRows = false;
        }
    }
}
