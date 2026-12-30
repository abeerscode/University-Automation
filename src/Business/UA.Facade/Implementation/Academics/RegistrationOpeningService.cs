using System.Globalization;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Entities.Students;
using UA.Entities.Students.Enums;
using UA.Facade.Interface.Academics;
using UA.Facade.Interface.Common;
using UA.Facade.Rules.Academics;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Academics;

/// <summary>
/// SR-07: one transaction and one audit entry per section, so that a section with a problem does not stop the others. SR-15: every run with something to do
/// has a row in sec.BackgroundJob, whether the Registrar asked for it or the hour did.
/// </summary>
internal sealed class RegistrationOpeningService(
    IRepository<Student> students, IRepository<Registration> registrations, IRepository<Section> sections, IRepository<BackgroundJob> jobs, RegistrationBook book,
    IAuditLogWriter auditLog, AuditContext auditContext, IClock clock, IUnitOfWork unitOfWork) : IRegistrationOpeningService
{
    public const string JobType = "Open registrations";
    private const int MaxError = 2000;

    /// <summary>The heartbeat comes after every section, and a section takes seconds.</summary>
    private static readonly TimeSpan DeadAfter = TimeSpan.FromMinutes(10);

    /// <summary>The key stops a second job while one waits or runs, also from another instance of the site.</summary>
    public static BackgroundJob NewJob(int? actingAppointmentId = null) =>
        new() { JobType = JobType, DeduplicationKey = JobType, Status = JobStatus.Queued, ActingAppointmentId = actingAppointmentId };

    public async Task<RegistrationOpeningResult?> RunAsync(bool isScheduled, CancellationToken cancellationToken = default)
    {
        await CloseCutOffAsync(cancellationToken);
        if (await jobs.Query().AnyAsync(j => j.JobType == JobType && j.Status == JobStatus.Running, cancellationToken))
            return null; // another instance of the site works on it
        var job = await jobs.Query().Where(j => j.JobType == JobType && j.Status == JobStatus.Queued).OrderBy(j => j.Id).FirstOrDefaultAsync(cancellationToken);
        if (job is null && !isScheduled)
            return null;
        var term = await book.FindTermAsync(cancellationToken);
        var missing = term is null || term.Phase is RegistrationPhase.Ahead or RegistrationPhase.Closed ? [] : await FindMissingAsync(term, cancellationToken);
        if (job is null)
        {
            if (missing.Count == 0)
                return null;
            job = NewJob();
            await jobs.AddAsync(job, cancellationToken);
        }

        (job.Status, job.StartedAt, job.HeartbeatAt, job.AttemptCount) = (JobStatus.Running, clock.Now, clock.Now, job.AttemptCount + 1);
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyException)
        {
            return null; // another instance took it
        }

        auditContext.RunAs(job.CreatedBy, job.ActingAppointmentId); // the rows belong to the person who asked for it
        var id = job.Id;
        var (made, problems) = (0, new List<string>());
        try
        {
            for (var i = 0; i < missing.Count; i++)
            {
                var (ofSection, problem) = await OpenSectionAsync(term!, missing[i], cancellationToken);
                made += ofSection;
                if (problem is not null)
                    problems.Add($"{missing[i].Name}: {problem}");
                await UpdateAsync(id, j => (j.ProgressPercent, j.HeartbeatAt) = (decimal.Round(100m * (i + 1) / missing.Count, 2), clock.Now), cancellationToken);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // What was opened stays. The next hour goes on; the cause is in the log of the site.
            await UpdateAsync(id, j => Finish(j, JobStatus.Failed, "The work stopped with an unexpected error. It is tried again every hour. Tell the System Administrator when it stays so."), CancellationToken.None);
            throw;
        }

        var text = problems.Count == 0 ? null : string.Join(" ", problems.Prepend("These sections got nothing."));
        if (text?.Length > MaxError)
            text = text[..MaxError];
        await UpdateAsync(id, j => Finish(j, made == 0 && text is not null ? JobStatus.Failed : JobStatus.Completed, text), cancellationToken);
        return new RegistrationOpeningResult(made, problems);
    }

    private async Task<(int Made, string? Problem)> OpenSectionAsync(RegistrationTerm term, Missing section, CancellationToken cancellationToken)
    {
        var made = 0;
        try
        {
            auditContext.SkipsNewRows = true; // the entry below stands for the rows of the section
            await unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                made = 0;
                foreach (var studentId in section.StudentIds)
                    if (await book.EnsureAsync(studentId, term, cancellationToken) is not null)
                        made++;
                if (made > 0)
                    await auditLog.AddAsync(AuditAction.Created, ModuleCodes.Academics, nameof(Registration), null, string.Create(CultureInfo.InvariantCulture,
                        $"Opened the registration of {term.Term.CalendarYear}, Semester {term.Term.SemesterNo} for {section.Name}: {made} {(made == 1 ? "student" : "students")}, each with the semester fee"),
                        cancellationToken);
            }, cancellationToken);
            return (made, null);
        }
        catch (BusinessRuleException problem)
        {
            return (0, problem.Message);
        }
        catch (ConcurrencyException)
        {
            return (0, "Somebody changed a student at the same moment. The next run opens it.");
        }
        finally
        {
            auditContext.SkipsNewRows = false;
        }
    }

    /// <summary>Reads the job again, because a section that failed forgets everything that was read.</summary>
    private async Task UpdateAsync(int id, Action<BackgroundJob> change, CancellationToken cancellationToken)
    {
        change(await jobs.Query().SingleAsync(j => j.Id == id, cancellationToken));
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private void Finish(BackgroundJob job, JobStatus status, string? problem)
    {
        (job.Status, job.FinishedAt, job.ErrorMessage) = (status, clock.Now, problem);
        if (status == JobStatus.Completed)
            job.ProgressPercent = 100;
    }

    private async Task CloseCutOffAsync(CancellationToken cancellationToken)
    {
        var limit = clock.Now - DeadAfter;
        var dead = await jobs.Query().Where(j => j.JobType == JobType && j.Status == JobStatus.Running && j.HeartbeatAt < limit).ToListAsync(cancellationToken);
        foreach (var job in dead)
            Finish(job, JobStatus.Failed, "The site stopped while this ran. Nothing needs to be done: the next run opens the rest.");
        if (dead.Count > 0)
            await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    /// <summary>The Active students of Year 1 to 4 without a registration, by section.</summary>
    private async Task<IReadOnlyList<Missing>> FindMissingAsync(RegistrationTerm term, CancellationToken cancellationToken)
    {
        var termId = term.Term.Id;
        var rows = await students.Query().Where(s => s.Status == StudentStatus.Active
                && !registrations.Query().Any(r => r.StudentId == s.StudentId && r.AcademicTermId == termId && r.Status != RegistrationStatus.Cancelled))
            .Select(s => new { s.StudentId, s.SectionId }).ToListAsync(cancellationToken);
        var ids = rows.Select(r => r.SectionId).Distinct().ToList();
        var known = await sections.Query().Where(s => ids.Contains(s.Id)).OrderBy(s => s.Batch.Program.Code).ThenBy(s => s.Batch.AdmissionYear).ThenBy(s => s.Name)
            .Select(s => new { s.Id, s.Batch.Program.Code, s.Batch.AdmissionYear, s.Name }).ToListAsync(cancellationToken);
        return [.. known.Where(s => BatchRule.SemesterOf(s.AdmissionYear, term.Start) is not null).Select(s => new Missing(
            string.Create(CultureInfo.InvariantCulture, $"{s.Code}, batch of {s.AdmissionYear}, section {s.Name}"),
            [.. rows.Where(r => r.SectionId == s.Id).Select(r => r.StudentId).Order(StringComparer.Ordinal)]))];
    }

    private sealed record Missing(string Name, IReadOnlyList<string> StudentIds);
}
