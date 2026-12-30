using System.Globalization;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Examinations;
using UA.Facade.DTO.Examinations;
using UA.Facade.Implementation.Common;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Examinations;
using UA.Facade.Rules.Common;
using UA.Facade.Rules.Examinations;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Examinations;

/// <summary>
/// FR-EXM-06, BR-29. Every change writes the examination, whose RowVersion finds a second person (SR-12). A draft belongs to the examination office; what is
/// published changes only through the Controller, and the people concerned are told.
/// TODO FR-EXM-07: the clashes of single students and the make-up days.
/// </summary>
internal sealed class ExamRoutineService(
    IRepository<ExamEvent> events, ExamRoutineBook book, IAccessService access, IClock clock, IUnitOfWork unitOfWork) : IExamRoutineService
{
    public async Task<ExamRoutineDto> GetAsync(int examEventId, CancellationToken cancellationToken = default)
    {
        var scope = await access.RequireAsync(Permissions.ExamScheduleView, cancellationToken);
        var exam = await events.Query().AsNoTracking().SingleOrDefaultAsync(e => e.Id == examEventId, cancellationToken) ?? throw NotFound();
        var prepares = (await access.FindScopeAsync(Permissions.ExamScheduleManage, cancellationToken)).IsUniversityWide;
        var publishes = (await access.FindScopeAsync(Permissions.ExamSchedulePublish, cancellationToken)).IsUniversityWide;
        var at = await book.LoadAsync(exam, cancellationToken);
        var closed = FindClosedProblem(exam, at);
        var isHidden = exam.RoutinePublishedAt is null && !prepares;
        var mayChange = closed is null && prepares && (exam.RoutinePublishedAt is null || publishes);
        List<RoutinePaperDto> papers = isHidden ? [] :
        [
            .. at.Papers.Where(p => p.DepartmentIds.Any(d => scope.Covers(d)))
                .OrderBy(p => p.Place is null).ThenBy(p => p.Place?.Date).ThenBy(p => p.Place?.Time.Start).ThenBy(p => p.Plan.Code, StringComparer.Ordinal)
                .Select(p => new RoutinePaperDto(p.Plan.Id, p.Plan.Code, p.Course.CurriculumCourse.Title, p.Batches, p.Plan.Students.Count, p.Place?.Date, p.Place is { } place ? ToDto(place.Time) : null,
                    p.Place is { } own ? ExamRoutineRule.CountClashes(p.Plan, own.Date, own.Time, at.ById, at.Placed) : 0, FindPlaceProblem(exam, at, p), mayChange && !IsLocked(exam, p)))
        ];
        return new ExamRoutineDto(exam.Id, exam.Name, Convert.ToBase64String(exam.RowVersion), at.Period?.Start, at.Period?.End, at.Days, at.Rooms, at.Seats, exam.RoutinePublishedAt, papers,
            isHidden ? [] : [.. ExamRoutineRule.TimesOf(at.Placed).Select(ToDto)], isHidden, mayChange,
            closed is null && publishes && exam.RoutinePublishedAt is null && FindPublishProblem(exam, at) is null, prepares ? closed : null);
    }

    public async Task<PlanResultDto> PlanAsync(PlanRoutineRequest request, CancellationToken cancellationToken = default)
    {
        List<SittingTime> times = [.. request.Times.Select(t => new SittingTime(t.Start, t.End))];
        if (ExamRoutineRule.FindTimesProblem(times) is { } wrong)
            throw Refuse(wrong);
        PlanResultDto? result = null;
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var (exam, at) = await OpenAsync(request.ExamEventId, request.RowVersion, cancellationToken);
            if (exam.RoutinePublishedAt is not null && !request.KeepsPlaced)
                throw Refuse("The routine is published, so it is not made anew. Change single papers, or place the ones without a day.");
            // In a draft nobody has relied on, a day that has come already is planned again.
            var kept = at.Placed.Where(p => exam.RoutinePublishedAt is not null || (request.KeepsPlaced && p.Date > clock.Today)).Select(p => p with { IsFixed = true }).ToList();
            var plan = ExamRoutineRule.Plan([.. at.Papers.Select(p => p.Plan)], [.. at.Days.Where(d => d > clock.Today)], times, at.Seats, kept);
            List<PlannedPaper> placed = [.. plan.Papers.Where(p => !p.IsFixed)];
            if (placed.Count == 0)
                throw Refuse(plan.Unplaced.Count == 0 ? "Every paper has its day already. Change single papers in the list."
                    : $"No day has room for {string.Join(", ", plan.Unplaced.Select(p => p.Code))}. Add a sitting to the day, or enter more rooms with seat rows and columns.");
            // A paper without room loses its old place as well: it belongs to the plan that is gone.
            await PutAsync(exam, placed, [.. at.Papers.Where(p => kept.TrueForAll(k => k.PaperId != p.Plan.Id))], cancellationToken);
            result = new PlanResultDto(placed.Count, [.. plan.Unplaced.Select(p => p.Code)]);
        }, cancellationToken);
        return result!;
    }

    public Task MoveAsync(MovePaperRequest request, CancellationToken cancellationToken = default) => unitOfWork.ExecuteInTransactionAsync(async () =>
    {
        var time = new SittingTime(request.Time.Start, request.Time.End);
        if (ExamRoutineRule.FindTimesProblem([time]) is { } wrong)
            throw Refuse(wrong);
        var (exam, at) = await OpenAsync(request.ExamEventId, request.RowVersion, cancellationToken);
        var paper = FindPaper(exam, at, request.ExamCourseId);
        if (paper.Place is { } now && now.Date == request.Date && now.Time == time)
            throw Refuse("The paper is there already. Choose another day or time, or go back.");
        if ((FindDayProblem(at, request.Date) ?? ExamRoutineRule.FindProblem(paper.Plan, request.Date, time, at.ById, at.Placed, at.Seats)) is { } problem)
            throw Refuse(problem);
        await PutAsync(exam, [new PlannedPaper(paper.Plan.Id, request.Date, time)], [paper], cancellationToken);
    }, cancellationToken);

    public Task SwapAsync(int examEventId, int examCourseId, int otherId, string rowVersion, CancellationToken cancellationToken = default) => unitOfWork.ExecuteInTransactionAsync(async () =>
    {
        var (exam, at) = await OpenAsync(examEventId, rowVersion, cancellationToken);
        var (one, other) = (FindPaper(exam, at, examCourseId), FindPaper(exam, at, otherId));
        if (one == other || one.Place is not { } first || other.Place is not { } second)
            throw Refuse("Two papers that have a day can change places. Choose another paper.");
        if (first.Date == second.Date && first.Time == second.Time)
            throw Refuse("The two papers are at the same time, so nothing would change. Choose another paper.");
        List<PlannedPaper> places = [second with { PaperId = one.Plan.Id }, first with { PaperId = other.Plan.Id }];
        List<PlannedPaper> after = [.. at.Placed.Where(p => p.PaperId != one.Plan.Id && p.PaperId != other.Plan.Id), .. places];
        foreach (var place in places)
            if ((FindDayProblem(at, place.Date) ?? ExamRoutineRule.FindProblem(at.ById[place.PaperId], place.Date, place.Time, at.ById, after, at.Seats)) is { } problem)
                throw Refuse($"{at.ById[place.PaperId].Code}: {problem}");
        await PutAsync(exam, places, [one, other], cancellationToken);
    }, cancellationToken);

    public Task PublishAsync(int examEventId, string rowVersion, CancellationToken cancellationToken = default) => unitOfWork.ExecuteInTransactionAsync(async () =>
    {
        await access.RequireForAsync(Permissions.ExamSchedulePublish, null, cancellationToken);
        var (exam, at) = await LoadAsync(examEventId, rowVersion, cancellationToken);
        if (exam.RoutinePublishedAt is not null)
            throw Refuse("This routine is published already. A change is shown at once.");
        if (FindPublishProblem(exam, at) is { } problem)
            throw Refuse(problem);
        exam.RoutinePublishedAt = clock.Now;
        await book.TellAsync(exam, at.Papers, NotificationEventCodes.ExamRoutinePublished, string.Create(CultureInfo.InvariantCulture, $"ExamRoutine:{exam.Id}"), cancellationToken);
    }, cancellationToken);

    /// <summary>The examination for a change of its papers, after every check of who may change them now.</summary>
    private async Task<(ExamEvent Exam, RoutineSituation At)> OpenAsync(int examEventId, string rowVersion, CancellationToken cancellationToken)
    {
        await access.RequireForAsync(Permissions.ExamScheduleManage, null, cancellationToken);
        var (exam, at) = await LoadAsync(examEventId, rowVersion, cancellationToken);
        if (exam.RoutinePublishedAt is not null)
            await access.RequireForAsync(Permissions.ExamSchedulePublish, null, cancellationToken); // students see each change at once
        return (exam, at);
    }

    private async Task<(ExamEvent Exam, RoutineSituation At)> LoadAsync(int examEventId, string rowVersion, CancellationToken cancellationToken)
    {
        var exam = await events.Query().SingleOrDefaultAsync(e => e.Id == examEventId, cancellationToken) ?? throw NotFound();
        if (Convert.ToBase64String(exam.RowVersion) != rowVersion)
            throw new ConcurrencyException();
        events.Update(exam); // before its papers are loaded, so that only this row counts as changed
        var at = await book.LoadAsync(exam, cancellationToken);
        return FindClosedProblem(exam, at) is { } closed ? throw Refuse(closed) : (exam, at);
    }

    /// <param name="papers">Those that leave their present place; the ones in <paramref name="places"/> are among them.</param>
    private async Task PutAsync(ExamEvent exam, List<PlannedPaper> places, List<RoutinePaper> papers, CancellationToken cancellationToken)
    {
        book.TakeOff(papers);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await book.PlaceAsync(exam, places, cancellationToken);
        if (exam.RoutinePublishedAt is not null)
            await book.TellAsync(exam, papers.FindAll(p => places.Exists(at => at.PaperId == p.Plan.Id)), NotificationEventCodes.ExamRoutineChanged, string.Create(CultureInfo.InvariantCulture, $"ExamRoutine:{exam.Id}:{clock.Now:yyyyMMddHHmmss}"), cancellationToken);
    }

    private RoutinePaper FindPaper(ExamEvent exam, RoutineSituation at, int examCourseId)
    {
        var paper = at.Papers.SingleOrDefault(p => p.Plan.Id == examCourseId) ?? throw new NotFoundException("This paper is not in the examination any more. Choose one from the routine.");
        return IsLocked(exam, paper) ? throw Refuse($"{paper.Plan.Code} is on {DateText.Show(paper.Place!.Date)}, so it cannot move any more.") : paper;
    }

    /// <summary>What the published routine says of today and the days before has happened.</summary>
    private bool IsLocked(ExamEvent exam, RoutinePaper paper) => exam.RoutinePublishedAt is not null && paper.Place?.Date <= clock.Today;

    /// <summary>Why nobody can change the routine, or null.</summary>
    private string? FindClosedProblem(ExamEvent exam, RoutineSituation at) =>
        exam.CancelledAt is not null ? "This examination is cancelled, so it has no routine."
        : at.Period is null ? "The academic calendar has no days for this examination. The Registrar enters the examination period first."
        : clock.Today >= at.Period.End ? "The examination period is over, so the routine stays as it is."
        : at.Papers.Count == 0 ? "No written paper is in this examination yet. The papers come with the examination committees of the batches."
        : at.Seats == 0 ? "No room has seat rows and columns yet, so nobody can sit. Enter them under Rooms first." : null;

    private string? FindDayProblem(RoutineSituation at, DateOnly day) =>
        day <= clock.Today ? "This day has come already. Choose a later day."
        : !at.Period!.Contains(day) ? $"The examination period is from {DateText.Show(at.Period.Start)} to {DateText.Show(at.Period.End)}. Choose a day in it."
        : !at.Days.Contains(day) ? $"{DateText.Show(day)} is a holiday. Choose another day." : null;

    /// <summary>Why a paper cannot stay where it is: the calendar, the class lists and the rooms change after the routine is made.</summary>
    private string? FindPlaceProblem(ExamEvent exam, RoutineSituation at, RoutinePaper paper) =>
        paper.Place is not { } place || IsLocked(exam, paper) ? null
        : place.Date <= clock.Today ? "This day has come already. Choose a later day."
        : at.Period?.Contains(place.Date) != true ? "This day is outside the examination period now. Choose another day."
        : !at.Days.Contains(place.Date) ? "This day is a holiday now. Choose another day."
        : ExamRoutineRule.FindProblem(paper.Plan, place.Date, place.Time, at.ById, at.Placed, at.Seats);

    private string? FindPublishProblem(ExamEvent exam, RoutineSituation at)
    {
        List<string> open = [.. at.Papers.Where(p => p.Place is null).Select(p => p.Plan.Code)];
        if (open.Count > 0)
            return $"{string.Join(", ", open)} {(open.Count == 1 ? "has" : "have")} no day yet. Give every paper its day first.";
        return at.Papers.Select(p => FindPlaceProblem(exam, at, p) is { } problem ? $"{p.Plan.Code}: {problem}" : null).FirstOrDefault(p => p is not null);
    }

    private static ExamTimeDto ToDto(SittingTime time) => new(time.Start, time.End);

    private static BusinessRuleException Refuse(string message) => new(ExamRoutineRule.RuleId, message);

    private static NotFoundException NotFound() => new("This examination does not exist. Choose one from the list.");
}
