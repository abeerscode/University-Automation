using System.Globalization;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Administration;
using UA.Entities.Examinations;
using UA.Entities.Examinations.Enums;
using UA.Entities.Students;
using UA.Entities.Students.Enums;
using UA.Facade.DTO.Common;
using UA.Facade.DTO.Examinations;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Interface.Examinations;
using UA.Facade.Rules.Academics;
using UA.Facade.Rules.Common;
using UA.Facade.Rules.Examinations;
using UA.Framework.Common;
using UA.Framework.Constants;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Examinations;

/// <summary>TODO FR-EXM-30, FR-EXM-05: the report with the status of the admit cards and its export.</summary>
internal sealed class ExamEntryService(IRepository<ExamEvent> events, IRepository<ExamEntryForm> forms, IRepository<Student> students, IRepository<Registration> registrations, IAccessService access,
    IClock clock) : IExamEntryService
{
    private const string Missing = "Missing";

    public async Task<ExamEntryPageDto> SearchAsync(ExamEntrySearchRequest request, CancellationToken cancellationToken = default)
    {
        var scope = await access.RequireAsync(Permissions.ExamEntryView, cancellationToken);
        var exams = await events.Query().AsNoTracking().Include(e => e.AcademicTerm).Where(e => e.CancelledAt == null)
            .OrderByDescending(e => e.AcademicTerm.CalendarYear).ThenByDescending(e => e.AcademicTerm.SemesterNo).ThenByDescending(e => e.Id).ToListAsync(cancellationToken);
        List<ExamChoiceDto> choices = [.. exams.Select(e => new ExamChoiceDto(e.Id, e.Name))];
        if ((exams.Find(e => e.Id == request.ExamEventId) ?? exams.Find(e => AcademicCalendarRule.Semester(e.AcademicTerm.CalendarYear, e.AcademicTerm.SemesterNo).Start <= clock.Today) ?? exams.FirstOrDefault()) is not { } exam)
            return new ExamEntryPageDto(choices, null, new Dictionary<string, int>(), new PagedResult<ExamEntryListItemDto>([], 1, ListPaging.PageSize, 0));

        var (eventId, termId, isFinal) = (exam.Id, exam.AcademicTermId, exam.EventType == ExamEventType.SemesterFinal);
        var (wide, own, departmentId, text) = (scope.IsUniversityWide, scope.DepartmentIds.ToList(), request.DepartmentId, request.Text?.Trim() ?? "");
        var submitted = await forms.Query().Where(f => f.ExamEventId == eventId
                && (wide || own.Contains(f.Student.Section.Batch.Program.DepartmentId)) && (departmentId == null || f.Student.Section.Batch.Program.DepartmentId == departmentId)
                && (text == "" || f.StudentId.Contains(text) || f.Student.NameEnglish.Contains(text)))
            .Select(f => new
            {
                f.Id, f.StudentId, f.Student.NameEnglish, f.Student.Section.Batch.Program.Code, f.Student.Section.Batch.AdmissionYear, f.Student.Section.Name, f.SubmittedAt, f.IsLate,
                IsCancelled = f.CancelledAt != null, Regular = f.Courses.Count(c => c.RemovedAt == null && c.EntryType == ExamEntryType.Regular),
                Other = f.Courses.Where(c => c.RemovedAt == null && c.EntryType != ExamEntryType.Regular).Select(c => c.ExamCourseId).Distinct().Count()
            }).ToListAsync(cancellationToken);
        // The registered students who have to submit the form of a semester-final examination (BR-33).
        var expected = !isFinal ? [] : await registrations.Query().Where(r => r.AcademicTermId == termId && r.Status == RegistrationStatus.Confirmed && r.Student.Status == StudentStatus.Active
                && !forms.Query().Any(f => f.ExamEventId == eventId && f.StudentId == r.StudentId && f.CancelledAt == null)
                && (wide || own.Contains(r.Section.Batch.Program.DepartmentId)) && (departmentId == null || r.Section.Batch.Program.DepartmentId == departmentId)
                && (text == "" || r.StudentId.Contains(text) || r.Student.NameEnglish.Contains(text)))
            .Select(r => new { r.StudentId, r.Student.NameEnglish, r.Section.Batch.Program.Code, r.Section.Batch.AdmissionYear, r.Section.Name }).ToListAsync(cancellationToken);

        var standing = submitted.Where(f => !f.IsCancelled).Select(f => f.StudentId).Concat(expected.Select(e => e.StudentId)).ToHashSet();
        List<ExamEntryListItemDto> all =
        [
            .. submitted.Where(f => !f.IsCancelled).Concat(submitted.Where(f => f.IsCancelled && !standing.Contains(f.StudentId)).GroupBy(f => f.StudentId).Select(g => g.MaxBy(f => f.Id)!))
                .Select(f => new ExamEntryListItemDto(f.StudentId, f.NameEnglish, f.Code, f.AdmissionYear, f.Name, f.IsCancelled ? "Cancelled" : f.IsLate ? "Late" : "Submitted", f.SubmittedAt, f.Regular, f.Other))
                .Concat(expected.Select(e => new ExamEntryListItemDto(e.StudentId, e.NameEnglish, e.Code, e.AdmissionYear, e.Name, Missing, null, 0, 0)))
                .OrderBy(r => r.StudentId, StringComparer.Ordinal)
        ];
        List<ExamEntryListItemDto> shown = string.IsNullOrWhiteSpace(request.State) ? all : [.. all.Where(r => r.State == request.State)];
        var page = ListPaging.PageFor(request.PageNumber, shown.Count);
        return new ExamEntryPageDto(choices, new ExamChoiceDto(exam.Id, exam.Name), all.GroupBy(r => r.State).ToDictionary(g => g.Key, g => g.Count()),
            new PagedResult<ExamEntryListItemDto>([.. shown.Skip((page - 1) * ListPaging.PageSize).Take(ListPaging.PageSize)], page, ListPaging.PageSize, shown.Count));
    }
}

