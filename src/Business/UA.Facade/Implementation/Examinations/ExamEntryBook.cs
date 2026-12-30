using System.Globalization;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Examinations;
using UA.Entities.Examinations.Enums;
using UA.Entities.Finance;
using UA.Entities.Finance.Enums;
using UA.Entities.Students;
using UA.Entities.Students.Enums;
using UA.Facade.Implementation.Finance;
using UA.Facade.Interface.Common;
using UA.Facade.Rules.Academics;
using UA.Facade.Rules.Examinations;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Examinations;

/// <summary>An examination with the dates of its entry form.</summary>
internal sealed record EntryExam(ExamEvent Exam, EntryWindow Window, EntryPhase Phase)
{
    public AcademicTerm Term => Exam.AcademicTerm;

    public DateOnly Start => AcademicCalendarRule.Semester(Term.CalendarYear, Term.SemesterNo).Start;

    public string TermName => string.Create(CultureInfo.InvariantCulture, $"{Term.CalendarYear}, Semester {Term.SemesterNo}");
}

/// <summary>A course that a student may sit again, with every earlier result that the paper counts for (Q-68).</summary>
internal sealed record EntryOffer(ExamCourse Course, ExamEntryType Type, IReadOnlyList<CourseAttempts> Earlier)
{
    public decimal Credits => Earlier.Sum(e => e.Credits);
}

/// <summary>What a student can enter for in an examination.</summary>
/// <param name="Registration">The confirmed registration of the semester with its section and courses, or null.</param>
/// <param name="Regular">The registered courses that a committee examines.</param>
/// <param name="NotSetUp">The codes of the registered courses that no committee examines yet.</param>
/// <param name="IsBeyondYear4">The batch has finished its eight semesters.</param>
/// <param name="ImprovementCreditsUsed">Without the ones that are on this form.</param>
internal sealed record EntrySituation(
    Registration? Registration, IReadOnlyList<(RegistrationCourse Line, ExamCourse Course)> Regular, IReadOnlyList<string> NotSetUp, bool IsBeyondYear4, IReadOnlyList<EntryOffer> Offers,
    decimal ImprovementCreditsUsed, decimal ImprovementCreditLimit, int RetakeAttempts);

