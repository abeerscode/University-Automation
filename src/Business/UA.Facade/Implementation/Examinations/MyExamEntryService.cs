using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Examinations;
using UA.Entities.Examinations.Enums;
using UA.Entities.Finance;
using UA.Entities.Finance.Enums;
using UA.Entities.Students;
using UA.Entities.Students.Enums;
using UA.Facade.DTO.Examinations;
using UA.Facade.Implementation.Finance;
using UA.Facade.Interface.Examinations;
using UA.Facade.Rules.Examinations;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Examinations;

/// <summary>FR-EXM-04. The dues of the student do not stop the form; they stop the admit card (BR-33). TODO FR-EXM-05: the admit card on the same page.</summary>
internal sealed class MyExamEntryService(
    IRepository<Student> students, IRepository<ExamEvent> events, IRepository<LedgerAccount> accounts, ExamEntryBook book, ExamRoutineBook routine, LedgerBook ledger, ICurrentUser currentUser,
    IClock clock, IUnitOfWork unitOfWork) : IMyExamEntryService
{
    public async Task<IReadOnlyList<MyExamEntryDto>> GetAsync(CancellationToken cancellationToken = default)
    {
        if (currentUser.UserId is not { } userId)
            return [];
        var student = await students.Query().AsNoTracking().Include(s => s.Section).ThenInclude(s => s.Batch).ThenInclude(b => b.Program)
            .SingleOrDefaultAsync(s => s.UserAccountId == userId, cancellationToken);
        if (student is null)
            return [];
        var studentId = student.StudentId;
        var mine = await book.Whole().AsNoTrackingWithIdentityResolution().Where(f => f.StudentId == studentId).ToListAsync(cancellationToken);
        var entered = mine.Select(f => f.ExamEventId).ToHashSet();
        var exams = (await book.FindExamsAsync(events.Query(), cancellationToken))
            .Where(e => entered.Contains(e.Exam.Id) || (clock.Today >= e.Start && clock.Today <= e.Window.Examination.End)).OrderByDescending(e => e.Window.Examination.Start).ToList();
        if (exams.Count == 0)
            return [];

        var account = await LedgerBook.Whole(accounts.Query()).AsNoTrackingWithIdentityResolution().SingleOrDefaultAsync(a => a.StudentId == studentId, cancellationToken);
        var sittings = await routine.FindPublishedAsync([.. exams.Select(e => e.Exam.Id)], cancellationToken);
        List<MyExamEntryDto> found = [];
        foreach (var exam in exams)
        {
            var form = mine.Where(f => f.ExamEventId == exam.Exam.Id).OrderBy(f => f.CancelledAt is null ? 0 : 1).ThenByDescending(f => f.Id).FirstOrDefault();
            if (await ToDtoAsync(student, exam, form, account, sittings, cancellationToken) is { } dto)
                found.Add(dto);
        }

        return found;
    }

    public async Task SubmitAsync(int examEventId, IReadOnlyCollection<int> chosen, decimal? shownLateFine, CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? throw new AccessDeniedException("Only a signed-in student has an exam entry form.");
        var studentId = await students.Query().Where(s => s.UserAccountId == userId).Select(s => s.StudentId).SingleOrDefaultAsync(cancellationToken)
            ?? throw new AccessDeniedException("Your account has no student record.");
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var exam = await book.FindExamAsync(examEventId, cancellationToken) ?? throw Refuse("This examination does not exist any more, or its calendar is not published. Open the page again.");
            var account = await ledger.OpenAsync(studentId, cancellationToken); // first, so that the status read here is the one that is saved with
            var student = account.Student!;
            var form = await book.FindCurrentAsync(studentId, examEventId, cancellationToken);
            var situation = await book.FindSituationAsync(student, exam, form, cancellationToken);
            if (FindProblem(student, exam, situation, form) is { } problem)
                throw Refuse(problem);

            var present = ChosenOf(form);
            var wanted = chosen.ToHashSet();
            if (form is not null && wanted.SetEquals(present))
                throw Refuse("The form is submitted with these courses already. Change the choice, or leave it as it is.");
            if (wanted.Count == 0 && situation.Regular.Count == 0)
                throw Refuse("No course is chosen. Choose the courses that you want to sit again.");
            if (wanted.Except(situation.Offers.Select(o => o.Course.Id)).Any())
                throw Refuse("One of the courses can no longer be chosen. Look at the list again, then submit once more.");
            var improved = situation.Offers.Where(o => o.Type == ExamEntryType.Improvement && wanted.Contains(o.Course.Id)).Sum(o => o.Credits);
            if (improved > 0 && AttemptRule.FindCreditProblem(situation.ImprovementCreditsUsed, improved, situation.ImprovementCreditLimit) is { } credits)
                throw new BusinessRuleException(AttemptRule.ImprovementRuleId, credits);

            var isLate = ExamEntryRule.CostsLateFine(exam.Phase, form is null, wanted.Except(present).Any(), form?.IsLate ?? false);
            if (isLate && await FineAsync(student.Section.Batch, exam, cancellationToken) != shownLateFine)
                throw Refuse("The exam entry form is late now and costs a late fine. Look at the amount below, then submit once more.");

            form ??= await book.CreateAsync(account, exam, situation, cancellationToken);
            foreach (var gone in present.Except(wanted))
                await book.RemoveAsync(form, account, gone, cancellationToken);
            foreach (var offer in situation.Offers.Where(o => wanted.Contains(o.Course.Id) && !present.Contains(o.Course.Id)))
                await book.AddAsync(form, account, exam, offer, cancellationToken);
            if (isLate)
                await book.ChargeLateFineAsync(form, account, exam, cancellationToken);
        }, cancellationToken);
    }

    /// <summary>Null for an examination that this student has nothing to do with.</summary>
    private async Task<MyExamEntryDto?> ToDtoAsync(Student student, EntryExam exam, ExamEntryForm? form, LedgerAccount? account,
        IReadOnlyDictionary<int, (DateOnly Date, ExamTimeDto Time)> sittings, CancellationToken cancellationToken)
    {
        var current = form is { CancelledAt: null } ? form : null;
        var situation = await book.FindSituationAsync(student, exam, current, cancellationToken);
        if (form is null && exam.Exam.EventType == ExamEventType.Special && situation.Offers.Count == 0)
            return null;
        var problem = FindProblem(student, exam, situation, current);
        var present = ChosenOf(current);
        var batch = student.Section.Batch;
        List<EntryOfferDto> offers = [];
        if (problem is null)
            foreach (var offer in situation.Offers)
            {
                var failed = offer.Type != ExamEntryType.Improvement;
                offers.Add(new EntryOfferDto(offer.Course.Id, offer.Course.CurriculumCourse.Course.Code, offer.Course.CurriculumCourse.Title, offer.Credits, offer.Type.ToString(),
                    offer.Earlier[0].Letter!, failed ? situation.RetakeAttempts - offer.Earlier.Max(e => e.RetakesUsed) : null,
                    await ledger.FindPriceAsync(batch, ExamEntryBook.FeeTypeOf(offer.Type), exam.Start, cancellationToken), present.Contains(offer.Course.Id)));
            }

        var isLate = problem is null && ExamEntryRule.CostsLateFine(exam.Phase, current is null, addsCourses: offers.Exists(o => !o.IsChosen), current?.IsLate ?? false);
        List<int?> ids = form is null ? [] : [form.ExamFeeDueId, form.LateFineDueId, .. form.Courses.Where(l => l.RemovedAt is null).Select(l => l.CourseFeeDueId)];
        var courses = current is not null ? current.Courses.Where(l => l.RemovedAt is null).DistinctBy(l => l.ExamCourseId).Select(l => (Course: l.ExamCourse, l.EntryType))
            : problem is null ? situation.Regular.Select(r => (r.Course, EntryType: ExamEntryType.Regular)) : [];
        return new MyExamEntryDto(
            exam.Exam.Id, exam.Exam.Name, exam.Term.CalendarYear, exam.Term.SemesterNo, exam.Phase.ToString(), exam.Window.Open.Start, exam.Window.Open.End, exam.Window.Late?.Start, exam.Window.Late?.End,
            exam.Window.FeeDue, exam.Window.Examination.Start, exam.Window.Examination.End, form?.SubmittedAt, form?.IsLate ?? false, form?.CancellationReason,
            [
                .. courses.OrderBy(c => c.EntryType).ThenBy(c => c.Course.CurriculumCourse.Course.Code, StringComparer.Ordinal).Select(c =>
                {
                    var (course, at) = (c.Course.CurriculumCourse, sittings.TryGetValue(c.Course.Id, out var found) ? found : ((DateOnly Date, ExamTimeDto Time)?)null);
                    return new EntryCourseDto(course.Course.Code, course.Title, course.CourseType.ToString(), course.Credits, c.EntryType.ToString(), at?.Date, at?.Time);
                })
            ],
            offers, [.. (account?.Dues ?? []).Where(d => ids.Contains(d.Id) && d.Status != DueStatus.Cancelled).OrderBy(d => d.Id).Select(d => LedgerView.ToDto(d, clock.Today))],
            problem is null && current is null && situation.Regular.Count > 0
                ? await ledger.FindAmountAsync(batch, FeeTypeCodes.Examination, exam.Start, ExamEntryBook.CountByType(situation), cancellationToken) : null,
            isLate ? await FineAsync(batch, exam, cancellationToken) : null, problem);
    }

    private static string? FindProblem(Student student, EntryExam exam, EntrySituation situation, ExamEntryForm? form) => ExamEntryRule.FindProblem(
        exam.Phase, student.Status == StudentStatus.Active, situation.Registration is not null, situation.IsBeyondYear4 || exam.Exam.EventType == ExamEventType.Special,
        form is not null || situation.Regular.Count + situation.Offers.Count > 0, form is null ? situation.NotSetUp : []);

    private static HashSet<int> ChosenOf(ExamEntryForm? form) =>
        [.. form?.Courses.Where(l => l.RemovedAt is null && l.EntryType != ExamEntryType.Regular).Select(l => l.ExamCourseId) ?? []];

    private Task<decimal> FineAsync(Batch batch, EntryExam exam, CancellationToken cancellationToken) => ledger.FindPriceAsync(batch, FeeTypeCodes.LateFine, exam.Start, cancellationToken);

    private static BusinessRuleException Refuse(string message) => new(ExamEntryRule.RuleId, message);
}
