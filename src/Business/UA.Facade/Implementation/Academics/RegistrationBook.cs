using System.Globalization;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Finance;
using UA.Entities.Finance.Enums;
using UA.Entities.Students;
using UA.Entities.Students.Enums;
using UA.Facade.Implementation.Examinations;
using UA.Facade.Implementation.Finance;
using UA.Facade.Interface.Common;
using UA.Facade.Rules.Academics;
using UA.Facade.Rules.Common;
using UA.Facade.Rules.Finance;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Academics;

/// <summary>The semester that runs now, with its registration dates.</summary>
internal sealed record RegistrationTerm(AcademicTerm Term, RegistrationWindow Window, RegistrationPhase Phase)
{
    public DateOnly Start => AcademicCalendarRule.Semester(Term.CalendarYear, Term.SemesterNo).Start;
}

/// <summary>
/// The only place that writes registrations and their courses, so that they agree with the status and the section of the student, the offerings
/// and the ledger (FR-ACA-08, FR-STU-04, FR-FIN-04, SR-07, SR-11). It never saves: the caller does, in the step that causes the change. Every change
/// opens the ledger of the student, whose RowVersion finds two such steps at the same moment (SR-12).
/// </summary>
internal sealed class RegistrationBook(
    IRepository<Registration> registrations, IRepository<AcademicTerm> terms, IRepository<Offering> offerings, IRepository<Section> sections, IRepository<Waiver> waivers,
    LedgerBook ledger, ExamEntryBook examEntries, INotificationQueue notifications, IClock clock)
{
    /// <summary>Null when the present semester has no published calendar.</summary>
    public async Task<RegistrationTerm?> FindTermAsync(CancellationToken cancellationToken)
    {
        var (year, semesterNo) = (clock.Today.Year, clock.Today.Month <= 6 ? 1 : 2);
        var term = await terms.Query().AsNoTracking().Include(t => t.Events)
            .SingleOrDefaultAsync(t => t.CalendarYear == year && t.SemesterNo == semesterNo && t.PublishedAt != null, cancellationToken);
        return term is null || WindowOf(term) is not { } window ? null : new RegistrationTerm(term, window, RegistrationRule.PhaseOn(window, clock.Today));
    }

    /// <param name="term">With its dates.</param>
    public static RegistrationWindow? WindowOf(AcademicTerm term)
    {
        return Find(CalendarEventType.Registration) is { } open && Find(CalendarEventType.LateRegistration) is { } late
            && Find(CalendarEventType.LastRegistrationDay) is { } last && Find(CalendarEventType.SemesterFeeDue) is { } fee
            ? new RegistrationWindow(open, late, last.End, fee.End) : null;

        DayRange? Find(CalendarEventType type) => term.Events.Where(e => e.EventType == type && e.CancelledAt is null).Select(e => new DayRange(e.StartDate, e.EndDate)).SingleOrDefault();
    }

    /// <summary>The registration of a student with its courses and dues, for a change.</summary>
    public IQueryable<Registration> Whole() => registrations.Query().AsSplitQuery()
        .Include(r => r.Courses).ThenInclude(c => c.Offering).Include(r => r.SemesterFeeDue).Include(r => r.LateFineDue);

    /// <summary>
    /// Gives an Active student the registration of the running semester with its courses and its semester fee, when there is none, or brings the
    /// cancelled one back. A second run changes nothing. Does nothing before the first registration day, and for a batch after Year 4.
    /// </summary>
    /// <returns>Null when there is nothing to give.</returns>
    public async Task<Registration?> EnsureAsync(string studentId, RegistrationTerm term, CancellationToken cancellationToken)
    {
        var account = await ledger.OpenAsync(studentId, cancellationToken); // first, so that the status read here is the one that is saved with
        var student = account.Student!;
        if (student.Status != StudentStatus.Active || term.Phase == RegistrationPhase.Ahead)
            return null;
        var section = student.Section = await SectionAsync(student.SectionId, cancellationToken);
        if (BatchRule.SemesterOf(section.Batch.AdmissionYear, term.Start) is not { } at)
            return null;
        var rows = await Whole().Include(r => r.Section).Where(r => r.StudentId == studentId && r.AcademicTermId == term.Term.Id).ToListAsync(cancellationToken);
        if (rows.Exists(r => r.Status != RegistrationStatus.Cancelled))
            return null;

        // After a readmission into another batch the old row stays cancelled, and there is a new one.
        var old = rows.Where(r => r.Section.BatchId == section.BatchId).MaxBy(r => r.Id);
        if (term.Phase == RegistrationPhase.Closed && old is null)
            return null; // BR-09: nobody registers after the last registration day; an old one comes back as it was, with its dues
        var registration = old is null ? await NewAsync(student, section, term, cancellationToken) : Restore(old);
        var isByOffice = registration.Status == RegistrationStatus.Provisional
            && RegistrationRule.IsSubmittedByOffice(term.Window, term.Phase, old?.CancelledAt is { } on ? DateOnly.FromDateTime(on.DateTime) : null);
        if (old is not null)
            (old.CancelledAt, old.CancellationReason) = (null, null); // the audit log keeps them
        await PlaceAsync(registration, section, "The student moved to another section", cancellationToken);
        await ChargeSemesterFeeAsync(registration, account, term, at, cancellationToken);
        if (registration is { IsLate: true, LateFineDue.Status: DueStatus.Cancelled })
            await ChargeLateFineAsync(registration, account, term, cancellationToken);
        if (isByOffice)
            (registration.Status, registration.SubmittedAt) = (RegistrationStatus.Submitted, clock.Now);
        if (registration.Status == RegistrationStatus.Provisional && old is null) // what the office submitted is only to be paid: the reminder of the due says until when
            await TellAsync(student, NotificationEventCodes.RegistrationOpened, term,
                new() { ["Deadline"] = DateText.Show(term.Phase == RegistrationPhase.Late ? term.Window.Late.End : term.Window.Open.End) }, cancellationToken);
        await ConfirmAsync(registration, account, term, cancellationToken);
        return registration;
    }

    /// <summary>
    /// FR-STU-04, SR-11: the registration and the exam entry form follow a new status. Who is not Active loses those of the running semester with
    /// their unpaid dues; who is Active again gets them back.
    /// </summary>
    public async Task FollowStatusAsync(Student student, string reason, CancellationToken cancellationToken)
    {
        if (await FindTermAsync(cancellationToken) is not { } term)
            return;
        reason = Fit(reason);
        if (student.Status == StudentStatus.Active)
        {
            var present = await EnsureAsync(student.StudentId, term, cancellationToken) ?? await FindCurrentAsync(student.StudentId, term, cancellationToken);
            await examEntries.FollowStatusAsync(student, await ledger.OpenAsync(student.StudentId, cancellationToken), present, reason, cancellationToken);
            return;
        }

        var account = await ledger.OpenAsync(student.StudentId, cancellationToken);
        await examEntries.FollowStatusAsync(student, account, null, reason, cancellationToken);
        if (await FindCurrentAsync(student.StudentId, term, cancellationToken) is not { } registration)
            return;
        (registration.Status, registration.CancelledAt, registration.CancellationReason) = (RegistrationStatus.Cancelled, clock.Now, reason);
        foreach (var due in OwnDues(registration).Where(d => d.Status == DueStatus.Open)) // FR-FIN-04: what is paid stays paid until the Accountant returns it
            await ledger.CancelAsync(account, due, reason, cancellationToken);
    }

    /// <summary>The registration moves with the student to another section of the batch.</summary>
    public async Task FollowSectionAsync(Student student, CancellationToken cancellationToken)
    {
        if (await FindTermAsync(cancellationToken) is not { } term)
            return;
        await ledger.OpenAsync(student.StudentId, cancellationToken);
        if (await FindCurrentAsync(student.StudentId, term, cancellationToken) is not { } registration)
            return;
        var section = await SectionAsync(student.SectionId, cancellationToken);
        await PlaceAsync(registration, section, $"The student moved to section {section.Name}", cancellationToken);
        registrations.Update(registration);
        await examEntries.FollowCoursesAsync([registration], cancellationToken);
    }

    /// <summary>Adds offerings that are new or active again to the registrations that were opened before (ACA2, "A changed offering").</summary>
    public async Task AddOfferingsAsync(int termId, IReadOnlyCollection<Offering> added, CancellationToken cancellationToken)
    {
        var bySection = added.ToLookup(o => o.SectionId);
        var sectionIds = bySection.Select(g => g.Key).ToList();
        var rows = await registrations.Query().Include(r => r.Courses)
            .Where(r => r.AcademicTermId == termId && sectionIds.Contains(r.SectionId) && r.Status != RegistrationStatus.Cancelled).ToListAsync(cancellationToken);
        foreach (var registration in rows)
        {
            foreach (var offering in bySection[registration.SectionId])
                Put(registration, offering);
            registrations.Update(registration);
        }

        await examEntries.FollowCoursesAsync(rows, cancellationToken);
    }

    /// <summary>Takes a cancelled offering out of the registrations (Q-39), as long as nobody was examined in it.</summary>
    public async Task EndOfferingAsync(Offering offering, string reason, CancellationToken cancellationToken)
    {
        if (await examEntries.IsExaminedAsync(offering.Id, cancellationToken))
            throw new BusinessRuleException("BR-42", "The examination of this course has begun, and students have entered for it. The offering is part of their history now, so it stays.");
        var rows = await registrations.Query().Include(r => r.Courses).Where(r => r.Courses.Any(c => c.OfferingId == offering.Id && c.RemovedAt == null)).ToListAsync(cancellationToken);
        reason = Fit(reason);
        foreach (var registration in rows)
        {
            End(registration.Courses.Single(c => c.OfferingId == offering.Id), reason);
            registrations.Update(registration);
        }

        await examEntries.FollowCoursesAsync(rows, cancellationToken);
    }

    /// <summary>The student submits. The late window adds the fine, once (FR-FIN-14).</summary>
    public async Task SubmitAsync(Registration registration, LedgerAccount account, RegistrationTerm term, CancellationToken cancellationToken)
    {
        (registration.Status, registration.SubmittedAt, registration.IsLate) = (RegistrationStatus.Submitted, clock.Now, term.Phase == RegistrationPhase.Late);
        if (registration.IsLate)
            await ChargeLateFineAsync(registration, account, term, cancellationToken);
        await ConfirmAsync(registration, account, term, cancellationToken);
    }

    /// <summary>Confirms the submitted registration of the student when the change of the ledger settled what it waited for (FR-ACA-08).</summary>
    public async Task FollowLedgerAsync(LedgerAccount account, CancellationToken cancellationToken)
    {
        if (account.StudentId is not { } studentId || await FindTermAsync(cancellationToken) is not { } term)
            return;
        if (await FindCurrentAsync(studentId, term, cancellationToken) is { Status: RegistrationStatus.Submitted } registration)
            await ConfirmAsync(registration, account, term, cancellationToken);
    }

    /// <summary>The dues that block the registration: overdue, and not of the registration itself (FR-FIN-10).</summary>
    public IReadOnlyList<Due> FindBlocking(Registration registration, LedgerAccount account)
    {
        List<int?> own = [registration.SemesterFeeDueId, registration.LateFineDueId, registration.SemesterFeeDue?.Id, registration.LateFineDue?.Id];
        return [.. account.Dues.Where(d => DueRule.IsOverdue(d.Status, d.DueDate, clock.Today) && !own.Contains(d.Id)).OrderBy(d => d.DueDate).ThenBy(d => d.Id)];
    }

    public static IEnumerable<Due> OwnDues(Registration registration)
    {
        if (registration.SemesterFeeDue is { } fee)
            yield return fee;
        if (registration.LateFineDue is { } fine)
            yield return fine;
    }

    /// <summary>For example "Year 2, Semester 1".</summary>
    public static string Name(YearSemester at) => string.Create(CultureInfo.InvariantCulture, $"Year {at.YearNo}, Semester {at.SemesterNo}");

    private async Task ConfirmAsync(Registration registration, LedgerAccount account, RegistrationTerm term, CancellationToken cancellationToken)
    {
        var isSettled = OwnDues(registration).All(d => d.Status == DueStatus.Settled);
        var isBlocked = FindBlocking(registration, account).Count > 0;
        if (RegistrationRule.MayConfirm(registration.Status, term.Phase, isSettled, isBlocked))
        {
            (registration.Status, registration.ConfirmedAt) = (RegistrationStatus.Confirmed, clock.Now);
            var at = BatchRule.SemesterOf(account.Student!.Section.Batch.AdmissionYear, term.Start)!;
            await TellAsync(account.Student, NotificationEventCodes.RegistrationConfirmed, term, new() { ["YearSemester"] = Name(at) }, cancellationToken);
        }
        else if (isBlocked && registration.Status != RegistrationStatus.Confirmed && term.Phase != RegistrationPhase.Closed)
        {
            await TellAsync(account.Student!, NotificationEventCodes.RegistrationBlocked, term, [], cancellationToken);
        }
    }

    /// <summary>Once per semester and kind; the key makes a repeated message impossible (NFR-INT-09).</summary>
    private Task<bool> TellAsync(Student student, string code, RegistrationTerm term, Dictionary<string, string> values, CancellationToken cancellationToken) =>
        notifications.EnqueueAsync(student.UserAccount, code, string.Create(CultureInfo.InvariantCulture, $"Registration:{term.Term.Id}"), values, cancellationToken: cancellationToken);

    public Task<Registration?> FindCurrentAsync(string studentId, RegistrationTerm term, CancellationToken cancellationToken) =>
        Whole().SingleOrDefaultAsync(r => r.StudentId == studentId && r.AcademicTermId == term.Term.Id && r.Status != RegistrationStatus.Cancelled, cancellationToken);

    private Task<Section> SectionAsync(int id, CancellationToken cancellationToken) =>
        sections.Query().Include(s => s.Batch).ThenInclude(b => b.Program).SingleAsync(s => s.Id == id, cancellationToken);

    private async Task<Registration> NewAsync(Student student, Section section, RegistrationTerm term, CancellationToken cancellationToken)
    {
        var registration = new Registration
        {
            StudentId = student.StudentId, Student = student, AcademicTermId = term.Term.Id, SectionId = section.Id, Section = section, Status = RegistrationStatus.Provisional
        };
        await registrations.AddAsync(registration, cancellationToken);
        return registration;
    }

    private static Registration Restore(Registration registration)
    {
        registration.Status = RegistrationRule.Restored(registration.SubmittedAt, registration.ConfirmedAt);
        return registration;
    }

    /// <summary>Gives the registration the active offerings of the section, and ends the courses of another one.</summary>
    private async Task PlaceAsync(Registration registration, Section section, string reason, CancellationToken cancellationToken)
    {
        (registration.SectionId, registration.Section) = (section.Id, section);
        var (termId, sectionId) = (registration.AcademicTermId, section.Id);
        var active = await offerings.Query().Where(o => o.AcademicTermId == termId && o.SectionId == sectionId && o.Status == OfferingStatus.Active).ToListAsync(cancellationToken);
        var ids = active.Select(o => o.Id).ToHashSet();
        foreach (var line in registration.Courses.Where(c => c.RemovedAt is null && !ids.Contains(c.OfferingId)))
            End(line, reason);
        foreach (var offering in active)
            Put(registration, offering);
    }

    /// <summary>One line per offering: an ended one is opened again, and the audit log keeps why it had ended.</summary>
    private static void Put(Registration registration, Offering offering)
    {
        if (offering.Id != 0 && registration.Courses.SingleOrDefault(c => c.OfferingId == offering.Id) is { } line)
            (line.RemovedAt, line.RemovalReason) = (null, null);
        else
            registration.Courses.Add(new RegistrationCourse
            {
                Registration = registration, AcademicTermId = registration.AcademicTermId, OfferingId = offering.Id, Offering = offering
            });
    }

    /// <summary>The length of the columns that keep a reason.</summary>
    private static string Fit(string reason) => reason.Length <= 500 ? reason : reason[..500];

    private void End(RegistrationCourse line, string reason) => (line.RemovedAt, line.RemovalReason) = (clock.Now, reason);

    /// <summary>
    /// FR-FIN-03: the semester fee, less a free-studentship that was recorded before. A due that was cancelled with the registration gets a new one
    /// with the same free-studentship, and money that is a credit since then pays it (FIN1).
    /// </summary>
    private async Task ChargeSemesterFeeAsync(Registration registration, LedgerAccount account, RegistrationTerm term, YearSemester at, CancellationToken cancellationToken)
    {
        var old = registration.SemesterFeeDue;
        if (old is not null && old.Status != DueStatus.Cancelled)
            return;
        var termId = term.Term.Id;
        var waiver = await waivers.Query().SingleOrDefaultAsync(w => w.LedgerAccountId == account.Id && w.AcademicTermId == termId && w.RevokedAt == null, cancellationToken);
        if (waiver is null && old?.Waivers.LastOrDefault(w => w.RevokedAt is not null && w.RevocationReason == old.CancellationReason) is { } ended)
        {
            waiver = new Waiver { LedgerAccount = account, LedgerAccountId = account.Id, AcademicTermId = termId, Share = ended.Share, ApprovalRecordId = ended.ApprovalRecordId };
            await waivers.AddAsync(waiver, cancellationToken);
        }

        var due = await ledger.ChargeAsync(account, new Charge(FeeTypeCodes.Semester, termId, term.Start, $"Semester fee, {Name(at)}", NotBeforeToday(term.Window.FeeDue)), waiver, cancellationToken);
        registration.SemesterFeeDue = due;
        if (due is null)
            registration.SemesterFeeDueId = null;
        else if (old is not null && due.Status == DueStatus.Open
            && account.Payments.FirstOrDefault(p => p.Allocations.Any(a => a.DueId == old.Id) && PaymentRule.Credit(p) >= DueRule.ToPay(due)) is { } paid)
            ledger.UseCredit(account, paid, due);
    }

    private async Task ChargeLateFineAsync(Registration registration, LedgerAccount account, RegistrationTerm term, CancellationToken cancellationToken) =>
        registration.LateFineDue = await ledger.ChargeAsync(account,
            new Charge(FeeTypeCodes.LateFine, term.Term.Id, term.Start, "Late fine, registration"), null, cancellationToken);

    private DateOnly NotBeforeToday(DateOnly date) => date < clock.Today ? clock.Today : date;
}