/// <summary>
/// The only place that writes exam entry forms, so that they agree with the registration, the status of the student and the ledger (FR-EXM-04, FR-STU-04,
/// FR-ACA-09, FR-FIN-14, BR-33). It never saves: the caller does. Every change of a form opens the ledger of the student, whose RowVersion finds two steps
/// at the same moment (SR-12).
/// </summary>
internal sealed class ExamEntryBook(
    IRepository<ExamEvent> events, IRepository<CalendarEvent> calendar, IRepository<ExamEntryForm> forms, IRepository<ExamEntryCourse> lines, IRepository<ExamCourse> courses,
    IRepository<CourseResult> results, IRepository<Registration> registrations, IRepository<CourseEquivalence> equivalences, IRepository<Offering> offerings, IConfigurationParameterService parameters,
    LedgerBook ledger, IClock clock)
{
    /// <summary>The examinations that are not cancelled, with their dates; those without dates in the calendar are left out.</summary>
    public async Task<IReadOnlyList<EntryExam>> FindExamsAsync(IQueryable<ExamEvent> which, CancellationToken cancellationToken)
    {
        var rows = await which.AsNoTracking().Include(e => e.AcademicTerm).Where(e => e.CancelledAt == null && e.AcademicTerm.PublishedAt != null).ToListAsync(cancellationToken);
        var termIds = rows.Select(e => e.AcademicTermId).Distinct().ToList();
        var dates = await calendar.Query().AsNoTracking().Where(d => termIds.Contains(d.AcademicTermId) && d.CancelledAt == null).ToListAsync(cancellationToken);
        List<EntryExam> found = [];
        foreach (var exam in rows)
        {
            var (form, days) = ExamEventRule.DatesOf(exam.EventType);
            if (Find(exam, form) is not { } open || Find(exam, days) is not { } period)
                continue;
            var isFinal = exam.EventType == ExamEventType.SemesterFinal;
            var window = new EntryWindow(open, isFinal ? Find(exam, CalendarEventType.LateExamEntryForm) : null, isFinal ? Find(exam, CalendarEventType.ExaminationFeeDue)?.End : null, period);
            found.Add(new EntryExam(exam, window, ExamEntryRule.PhaseOn(window, clock.Today)));
        }

        return found;

        DayRange? Find(ExamEvent exam, CalendarEventType type) =>
            dates.Where(d => d.AcademicTermId == exam.AcademicTermId && d.EventType == type).Select(d => new DayRange(d.StartDate, d.EndDate)).SingleOrDefault();
    }

    public async Task<EntryExam?> FindExamAsync(int examEventId, CancellationToken cancellationToken) =>
        (await FindExamsAsync(events.Query().Where(e => e.Id == examEventId), cancellationToken)).SingleOrDefault();

    /// <summary>The forms with everything on them.</summary>
    public IQueryable<ExamEntryForm> Whole() => forms.Query().AsSplitQuery()
        .Include(f => f.ExamFeeDue).Include(f => f.LateFineDue).Include(f => f.Courses).ThenInclude(c => c.CourseFeeDue)
        .Include(f => f.Courses).ThenInclude(c => c.ExamCourse).ThenInclude(c => c.CurriculumCourse).ThenInclude(c => c.Course);

    /// <param name="student">With section and batch.</param>
    /// <param name="form">The present form; its own entries do not use up an attempt a second time.</param>
    public async Task<EntrySituation> FindSituationAsync(Student student, EntryExam exam, ExamEntryForm? form, CancellationToken cancellationToken)
    {
        var (studentId, termId, eventId) = (student.StudentId, exam.Term.Id, exam.Exam.Id);
        var isFinal = exam.Exam.EventType == ExamEventType.SemesterFinal;
        var registration = !isFinal ? null : await registrations.Query().AsSplitQuery().Include(r => r.Section).ThenInclude(s => s.Batch)
            .Include(r => r.Courses).ThenInclude(c => c.Offering).ThenInclude(o => o.CurriculumCourse).ThenInclude(c => c.Course)
            .SingleOrDefaultAsync(r => r.StudentId == studentId && r.AcademicTermId == termId && r.Status == RegistrationStatus.Confirmed, cancellationToken);
        var examined = await courses.Query().Include(c => c.CurriculumCourse).ThenInclude(c => c.Course)
            .Where(c => c.ExamEventId == eventId && c.CancelledAt == null).ToListAsync(cancellationToken);
        var registered = registration?.Courses.Where(c => c.RemovedAt is null).OrderBy(c => c.Offering.CurriculumCourse.Course.Code, StringComparer.Ordinal).ToList() ?? [];
        List<(RegistrationCourse, ExamCourse)> regular = [];
        List<string> notSetUp = [];
        foreach (var line in registered)
            if (examined.Find(c => c.CurriculumCourseId == line.Offering.CurriculumCourseId && !c.IsSeparatePaper) is { } course)
                regular.Add((line, course));
            else
                notSetUp.Add(line.Offering.CurriculumCourse.Course.Code);

        var departmentId = student.Section.Batch.Program.DepartmentId;
        var limits = new AttemptLimits(
            await parameters.GetIntAsync(ParameterCodes.RetakeAttempts, departmentId, exam.Start, cancellationToken),
            await parameters.GetTextAsync(ParameterCodes.ImprovementGradeLimit, departmentId, exam.Start, cancellationToken),
            await parameters.GetDecimalAsync(ParameterCodes.ImprovementCreditLimit, departmentId, exam.Start, cancellationToken),
            await parameters.GetDecimalAsync(ParameterCodes.SpecialExamCreditLimit, departmentId, exam.Start, cancellationToken));
        var attempts = await FindAttemptsAsync(studentId, form?.Id, cancellationToken);
        var isBeyond = BatchRule.SemesterOf(student.Section.Batch.AdmissionYear, exam.Start) is null && exam.Start.Year > student.Section.Batch.AdmissionYear;
        return new EntrySituation(registration, regular, notSetUp, isBeyond,
            await FindOffersAsync(exam.Exam.EventType, examined, attempts, limits, [.. registered.Select(l => l.Offering.CurriculumCourseId)], cancellationToken),
            AttemptRule.ImprovementCreditsUsed(attempts), limits.ImprovementCredits, limits.RetakeAttempts);
    }

    /// <summary>The counted result of every course of the student. TODO FR-EXM-19: the page of the backlog reads the same.</summary>
    /// <param name="exceptFormId">A form whose entries are left out.</param>
    private async Task<IReadOnlyList<CourseAttempts>> FindAttemptsAsync(string studentId, int? exceptFormId, CancellationToken cancellationToken)
    {
        var versions = await results.Query().AsNoTracking().Where(r => r.StudentId == studentId && r.IsCurrent).ToListAsync(cancellationToken);
        if (versions.Count == 0)
            return [];
        var waiting = await lines.Query().AsNoTracking().Where(l => l.ExamEntryForm.StudentId == studentId && l.ExamEntryForm.CancelledAt == null && l.RemovedAt == null && l.EarlierResultId != null
                && l.ExamEntryFormId != exceptFormId && !results.Query().Any(r => r.ExamEntryCourseId == l.Id))
            .Select(l => new { l.EarlierResult!.CurriculumCourseId, l.EntryType }).ToListAsync(cancellationToken);
        List<CourseAttempts> found = [];
        foreach (var course in versions.Where(r => r.Status != CourseResultStatus.Cancelled).GroupBy(r => r.CurriculumCourseId))
        {
            var newest = course.MaxBy(r => r.AttemptNo)!;
            var counted = course.Where(r => !r.IsReplaced).MaxBy(r => r.AttemptNo) ?? newest;
            var open = waiting.FindAll(w => w.CurriculumCourseId == course.Key);
            found.Add(new CourseAttempts(counted.Id, course.Key, counted.Credits, counted.LetterGrade,
                [.. course.Where(r => r.EntryType != ExamEntryType.Regular).Select(r => r.EntryType), .. open.Select(w => w.EntryType)],
                open.Count > 0 || newest.Status is CourseResultStatus.Withheld or CourseResultStatus.Incomplete));
        }

        return found;
    }

    /// <summary>TODO FR-EXM-21: the separate paper of an old course without an equivalent. TODO FR-EXM-20: the courses of a special examination.</summary>
    private async Task<IReadOnlyList<EntryOffer>> FindOffersAsync(
        ExamEventType examination, List<ExamCourse> examined, IReadOnlyList<CourseAttempts> attempts, AttemptLimits limits, List<int> registered, CancellationToken cancellationToken)
    {
        List<(CourseAttempts Course, ExamEntryType Type)> allowed =
            [.. attempts.Select(a => (Course: a, Type: AttemptRule.FindOffer(a, attempts, examination, limits))).Where(a => a.Type is not null).Select(a => (a.Course, a.Type!.Value))];
        if (allowed.Count == 0)
            return [];

        // An approved table says which course of a newer curriculum takes the place of an old one (FR-ACA-04).
        var newer = (await equivalences.Query().Where(l => l.CurriculumEquivalence.Status == EquivalenceStatus.Approved && l.NewCurriculumCourseId != null)
            .Select(l => new { l.OldCurriculumCourseId, New = l.NewCurriculumCourseId!.Value }).ToListAsync(cancellationToken)).ToLookup(l => l.OldCurriculumCourseId, l => l.New);
        List<(ExamCourse Paper, CourseAttempts Course, ExamEntryType Type)> found = [];
        foreach (var (course, type) in allowed)
        {
            var same = WithNewer(course.CurriculumCourseId);
            if (registered.Exists(same.Contains))
                continue; // after a readmission the student takes the whole course again
            if (examined.Find(c => c.CurriculumCourseId == course.CurriculumCourseId) is { } own)
                found.Add((own, course, type));
            else if (examined.Find(c => same.Contains(c.CurriculumCourseId)) is { } paper)
                found.Add((paper, course, type));
        }

        return [.. found.GroupBy(f => f.Paper.Id).Select(g =>
        {
            // A paper that could both replace an F and improve a grade is a retake: the F has to go.
            var type = g.Any(f => f.Type != ExamEntryType.Improvement) ? g.First(f => f.Type != ExamEntryType.Improvement).Type : ExamEntryType.Improvement;
            return new EntryOffer(g.First().Paper, type, [.. g.Where(f => f.Type == type).Select(f => f.Course)]);
        }).OrderBy(o => o.Course.CurriculumCourse.Course.Code, StringComparer.Ordinal)];

        HashSet<int> WithNewer(int id)
        {
            HashSet<int> reached = [id];
            Queue<int> next = new([id]);
            while (next.TryDequeue(out var one))
                foreach (var follower in newer[one].Where(reached.Add))
                    next.Enqueue(follower);
            return reached;
        }
    }

    public Task<ExamEntryForm?> FindCurrentAsync(string studentId, int examEventId, CancellationToken cancellationToken) =>
        Whole().SingleOrDefaultAsync(f => f.StudentId == studentId && f.ExamEventId == examEventId && f.CancelledAt == null, cancellationToken);

    /// <summary>The number of courses of each type, for the examination fee.</summary>
    public static IReadOnlyDictionary<CourseType, int> CountByType(EntrySituation situation) =>
        situation.Regular.GroupBy(r => r.Course.CurriculumCourse.CourseType).ToDictionary(g => g.Key, g => g.Count());

    public static string FeeTypeOf(ExamEntryType type) => type switch
    {
        ExamEntryType.Retake => FeeTypeCodes.Retake,
        ExamEntryType.Improvement => FeeTypeCodes.Improvement,
        _ => FeeTypeCodes.SpecialExamination
    };

    /// <summary>The form with its regular courses and the examination fee (FR-FIN-03). The caller adds the other courses.</summary>
    public async Task<ExamEntryForm> CreateAsync(LedgerAccount account, EntryExam exam, EntrySituation situation, CancellationToken cancellationToken)
    {
        var form = new ExamEntryForm { ExamEventId = exam.Exam.Id, StudentId = account.StudentId!, Student = account.Student!, SubmittedAt = clock.Now };
        await forms.AddAsync(form, cancellationToken);
        foreach (var (line, course) in situation.Regular)
            AddRegular(form, line, course, situation.Registration!.SectionId);
        if (situation.Regular.Count > 0)
            await ChargeExaminationAsync(form, account, exam, cancellationToken);
        return form;
    }

    /// <summary>Puts a course to sit again on the form, with its fee.</summary>
    public async Task AddAsync(ExamEntryForm form, LedgerAccount account, EntryExam exam, EntryOffer offer, CancellationToken cancellationToken)
    {
        var due = await ledger.ChargeAsync(account, CourseCharge(exam, offer.Course, offer.Type), null, cancellationToken);
        var sectionId = await ChooseSectionAsync(offer.Course, exam, cancellationToken);
        foreach (var earlier in offer.Earlier)
            form.Courses.Add(new ExamEntryCourse
            {
                ExamEntryForm = form, ExamEventId = form.ExamEventId, ExamCourseId = offer.Course.Id, ExamCourse = offer.Course, EntryType = offer.Type, EarlierResultId = earlier.ResultId,
                MarkingSectionId = sectionId, CourseFeeDue = due
            });
    }

    /// <summary>Takes a course to sit again off the form. An unpaid fee is gone, a paid one becomes a credit.</summary>
    public async Task RemoveAsync(ExamEntryForm form, LedgerAccount account, int examCourseId, CancellationToken cancellationToken)
    {
        foreach (var line in form.Courses.Where(l => l.RemovedAt is null && l.ExamCourseId == examCourseId && l.EntryType != ExamEntryType.Regular))
        {
            line.RemovedAt = clock.Now;
            if (line.CourseFeeDue is { } due)
                await ledger.CancelAsync(account, DueOf(account, due), "The student took the course off the exam entry form", cancellationToken);
        }
    }

    /// <summary>FR-FIN-14: once for a form, however often it is changed.</summary>
    public async Task ChargeLateFineAsync(ExamEntryForm form, LedgerAccount account, EntryExam exam, CancellationToken cancellationToken)
    {
        form.IsLate = true;
        form.LateFineDue = await ledger.ChargeAsync(account, new Charge(FeeTypeCodes.LateFine, exam.Term.Id, exam.Start, "Late fine, exam entry form"), null, cancellationToken);
    }

    /// <summary>
    /// FR-STU-04: the forms follow the status of the student while the examination has not begun. Who is not Active loses the form with its unpaid dues; who is Active
    /// again in the same semester gets it back. A form of an examination that has begun stays: what happens to its results is decided with them (BR-24, BR-35).
    /// </summary>
    /// <param name="registration">The registration as it is after the change; null when there is none.</param>
    public async Task FollowStatusAsync(Student student, LedgerAccount account, Registration? registration, string reason, CancellationToken cancellationToken)
    {
        var studentId = student.StudentId;
        var mine = await Whole().Where(f => f.StudentId == studentId).ToListAsync(cancellationToken);
        if (mine.Count == 0)
            return;
        var ids = mine.Select(f => f.ExamEventId).Distinct().ToList();
        foreach (var exam in (await FindExamsAsync(events.Query().Where(e => ids.Contains(e.Id)), cancellationToken)).Where(e => !HasBegun(e)))
        {
            var ofExam = mine.FindAll(f => f.ExamEventId == exam.Exam.Id);
            var current = ofExam.Find(f => f.CancelledAt is null);
            if (student.Status != StudentStatus.Active && current is not null)
            {
                (current.CancelledAt, current.CancellationReason) = (clock.Now, reason);
                foreach (var due in DuesOf(current).Where(d => d.Status == DueStatus.Open)) // FR-FIN-04: what is paid stays paid until the Accountant returns it
                    await ledger.CancelAsync(account, DueOf(account, due), reason, cancellationToken);
            }
            else if (student.Status == StudentStatus.Active && current is null && ofExam.MaxBy(f => f.Id) is { } last)
            {
                await RestoreAsync(last, account, exam, registration, cancellationToken);
            }
        }
    }

    /// <summary>The regular courses of the forms follow the registrations after a change of the section or of the offerings. A form of an examination that has begun stays (BR-42).</summary>
    /// <param name="all">With their courses. A new line has its offering.</param>
    public async Task FollowCoursesAsync(IReadOnlyCollection<Registration> all, CancellationToken cancellationToken)
    {
        var changed = all.Where(r => r.Status == RegistrationStatus.Confirmed).ToList(); // nobody else has a form with regular courses
        var students = changed.Select(r => r.StudentId).ToList();
        var termIds = changed.Select(r => r.AcademicTermId).Distinct().ToList();
        var found = await Whole().Include(f => f.ExamEvent).Where(f => students.Contains(f.StudentId) && f.CancelledAt == null && termIds.Contains(f.ExamEvent.AcademicTermId)
            && f.ExamEvent.EventType == ExamEventType.SemesterFinal).ToListAsync(cancellationToken);
        var eventIds = found.Select(f => f.ExamEventId).Distinct().ToList();
        var begun = (await FindExamsAsync(events.Query().Where(e => eventIds.Contains(e.Id)), cancellationToken)).Where(HasBegun).Select(e => e.Exam.Id).ToHashSet();
        found.RemoveAll(f => begun.Contains(f.ExamEventId));
        if (found.Count == 0)
            return;
        var offeringIds = changed.SelectMany(r => r.Courses).Where(c => c.RemovedAt is null).Select(c => c.OfferingId).Distinct().ToList();
        await offerings.Query().Where(o => offeringIds.Contains(o.Id)).ToListAsync(cancellationToken); // so that every course of a registration knows its offering
        foreach (var form in found)
        {
            var registration = changed.Single(r => r.StudentId == form.StudentId && r.AcademicTermId == form.ExamEvent.AcademicTermId);
            await AlignAsync(form, registration, cancellationToken);
        }
    }

    /// <summary>The same after the list of the examined courses changed. The new courses are saved already.</summary>
    public async Task FollowExaminedAsync(ExamEvent exam, int batchId, CancellationToken cancellationToken) => await FollowCoursesAsync(
        await registrations.Query().Include(r => r.Courses).Where(r => r.AcademicTermId == exam.AcademicTermId && r.Section.BatchId == batchId && r.Status == RegistrationStatus.Confirmed
            && forms.Query().Any(f => f.StudentId == r.StudentId && f.ExamEventId == exam.Id && f.CancelledAt == null)).ToListAsync(cancellationToken), cancellationToken);

    /// <summary>Students have entered for this offering in an examination that has begun: it is part of the academic history (BR-42).</summary>
    public async Task<bool> IsExaminedAsync(int offeringId, CancellationToken cancellationToken) => (await FindExamsAsync(
        events.Query().Where(e => lines.Query().Any(l => l.ExamEventId == e.Id && l.OfferingId == offeringId && l.RemovedAt == null && l.ExamEntryForm.CancelledAt == null)), cancellationToken)).Any(HasBegun);

    private bool HasBegun(EntryExam exam) => clock.Today >= exam.Window.Examination.Start;

    private static IEnumerable<Due> DuesOf(ExamEntryForm form) =>
        new[] { form.ExamFeeDue, form.LateFineDue }.Concat(form.Courses.Where(l => l.RemovedAt is null).Select(l => l.CourseFeeDue)).OfType<Due>().Distinct();

    /// <summary>The same due as the ledger holds it, with its waivers and payments.</summary>
    private static Due DueOf(LedgerAccount account, Due due) => account.Dues.Single(d => d.Id == due.Id);

    private async Task RestoreAsync(ExamEntryForm form, LedgerAccount account, EntryExam exam, Registration? registration, CancellationToken cancellationToken)
    {
        var hasRegular = form.Courses.Any(l => l.RemovedAt is null && l.EntryType == ExamEntryType.Regular);
        if (hasRegular && registration is not { Status: RegistrationStatus.Confirmed })
            return; // the student submits a new form when the window is still open
        (form.CancelledAt, form.CancellationReason) = (null, null); // the audit log keeps them
        if (hasRegular)
            await AlignAsync(form, registration!, cancellationToken);
        if (form.ExamFeeDue is { Status: DueStatus.Cancelled })
            await ChargeExaminationAsync(form, account, exam, cancellationToken);
        if (form.LateFineDue is { Status: DueStatus.Cancelled })
            await ChargeLateFineAsync(form, account, exam, cancellationToken);
        foreach (var paper in form.Courses.Where(l => l.RemovedAt is null && l.CourseFeeDue is { Status: DueStatus.Cancelled }).GroupBy(l => l.ExamCourseId).ToList())
        {
            var due = await ledger.ChargeAsync(account, CourseCharge(exam, paper.First().ExamCourse, paper.First().EntryType), null, cancellationToken);
            foreach (var line in paper)
                line.CourseFeeDue = due;
        }
    }

    private async Task AlignAsync(ExamEntryForm form, Registration registration, CancellationToken cancellationToken)
    {
        var active = registration.Courses.Where(c => c.RemovedAt is null).ToList();
        var ids = active.ConvertAll(c => c.Offering.CurriculumCourseId);
        var examined = await courses.Query().Include(c => c.CurriculumCourse).ThenInclude(c => c.Course)
            .Where(c => c.ExamEventId == form.ExamEventId && c.CancelledAt == null && !c.IsSeparatePaper && ids.Contains(c.CurriculumCourseId)).ToListAsync(cancellationToken);
        var regular = form.Courses.Where(l => l.EntryType == ExamEntryType.Regular && l.RemovedAt is null).ToList();
        foreach (var course in examined)
        {
            var line = active.Find(c => c.Offering.CurriculumCourseId == course.CurriculumCourseId)!;
            if (regular.Find(l => l.ExamCourseId == course.Id) is { } present)
                (present.OfferingId, present.Offering, present.MarkingSectionId) = (line.OfferingId, line.Offering, registration.SectionId);
            else
                AddRegular(form, line, course, registration.SectionId);
        }

        foreach (var gone in regular.Where(l => !examined.Exists(c => c.Id == l.ExamCourseId)))
            gone.RemovedAt = clock.Now;
    }

    private static void AddRegular(ExamEntryForm form, RegistrationCourse line, ExamCourse course, int sectionId) => form.Courses.Add(new ExamEntryCourse
    {
        ExamEntryForm = form, ExamEventId = form.ExamEventId, ExamCourseId = course.Id, ExamCourse = course, EntryType = ExamEntryType.Regular, OfferingId = line.OfferingId, Offering = line.Offering,
        MarkingSectionId = sectionId
    });

    private async Task ChargeExaminationAsync(ExamEntryForm form, LedgerAccount account, EntryExam exam, CancellationToken cancellationToken)
    {
        var at = BatchRule.SemesterOf(account.Student!.Section.Batch.AdmissionYear, exam.Start)!;
        var counts = form.Courses.Where(l => l.RemovedAt is null && l.EntryType == ExamEntryType.Regular).GroupBy(l => l.ExamCourse.CurriculumCourse.CourseType).ToDictionary(g => g.Key, g => g.Count());
        form.ExamFeeDue = await ledger.ChargeAsync(account, new Charge(FeeTypeCodes.Examination, exam.Term.Id, exam.Start,
            string.Create(CultureInfo.InvariantCulture, $"Examination fee, Year {at.YearNo}, Semester {at.SemesterNo}"), DueDate(exam), counts), null, cancellationToken);
    }

    private Charge CourseCharge(EntryExam exam, ExamCourse course, ExamEntryType type) => new(FeeTypeOf(type), exam.Term.Id, exam.Start,
        $"{(type switch { ExamEntryType.Retake => "Retake", ExamEntryType.Improvement => "Improvement", _ => "Special examination" })}, {course.CurriculumCourse.Course.Code} ({exam.TermName})", DueDate(exam));

    /// <summary>The fee date of the calendar; a form that is submitted or restored after it is paid on the same day.</summary>
    private DateOnly? DueDate(EntryExam exam) => exam.Window.FeeDue is not { } date ? null : date < clock.Today ? clock.Today : date;

    /// <summary>EXM1: the script of somebody who sits a course again goes to the section with the fewest of them, the first one at a tie.</summary>
    private async Task<int?> ChooseSectionAsync(ExamCourse course, EntryExam exam, CancellationToken cancellationToken)
    {
        var (termId, curriculumCourseId, courseId) = (exam.Term.Id, course.CurriculumCourseId, course.Id);
        var sections = await offerings.Query().Where(o => o.AcademicTermId == termId && o.CurriculumCourseId == curriculumCourseId && o.Status == OfferingStatus.Active)
            .OrderBy(o => o.Section.RollFrom).ThenBy(o => o.SectionId).Select(o => o.SectionId).ToListAsync(cancellationToken);
        var held = await lines.Query().Where(l => l.ExamCourseId == courseId && l.RemovedAt == null && l.EntryType != ExamEntryType.Regular && l.MarkingSectionId != null)
            .GroupBy(l => l.MarkingSectionId!.Value).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.Count, cancellationToken);
        return sections.Count == 0 ? null : sections.MinBy(id => held.GetValueOrDefault(id));
    }
}
