using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Finance;
using UA.Entities.Students;
using UA.Entities.Students.Enums;
using UA.Facade.DTO.Academics;
using UA.Facade.Implementation.Finance;
using UA.Facade.Interface.Academics;
using UA.Facade.Rules.Academics;
using UA.Facade.Rules.Common;
using UA.Facade.Rules.Finance;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Academics;

internal sealed class MyRegistrationService(
    IRepository<Student> students, IRepository<Registration> registrations, IRepository<LedgerAccount> accounts, RegistrationBook book, LedgerBook ledger, ICurrentUser currentUser,
    IClock clock, IUnitOfWork unitOfWork) : IMyRegistrationService
{
    public async Task<MyRegistrationDto?> GetAsync(CancellationToken cancellationToken = default)
    {
        if (currentUser.UserId is not { } userId)
            return null;
        var student = await students.Query().AsNoTracking().Include(s => s.Section).ThenInclude(s => s.Batch).ThenInclude(b => b.Program)
            .SingleOrDefaultAsync(s => s.UserAccountId == userId, cancellationToken);
        if (student is null)
            return null;
        var (year, semesterNo) = (clock.Today.Year, clock.Today.Month <= 6 ? 1 : 2);
        if (await book.FindTermAsync(cancellationToken) is not { } term)
            return new MyRegistrationDto(year, semesterNo, null, null, null, student.Section.Name, RegistrationRule.NotOpened, null, false, null, [], [], [], null,
                "The calendar of this semester is not published yet. The registration follows then.");

        var (studentId, termId) = (student.StudentId, term.Term.Id);
        var registration = await registrations.Query().WithCourses().Where(r => r.StudentId == studentId && r.AcademicTermId == termId)
            .OrderBy(r => r.Status == RegistrationStatus.Cancelled ? 1 : 0).ThenByDescending(r => r.Id).FirstOrDefaultAsync(cancellationToken);
        var at = BatchRule.SemesterOf(student.Section.Batch.AdmissionYear, term.Start);
        var state = RegistrationRule.StateOf(registration?.Status, term.Phase == RegistrationPhase.Closed);
        if (registration is null)
            return new MyRegistrationDto(year, semesterNo, RegistrationService.ToDto(term.Window, term.Phase), at?.YearNo, at?.SemesterNo, student.Section.Name, state, null, false, null,
                [], [], [], null, WhyNone(student, term, at));

        var account = await LedgerBook.Whole(accounts.Query()).AsNoTrackingWithIdentityResolution().SingleAsync(a => a.StudentId == studentId, cancellationToken);
        var blocking = registration.Status == RegistrationStatus.Cancelled ? [] : book.FindBlocking(registration, account);
        var problem = RegistrationRule.FindSubmitProblem(registration.Status, term.Phase, Name(blocking));
        return new MyRegistrationDto(
            year, semesterNo, RegistrationService.ToDto(term.Window, term.Phase), at?.YearNo, at?.SemesterNo, registration.Section.Name, state, registration.SubmittedAt,
            registration.IsLate, registration.ConfirmedAt, RegistrationService.CoursesOf(registration, withEnded: false),
            [.. account.Dues.Where(d => d.Id == registration.SemesterFeeDueId || d.Id == registration.LateFineDueId).OrderBy(d => d.Id).Select(d => LedgerView.ToDto(d, clock.Today))],
            [.. blocking.Select(d => LedgerView.ToDto(d, clock.Today))],
            registration.Status == RegistrationStatus.Provisional && term.Phase == RegistrationPhase.Late ? await FineAsync(student.Section.Batch, term, cancellationToken) : null, problem);
    }

    public async Task<string> SubmitAsync(decimal? shownLateFine, CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? throw new AccessDeniedException("Only a signed-in student has a registration.");
        var studentId = await students.Query().Where(s => s.UserAccountId == userId).Select(s => s.StudentId).SingleOrDefaultAsync(cancellationToken)
            ?? throw new AccessDeniedException("Your account has no student record.");
        var state = "";
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var term = await book.FindTermAsync(cancellationToken) ?? throw Refuse("The calendar of this semester is not published yet. Come back later.");
            var account = await ledger.OpenAsync(studentId, cancellationToken);
            var registration = await book.FindCurrentAsync(studentId, term, cancellationToken)
                ?? throw Refuse("You have no registration in this semester. Ask the Registrar's office.");
            if (RegistrationRule.FindSubmitProblem(registration.Status, term.Phase, Name(book.FindBlocking(registration, account))) is { } problem)
                throw Refuse(problem);
            if (term.Phase == RegistrationPhase.Late && await FineAsync(account.Student!.Section.Batch, term, cancellationToken) != shownLateFine)
                throw Refuse("The registration is late now and costs a late fine. Open the page of the registration again: it shows the amount. Then submit once more.");
            await book.SubmitAsync(registration, account, term, cancellationToken);
            state = registration.Status.ToString();
        }, cancellationToken);
        return state;
    }

    private Task<decimal> FineAsync(Batch batch, RegistrationTerm term, CancellationToken cancellationToken) =>
        ledger.FindPriceAsync(batch, FeeTypeCodes.LateFine, term.Start, cancellationToken);

    private static string WhyNone(Student student, RegistrationTerm term, YearSemester? at) =>
        term.Phase == RegistrationPhase.Ahead ? $"The registration opens on {DateText.Show(term.Window.Open.Start)}."
        : student.Status != StudentStatus.Active ? "Only an Active student registers. Ask the Registrar's office about your status."
        : at is null ? "Your batch has finished its eight semesters. Retake courses are entered on the exam entry form."
        : term.Phase == RegistrationPhase.Closed ? "The registration of this semester is over. Ask the Registrar's office what to do."
        : "Your registration is being prepared. Come back in an hour, or ask the Registrar's office.";

    private static List<string> Name(IReadOnlyList<Due> dues) =>
        [.. dues.Select(d => $"{d.Description}, {LedgerView.Money(DueRule.ToPay(d))}, due on {DateText.Show(d.DueDate)}")];

    private static BusinessRuleException Refuse(string message) => new(RegistrationRule.RuleId, message);
}
