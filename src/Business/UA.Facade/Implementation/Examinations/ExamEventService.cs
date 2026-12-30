using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Examinations;
using UA.Entities.Examinations.Enums;
using UA.Facade.DTO.Common;
using UA.Facade.DTO.Examinations;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Examinations;
using UA.Facade.Rules.Academics;
using UA.Facade.Rules.Examinations;
using UA.Framework.Common;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Examinations;

/// <summary>FR-EXM-01. An examination stores no dates: they are those of the academic calendar (SR-05).</summary>
internal sealed class ExamEventService(
    IRepository<ExamEvent> events, IRepository<AcademicTerm> terms, IRepository<CalendarEvent> calendar, IRepository<Batch> batches, IRepository<ExamCommittee> committees,
    IRepository<ExamCourse> courses, IRepository<ExamEntryForm> forms, ExamCourseBook book, ExamRoutineBook routine, IAccessService access, IClock clock, IUnitOfWork unitOfWork) : IExamEventService
{
    public async Task<PagedResult<ExamEventListItemDto>> ListAsync(int pageNumber, CancellationToken cancellationToken = default)
    {
        await access.RequireAsync(Permissions.ExamScheduleView, cancellationToken);
        var query = events.Query().AsNoTracking();
        var total = await query.CountAsync(cancellationToken);
        var page = ListPaging.PageFor(pageNumber, total);
        var rows = await query.Include(e => e.AcademicTerm).OrderByDescending(e => e.AcademicTerm.CalendarYear).ThenByDescending(e => e.AcademicTerm.SemesterNo).ThenByDescending(e => e.Id)
            .Skip((page - 1) * ListPaging.PageSize).Take(ListPaging.PageSize).ToListAsync(cancellationToken);
        return new PagedResult<ExamEventListItemDto>(await ToListItemsAsync(rows, cancellationToken), page, ListPaging.PageSize, total);
    }

    public async Task<IReadOnlyList<ExamEventListItemDto>?> FindCurrentAsync(CancellationToken cancellationToken = default)
    {
        if (!(await access.FindScopeAsync(Permissions.ExamScheduleManage, cancellationToken)).IsUniversityWide || !(await access.FindScopeAsync(Permissions.ExamScheduleView, cancellationToken)).IsUniversityWide)
            return null;
        var rows = await events.Query().AsNoTracking().Include(e => e.AcademicTerm).Where(e => e.CancelledAt == null).ToListAsync(cancellationToken);
        return [.. (await ToListItemsAsync(rows, cancellationToken)).Where(e => e.State != "Past").OrderBy(e => e.From is null).ThenBy(e => e.From).ThenBy(e => e.Id)];
    }

    private async Task<IReadOnlyList<ExamEventListItemDto>> ToListItemsAsync(List<ExamEvent> rows, CancellationToken cancellationToken)
    {
        var termIds = rows.Select(e => e.AcademicTermId).Distinct().ToList();
        var dates = await calendar.Query().AsNoTracking().Where(d => termIds.Contains(d.AcademicTermId) && d.CancelledAt == null).ToListAsync(cancellationToken);
        var formed = await committees.Query().Where(c => termIds.Contains(c.AcademicTermId)).Select(c => new { c.AcademicTermId, c.BatchId }).ToListAsync(cancellationToken);
        var all = await FindBatchesAsync(cancellationToken);
        return
        [
            .. rows.Select(e =>
            {
                var (form, days) = RangesOf(e, dates);
                var studying = all.Where(b => PositionOf(b, e.AcademicTerm) is { } at && IsConcerned(e.EventType, at)).Select(b => b.Id).ToHashSet();
                return new ExamEventListItemDto(e.Id, e.Name, e.EventType.ToString(), StateOf(e, days), form?.Start, form?.End, days?.Start, days?.End, studying.Count,
                    formed.Count(c => c.AcademicTermId == e.AcademicTermId && studying.Contains(c.BatchId)));
            })
        ];
    }

    public async Task<ExamEventDto> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        var scope = await access.RequireAsync(Permissions.ExamScheduleView, cancellationToken);
        var exam = await events.Query().AsNoTracking().Include(e => e.AcademicTerm).SingleOrDefaultAsync(e => e.Id == id, cancellationToken) ?? throw NotFound();
        var dates = await calendar.Query().AsNoTracking().Where(d => d.AcademicTermId == exam.AcademicTermId && d.CancelledAt == null).ToListAsync(cancellationToken);
        var formed = await committees.Query().AsNoTracking().Include(c => c.Members).Where(c => c.AcademicTermId == exam.AcademicTermId).ToListAsync(cancellationToken);
        var counts = await courses.Query().Where(c => c.ExamEventId == id && c.CancelledAt == null).GroupBy(c => c.ExamCommitteeId)
            .Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.Count, cancellationToken);
        var submitted = await forms.Query().CountAsync(f => f.ExamEventId == id && f.CancelledAt == null, cancellationToken);
        var (_, days) = RangesOf(exam, dates);
        CalendarEventType[] shown = exam.EventType == ExamEventType.SemesterFinal
            ? [CalendarEventType.ExamEntryForm, CalendarEventType.LateExamEntryForm, CalendarEventType.ExaminationFeeDue, CalendarEventType.ExaminationPeriod, CalendarEventType.MakeUpDays, CalendarEventType.ResultDue]
            : [CalendarEventType.SpecialExamEntryForm, CalendarEventType.SpecialExamination];
        return new ExamEventDto(
            exam.Id, Convert.ToBase64String(exam.RowVersion), exam.AcademicTermId, exam.AcademicTerm.CalendarYear, exam.AcademicTerm.SemesterNo, exam.Name, exam.EventType.ToString(), StateOf(exam, days),
            [.. shown.SelectMany(type => dates.Where(d => d.EventType == type)).Select(d => new ExamDateDto(d.EventType.ToString(), d.StartDate, d.EndDate))], submitted,
            exam.CancelledAt is null && submitted == 0 && (await access.FindScopeAsync(Permissions.ExamEventManage, cancellationToken)).IsUniversityWide, exam.CancelledAt, exam.CancellationReason,
            [
                .. (await FindBatchesAsync(cancellationToken)).Where(b => scope.Covers(b.Program.DepartmentId))
                    .Select(b => (Batch: b, At: PositionOf(b, exam.AcademicTerm))).Where(b => b.At is { } at && IsConcerned(exam.EventType, at))
                    .Select(b =>
                    {
                        var committee = formed.SingleOrDefault(c => c.BatchId == b.Batch.Id);
                        return new ExamBatchDto(b.Batch.Id, b.Batch.Program.Department.Code, b.Batch.Program.Code, b.Batch.AdmissionYear, b.At!.YearNo, b.At.SemesterNo, committee?.Id,
                            committee is not null && ExamCommitteeRule.IsComplete([.. committee.Members.Where(m => m.EndedAt is null).Select(m => m.MemberRole)]),
                            committee is null ? 0 : counts.GetValueOrDefault(committee.Id));
                    })
            ]);
    }

    public async Task<IReadOnlyList<ExamTermChoiceDto>> GetChoicesAsync(CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.ExamEventManage, null, cancellationToken);
        var published = await terms.Query().AsNoTracking().Where(t => t.PublishedAt != null).OrderByDescending(t => t.CalendarYear).ThenByDescending(t => t.SemesterNo).ToListAsync(cancellationToken);
        var present = await events.Query().Where(e => e.CancelledAt == null).Select(e => new { e.AcademicTermId, e.EventType }).ToListAsync(cancellationToken);
        return
        [
            .. published.Select(t => new ExamTermChoiceDto(t.Id, t.CalendarYear, t.SemesterNo,
                    [.. Enum.GetValues<ExamEventType>().Where(type => !present.Exists(e => e.AcademicTermId == t.Id && e.EventType == type)).Select(type => type.ToString())]))
                .Where(t => t.Types.Count > 0)
        ];
    }

    public async Task<int> CreateAsync(int termId, string type, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.ExamEventManage, null, cancellationToken);
        if (!Enum.TryParse<ExamEventType>(type, out var kind) || !Enum.IsDefined(kind))
            throw Refuse("This kind of examination does not exist. Choose one from the list.");
        var term = await terms.Query().AsNoTracking().SingleOrDefaultAsync(t => t.Id == termId, cancellationToken) ?? throw new NotFoundException("This semester does not exist. Choose one from the list.");
        var dates = await calendar.Query().Where(d => d.AcademicTermId == termId && d.CancelledAt == null).Select(d => d.EventType).ToListAsync(cancellationToken);
        var hasFinalSemester = (await FindBatchesAsync(cancellationToken)).Exists(b => PositionOf(b, term) is { } at && IsConcerned(ExamEventType.Special, at));
        if (ExamEventRule.FindCreateProblem(kind, term.PublishedAt is not null, dates, hasFinalSemester) is { } problem)
            throw Refuse(problem);
        var exam = new ExamEvent { AcademicTermId = termId, EventType = kind, Name = ExamEventRule.NameOf(kind, term.CalendarYear, term.SemesterNo) };
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            if (await events.Query().AnyAsync(e => e.AcademicTermId == termId && e.EventType == kind && e.CancelledAt == null, cancellationToken))
                throw Refuse($"{exam.Name} is there already. Open it from the list.");
            await events.AddAsync(exam, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken); // the courses need the ID of the examination
            await book.TakeOverAllAsync(exam, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }, cancellationToken);
        return exam.Id;
    }

    public async Task CancelAsync(int id, string rowVersion, string reason, CancellationToken cancellationToken = default)
    {
        await access.RequireForAsync(Permissions.ExamEventManage, null, cancellationToken);
        if (string.IsNullOrWhiteSpace(reason))
            throw Refuse("The reason is missing. Say why the examination is cancelled.");
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var exam = await events.Query().SingleOrDefaultAsync(e => e.Id == id, cancellationToken) ?? throw NotFound();
            if (Convert.ToBase64String(exam.RowVersion) != rowVersion)
                throw new ConcurrencyException();
            if (exam.CancelledAt is not null)
                throw Refuse("This examination is cancelled already.");
            if (await forms.Query().AnyAsync(f => f.ExamEventId == id && f.CancelledAt == null, cancellationToken))
                throw Refuse("Students have submitted entry forms for this examination, so it can no longer be cancelled. Change its dates in the academic calendar instead.");
            exam.CancelledAt = clock.Now;
            exam.CancellationReason = reason.Trim();
            foreach (var course in await courses.Query().Include(c => c.Duties).Include(c => c.Sittings).AsSplitQuery().Where(c => c.ExamEventId == id && c.CancelledAt == null).ToListAsync(cancellationToken))
            {
                book.Cancel(course, "The examination was cancelled.");
                await routine.DropAsync(exam, course, cancellationToken);
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
        }, cancellationToken);
    }

    private Task<List<Batch>> FindBatchesAsync(CancellationToken cancellationToken) =>
        batches.Query().AsNoTracking().Include(b => b.Program).ThenInclude(p => p.Department).OrderBy(b => b.Program.Department.Code).ThenBy(b => b.Program.Code)
            .ThenByDescending(b => b.AdmissionYear).ToListAsync(cancellationToken);

    private static YearSemester? PositionOf(Batch batch, AcademicTerm term) =>
        BatchRule.SemesterOf(batch.AdmissionYear, AcademicCalendarRule.Semester(term.CalendarYear, term.SemesterNo).Start);

    /// <summary>A special examination is only for the batch that finishes (BR-21).</summary>
    private static bool IsConcerned(ExamEventType type, YearSemester at) => type == ExamEventType.SemesterFinal || at is { YearNo: 4, SemesterNo: 2 };

    private static (DayRange? Form, DayRange? Days) RangesOf(ExamEvent exam, List<CalendarEvent> dates)
    {
        var (form, days) = ExamEventRule.DatesOf(exam.EventType);
        return (Find(form), Find(days));

        DayRange? Find(CalendarEventType type) =>
            dates.Where(d => d.AcademicTermId == exam.AcademicTermId && d.EventType == type).Select(d => new DayRange(d.StartDate, d.EndDate)).FirstOrDefault();
    }

    private string StateOf(ExamEvent exam, DayRange? days) =>
        exam.CancelledAt is not null ? "Cancelled" : days is null || clock.Today < days.Start ? "Upcoming" : clock.Today <= days.End ? "In progress" : "Past";

    private static BusinessRuleException Refuse(string message) => new(ExamEventRule.RuleId, message);

    private static NotFoundException NotFound() => new("This examination does not exist. Choose one from the list.");
}