/// <summary>Section 12.2: "exam entry form window open". The key of the message keeps a second run from repeating it (NFR-INT-09).</summary>
internal sealed class ExamEntryOpeningService(
    IRepository<ExamEvent> events, IRepository<Student> students, IRepository<Registration> registrations, IRepository<CourseResult> results, IRepository<Notification> sent, ExamEntryBook book,
    INotificationQueue notifications, IClock clock, IUnitOfWork unitOfWork) : IExamEntryOpeningService
{
    public async Task<int> TellAsync(CancellationToken cancellationToken = default)
    {
        var (told, tried) = (0, 0);
        foreach (var exam in (await book.FindExamsAsync(events.Query(), cancellationToken)).Where(e => e.Phase is EntryPhase.Open or EntryPhase.Late && e.Exam.EventType == ExamEventType.SemesterFinal))
        {
            // TODO FR-EXM-20: the students of the special examination.
            var key = string.Create(CultureInfo.InvariantCulture, $"ExamEntry:{exam.Exam.Id}");
            var termId = exam.Term.Id;
            var due = await students.Query().Include(s => s.UserAccount).Where(s => s.Status == StudentStatus.Active
                    && (registrations.Query().Any(r => r.StudentId == s.StudentId && r.AcademicTermId == termId && r.Status == RegistrationStatus.Confirmed)
                        || (s.Section.Batch.AdmissionYear + BatchYears <= exam.Term.CalendarYear && results.Query().Any(r => r.StudentId == s.StudentId && r.IsCurrent && !r.IsReplaced && r.LetterGrade == GradingScaleRule.Fail)))
                    && !sent.Query().Any(n => n.RecipientId == s.UserAccountId && n.EventKey == key)).OrderBy(s => s.StudentId).ToListAsync(cancellationToken);
            tried += due.Count;
            foreach (var student in due)
                if (await notifications.EnqueueAsync(student.UserAccount, NotificationEventCodes.EntryFormOpened, key,
                    new Dictionary<string, string> { ["Deadline"] = DateText.Show(exam.Phase == EntryPhase.Late ? exam.Window.Late!.End : exam.Window.Open.End) }, cancellationToken: cancellationToken))
                    told++;
        }

        if (tried > 0) // a student without an address still gets the message in the system
            await unitOfWork.SaveChangesAsync(cancellationToken);
        return told;
    }

    /// <summary>A batch studies eight semesters; afterwards only courses to sit again are left (BR-33).</summary>
    private const int BatchYears = 4;
}
