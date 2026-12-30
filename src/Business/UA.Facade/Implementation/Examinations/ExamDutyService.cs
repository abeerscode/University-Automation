using System.Globalization;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Administration;
using UA.Entities.Examinations;
using UA.Entities.Examinations.Enums;
using UA.Entities.Faculty;
using UA.Facade.DTO.Examinations;
using UA.Facade.Interface.Common;
using UA.Facade.Interface.Examinations;
using UA.Facade.Rules.Examinations;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Examinations;

/// <summary>
/// FR-EXM-03. A duty that goes to somebody else is ended and written anew (BR-42).
/// TODO FR-EXM-13, FR-EXM-16: a duty whose marks or checks are submitted no longer ends.
/// </summary>
internal sealed class ExamDutyService(
    IRepository<ExamDuty> duties, IRepository<ExamCommitteeMember> seats, IRepository<OfferingTeacher> offeringTeachers, IRepository<ExamCourse> courses, IRepository<CalendarEvent> calendar,
    IRepository<UserAccount> accounts, ExamCommitteeBook book, ExamCourseBook examinations, ExamRoutineBook routine, ExamEntryBook entries, ExamPeople people, INotificationQueue notifications, IClock clock, IUnitOfWork unitOfWork)
    : IExamDutyService
{
    public async Task<DutyFormDto> GetFormAsync(int committeeId, int? examCourseId, string type, CancellationToken cancellationToken = default)
    {
        var committee = await book.FindAsync(committeeId, cancellationToken);
        await book.RequireChairmanAsync(committee, cancellationToken);
        var kind = Parse(type);
        var shown = await book.ToDtoAsync(committee, cancellationToken);
        var everybody = await people.ListAsync(cancellationToken);
        var held = (await book.FindDutiesAsync(committeeId, cancellationToken)).Select(ExamCommitteeBook.ToHeld).ToList();
        if (kind == ExamDutyType.Tabulator)
            return new DutyFormDto(shown, null, type, [],
                [.. Sort(everybody.Where(p => p.Id.FacultyId is not null && !held.Exists(d => d.Person == p.Id && (d.Type == ExamDutyType.Tabulator || ExamDutyRule.Examines(d.Type)))))]);

        var course = shown.Courses.SingleOrDefault(c => c.ExamCourseId == examCourseId && c.DutyTypes.Contains(type))
            ?? throw new NotFoundException("This course does not have this duty. Open the committee again and choose from its list.");
        var row = await FindCourseAsync(committeeId, examCourseId!.Value, cancellationToken);
        var sections = (await book.FindSectionsAsync(committee, cancellationToken)).Where(s => s.CurriculumCourseId == row.CurriculumCourseId).ToList();
        var context = await ContextAsync(committee, row, null, null, held, isForm: true, cancellationToken);
        var free = everybody.Where(p => (kind != ExamDutyType.FirstExaminer || context.CourseTeachers.Contains(p.Id))
            && (kind != ExamDutyType.VivaExaminer || context.Members.Contains(p.Id)) && (kind != ExamDutyType.ThirdExaminer || !context.Members.Contains(p.Id))
            && !(ExamDutyRule.Examines(kind) && held.Exists(d => d.Type == ExamDutyType.Tabulator && d.Person == p.Id)));
        return new DutyFormDto(shown, course, type,
            kind is ExamDutyType.FirstExaminer or ExamDutyType.SecondExaminer && sections.Count > 1 ? [.. sections.Select(s => new ExamSectionDto(s.Id, s.Name))] : [], [.. Sort(free)]);

        IEnumerable<ExamPersonDto> Sort(IEnumerable<ExamPersonRow> found) => found.OrderBy(p => p.DepartmentId == committee.Batch.Program.DepartmentId ? 0 : 1).Select(p => p.ToDto());
    }

    public Task AssignAsync(AssignDutyRequest request, CancellationToken cancellationToken = default) => unitOfWork.ExecuteInTransactionAsync(async () =>
    {
        var committee = await FindForChangeAsync(request.CommitteeId, request.RowVersion, cancellationToken);
        var kind = Parse(request.Type);
        var course = kind == ExamDutyType.Tabulator ? null
            : await FindCourseAsync(committee.Id, request.ExamCourseId ?? throw Refuse("The course is missing. Open the committee again and choose from its list."), cancellationToken);
        var person = await people.RequireAsync(request.Person, cancellationToken);
        var held = (await book.FindDutiesAsync(committee.Id, cancellationToken)).Select(ExamCommitteeBook.ToHeld).ToList();
        var duty = new HeldDuty(kind, course?.Id, string.IsNullOrWhiteSpace(request.Part) ? null : request.Part, request.SectionId, person.Id);
        if (ExamDutyRule.FindProblem(duty, await ContextAsync(committee, course, duty.Part, duty.SectionId, held, isForm: false, cancellationToken)) is { } problem)
            throw new BusinessRuleException(problem.RuleId, problem.Message);
        await AddAsync(committee, [(duty, course)], cancellationToken);
    }, cancellationToken);

    public async Task<int> AssignCourseTeachersAsync(int committeeId, string rowVersion, CancellationToken cancellationToken = default)
    {
        var count = 0;
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var committee = await FindForChangeAsync(committeeId, rowVersion, cancellationToken);
            var held = (await book.FindDutiesAsync(committeeId, cancellationToken)).Select(ExamCommitteeBook.ToHeld).ToList();
            var available = (await people.ListAsync(cancellationToken)).Select(p => p.Id).ToHashSet();
            var sections = await book.FindSectionsAsync(committee, cancellationToken);
            List<(HeldDuty Duty, ExamCourse? Course)> found = [];
            foreach (var course in await courses.Query().AsNoTracking().Include(c => c.CurriculumCourse).ThenInclude(c => c.Course)
                .Where(c => c.ExamCommitteeId == committeeId && c.CancelledAt == null && c.CurriculumCourse.CourseType == CourseType.Theory).OrderBy(c => c.CurriculumCourse.Course.Code).ToListAsync(cancellationToken))
            {
                var teachers = await FindTeachersAsync(committee, course, cancellationToken);
                foreach (var duty in Propose(course, [.. sections.Where(s => s.CurriculumCourseId == course.CurriculumCourseId)], teachers))
                {
                    if (!available.Contains(duty.Person) || ExamDutyRule.FindProblem(duty, await ContextAsync(committee, course, duty.Part, duty.SectionId, held, isForm: false, cancellationToken)) is not null)
                        continue; // taken already, or somebody who cannot do it: the chairman assigns the rest one by one
                    held.Add(duty);
                    found.Add((duty, course));
                }
            }

            if (found.Count == 0)
                throw Refuse("Every course teacher who can set or examine has the duty already. Assign the rest one by one.");
            await AddAsync(committee, found, cancellationToken);
            count = found.Count;
        }, cancellationToken);
        return count;
    }

    public Task EndAsync(int committeeId, string rowVersion, int dutyId, string reason, CancellationToken cancellationToken = default) => unitOfWork.ExecuteInTransactionAsync(async () =>
    {
        await FindForChangeAsync(committeeId, rowVersion, cancellationToken);
        if (string.IsNullOrWhiteSpace(reason))
            throw Refuse("The reason is missing. Say why the duty ends.");
        var duty = await duties.Query().SingleOrDefaultAsync(d => d.Id == dutyId && d.ExamCommitteeId == committeeId && d.EndedAt == null, cancellationToken)
            ?? throw Refuse("This duty has ended already. Open the committee again.");
        (duty.EndedAt, duty.EndReason) = (clock.Now, reason.Trim());
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }, cancellationToken);

    public Task RefreshCoursesAsync(int committeeId, string rowVersion, CancellationToken cancellationToken = default) => unitOfWork.ExecuteInTransactionAsync(async () =>
    {
        var committee = await FindForChangeAsync(committeeId, rowVersion, cancellationToken);
        var exam = await examinations.FindFinalAsync(committee.AcademicTermId, cancellationToken)
            ?? throw Refuse("The Controller has not created the examination of this semester yet. The courses follow with it.");
        await examinations.RefreshAsync(committee.Id, committee.BatchId, exam, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await entries.FollowExaminedAsync(exam, committee.BatchId, cancellationToken); // the forms that were submitted before
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }, cancellationToken);

    public async Task<IReadOnlyList<MyExamDutyDto>> GetMineAsync(CancellationToken cancellationToken = default)
    {
        var myself = await people.FindMyselfAsync(cancellationToken);
        var (teacher, external) = (myself.Select(p => p.FacultyId).FirstOrDefault(id => id is not null), myself.Select(p => p.ExternalExaminerId).FirstOrDefault(id => id is not null));
        if (teacher is null && external is null)
            return [];
        var chairs = await seats.Query().AsNoTracking().Include(m => m.ExamCommittee).ThenInclude(c => c.AcademicTerm).Include(m => m.ExamCommittee).ThenInclude(c => c.Batch).ThenInclude(b => b.Program)
            .Where(m => m.EndedAt == null && ((teacher != null && m.FacultyId == teacher) || (external != null && m.ExternalExaminerId == external))).ToListAsync(cancellationToken);
        var work = await duties.Query().AsNoTracking().AsSplitQuery().Include(d => d.ExamCommittee).ThenInclude(c => c.AcademicTerm).Include(d => d.ExamCommittee).ThenInclude(c => c.Batch).ThenInclude(b => b.Program)
            .Include(d => d.Section).Include(d => d.ExamCourse).ThenInclude(c => c!.CurriculumCourse).ThenInclude(c => c.Course).Include(d => d.ExamCourse).ThenInclude(c => c!.ExamEvent)
            .Where(d => d.EndedAt == null && ((teacher != null && d.FacultyId == teacher) || (external != null && d.ExternalExaminerId == external))).ToListAsync(cancellationToken);
        var termIds = chairs.Select(c => c.ExamCommittee.AcademicTermId).Concat(work.Select(d => d.ExamCommittee.AcademicTermId)).Distinct().ToList();
        var days = (await calendar.Query().AsNoTracking().Where(e => termIds.Contains(e.AcademicTermId) && e.CancelledAt == null
            && (e.EventType == CalendarEventType.ExaminationPeriod || e.EventType == CalendarEventType.SpecialExamination)).ToListAsync(cancellationToken)).ToDictionary(e => (e.AcademicTermId, e.EventType));
        var papers = await routine.FindPublishedAsync([.. work.Select(d => d.ExamCourse?.ExamEventId).OfType<int>().Distinct()], cancellationToken);
        return
        [
            .. chairs.Select(m => Show(m.ExamCommittee, m.MemberRole == CommitteeRole.Chairman ? "CommitteeChairman" : "CommitteeMember", m.ExamCommitteeId, null, m.AppointedAt))
                .Concat(work.Select(d => Show(d.ExamCommittee, d.DutyType.ToString(), null, d, d.AssignedAt)))
                .OrderByDescending(d => d.CalendarYear).ThenByDescending(d => d.TermSemesterNo).ThenBy(d => d.CommitteeId is null).ThenBy(d => d.CourseCode).ThenBy(d => d.Type).ThenBy(d => d.Section)
        ];

        MyExamDutyDto Show(ExamCommittee committee, string type, int? committeeId, ExamDuty? duty, DateTimeOffset since)
        {
            var when = days.GetValueOrDefault((committee.AcademicTermId,
                duty?.ExamCourse?.ExamEvent.EventType == ExamEventType.Special ? CalendarEventType.SpecialExamination : CalendarEventType.ExaminationPeriod));
            return new MyExamDutyDto(type, committeeId, committee.Batch.Program.Code, committee.Batch.AdmissionYear, committee.AcademicTerm.CalendarYear, committee.AcademicTerm.SemesterNo,
                duty?.ExamCourse?.CurriculumCourse.Course.Code, duty?.ExamCourse?.CurriculumCourse.Title, duty?.PaperPart, duty?.Section?.Name, when?.StartDate, when?.EndDate, since,
                duty?.ExamCourseId is { } paperId && papers.TryGetValue(paperId, out var at) ? at.Date : null, duty?.ExamCourseId is { } id && papers.TryGetValue(id, out var time) ? time.Time : null);
        }
    }

    /// <summary>
    /// The teachers of the course as its setters and first examiners (EXM1): of each part, and of each section only where its teacher is another one than elsewhere.
    /// </summary>
    private static IEnumerable<HeldDuty> Propose(ExamCourse course, IReadOnlyList<CourseSection> sections, IReadOnlyList<CourseTeacher> teachers)
    {
        List<int> named = [];
        foreach (var part in course.HasTwoParts ? new[] { "A", "B" } : new string?[] { null })
        {
            // A teacher with the whole paper of a section also has both of its parts.
            var perSection = sections.Select(s => (Section: s, Teacher: teachers.Where(t => t.OfferingId == s.OfferingId && Marks(t, part))
                .Select(t => (int?)t.FacultyId).FirstOrDefault())).Where(s => s.Teacher is not null).ToList();
            var different = perSection.Select(s => s.Teacher!.Value).Distinct().ToList();
            // Two setters are two people, also when each sets one part.
            foreach (var setter in different.Where(id => !named.Contains(id)).Take(course.HasTwoParts ? 1 : ExamDutyRule.SettersPerCourse).ToList())
            {
                named.Add(setter);
                yield return new HeldDuty(ExamDutyType.QuestionSetter, course.Id, part, null, new ExamPerson(setter, null));
            }

            if (different.Count == 1 && perSection.Count == sections.Count)
                yield return new HeldDuty(ExamDutyType.FirstExaminer, course.Id, part, null, new ExamPerson(different[0], null));
            else
                foreach (var (section, teacher) in perSection)
                    yield return new HeldDuty(ExamDutyType.FirstExaminer, course.Id, part, section.Id, new ExamPerson(teacher, null));
        }
    }

    /// <summary>The only teacher of a section has the whole paper; who shares a section has the parts that the department gave, or none.</summary>
    private static bool Marks(CourseTeacher teacher, string? part) => teacher.IsOnlyOne || part is null || teacher.Parts.Contains(part);

    private async Task AddAsync(ExamCommittee committee, IReadOnlyList<(HeldDuty Duty, ExamCourse? Course)> found, CancellationToken cancellationToken)
    {
        List<(ExamDuty Row, ExamCourse? Course)> rows = [];
        foreach (var (duty, course) in found)
        {
            var row = new ExamDuty
            {
                ExamCommitteeId = committee.Id, ExamCourseId = course?.Id, DutyType = duty.Type, PaperPart = duty.Part, SectionId = duty.SectionId, FacultyId = duty.Person.FacultyId,
                ExternalExaminerId = duty.Person.ExternalExaminerId, AssignedAt = clock.Now
            };
            await duties.AddAsync(row, cancellationToken);
            rows.Add((row, course));
        }

        await unitOfWork.SaveChangesAsync(cancellationToken); // the messages need the IDs of the duties
        var everybody = (await people.ListAsync(cancellationToken)).ToDictionary(p => p.Id, p => p.Account.Id);
        var ids = everybody.Values.ToList();
        var owners = await accounts.Query().Where(a => ids.Contains(a.Id)).ToDictionaryAsync(a => a.Id, cancellationToken);
        var batch = string.Create(CultureInfo.InvariantCulture, $"{committee.Batch.Program.Code} {committee.Batch.AdmissionYear}");
        var term = string.Create(CultureInfo.InvariantCulture, $"{committee.AcademicTerm.CalendarYear}, Semester {committee.AcademicTerm.SemesterNo}");
        foreach (var (row, course) in rows)
        {
            var values = new Dictionary<string, string>
            {
                ["Course"] = course is null ? $"the results of {batch} ({term})" : $"{course.CurriculumCourse.Course.Code} of {batch}{(row.PaperPart is null ? "" : $", Part {row.PaperPart}")} ({term})"
            };
            if (row.DutyType != ExamDutyType.ThirdExaminer)
                values["Duty"] = ExamDutyText.NameOf(row.DutyType).ToLowerInvariant();
            await notifications.EnqueueAsync(owners[everybody[new ExamPerson(row.FacultyId, row.ExternalExaminerId)]],
                row.DutyType == ExamDutyType.ThirdExaminer ? NotificationEventCodes.ThirdExaminerAssigned : NotificationEventCodes.ExamDutyAssigned,
                string.Create(CultureInfo.InvariantCulture, $"ExamDuty:{row.Id}"), values, cancellationToken: cancellationToken);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    /// <param name="isForm">For the choice on the page every teacher of the course; the scripts are not chosen yet.</param>
    private async Task<DutyContext> ContextAsync(
        ExamCommittee committee, ExamCourse? course, string? part, int? sectionId, IReadOnlyCollection<HeldDuty> held, bool isForm, CancellationToken cancellationToken)
    {
        var sections = course is null ? [] : (await book.FindSectionsAsync(committee, cancellationToken)).Where(s => s.CurriculumCourseId == course.CurriculumCourseId).ToList();
        var teachers = course is null ? [] : await FindTeachersAsync(committee, course, cancellationToken);
        return new DutyContext(course?.CurriculumCourse.CourseType, course?.HasTwoParts ?? false, [.. sections.Select(s => s.Id)],
            [.. teachers.Select(t => t.FacultyId).Distinct().Where(id => isForm || Teaches(id)).Select(id => new ExamPerson(id, null))],
            [.. committee.Members.Where(m => m.EndedAt is null).Select(ExamCommitteeBook.PersonOf)], held, await book.TabulatorsAsync(committee.AcademicTerm, cancellationToken));

        // All sections: only who teaches every one of them, because each course teacher marks first (BR-31).
        bool Teaches(int facultyId) => sections.Where(s => sectionId is null || s.Id == sectionId)
            .All(s => teachers.Any(t => t.OfferingId == s.OfferingId && t.FacultyId == facultyId && Marks(t, part)));
    }

    private async Task<IReadOnlyList<CourseTeacher>> FindTeachersAsync(ExamCommittee committee, ExamCourse course, CancellationToken cancellationToken) =>
        [.. (await offeringTeachers.Query().AsNoTracking().Include(t => t.Duties).Where(t => t.EndedAt == null && t.Offering.AcademicTermId == committee.AcademicTermId
                && t.Offering.Section.BatchId == committee.BatchId && t.Offering.CurriculumCourseId == course.CurriculumCourseId && t.Offering.Status == OfferingStatus.Active)
            .OrderBy(t => t.AssignedAt).ThenBy(t => t.Id).ToListAsync(cancellationToken))
            .GroupBy(t => t.OfferingId).SelectMany(g => g.Select(t => new CourseTeacher(t.OfferingId, t.FacultyId, g.Count() == 1, [.. t.Duties.Where(d => d.EndedAt is null && d.PaperPart is not null).Select(d => d.PaperPart!)])))];

    private async Task<ExamCommittee> FindForChangeAsync(int id, string rowVersion, CancellationToken cancellationToken)
    {
        var committee = await book.FindForChangeAsync(id, rowVersion, cancellationToken);
        await book.RequireChairmanAsync(committee, cancellationToken);
        return committee;
    }

    private async Task<ExamCourse> FindCourseAsync(int committeeId, int examCourseId, CancellationToken cancellationToken) =>
        await courses.Query().AsNoTracking().Include(c => c.CurriculumCourse).ThenInclude(c => c.Course)
            .SingleOrDefaultAsync(c => c.Id == examCourseId && c.ExamCommitteeId == committeeId && c.CancelledAt == null, cancellationToken)
        ?? throw new NotFoundException("This committee does not examine this course. Open the committee again and choose from its list.");

    private static ExamDutyType Parse(string type) => Enum.TryParse<ExamDutyType>(type, out var kind) && Enum.IsDefined(kind)
        ? kind : throw Refuse("This duty does not exist. Choose one from the list.");

    private static BusinessRuleException Refuse(string message) => new(ExamDutyRule.RuleId, message);

    /// <param name="Parts">The parts of the paper of a shared offering.</param>
    private sealed record CourseTeacher(int OfferingId, int FacultyId, bool IsOnlyOne, IReadOnlyList<string> Parts);
}
