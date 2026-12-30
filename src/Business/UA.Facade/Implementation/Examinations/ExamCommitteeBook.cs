using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Examinations;
using UA.Entities.Examinations.Enums;
using UA.Facade.DTO.Examinations;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Rules.Academics;
using UA.Facade.Rules.Examinations;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;

namespace UA.Facade.Implementation.Examinations;

/// <summary>What the seats and the duties of a committee share: who sees it, who chairs it, and how it is shown. It never saves.</summary>
internal sealed class ExamCommitteeBook(
    IRepository<ExamCommittee> committees, IRepository<ExamCommitteeMember> members, IRepository<ExamCourse> courses, IRepository<ExamDuty> duties, IRepository<Offering> offerings,
    ExamCourseBook examinations, ExamPeople people, IConfigurationParameterService parameters, IAccessService access)
{
    /// <summary>The committee for its page: for the readers of the department, and for its present members (SR-04).</summary>
    public async Task<ExamCommittee> FindAsync(int id, CancellationToken cancellationToken)
    {
        var committee = await LoadAsync(id, cancellationToken);
        if (!await IsMemberAsync(committee, null, cancellationToken))
            await access.RequireForAsync(Permissions.ExamCommitteeView, committee.Batch.Program.DepartmentId, cancellationToken);
        return committee;
    }

    /// <summary>The committee for a change. Every change also writes its row, so its RowVersion finds a second person at the same moment (SR-12).</summary>
    public async Task<ExamCommittee> FindForChangeAsync(int id, string rowVersion, CancellationToken cancellationToken)
    {
        var committee = await committees.Query().SingleOrDefaultAsync(c => c.Id == id, cancellationToken) ?? throw NotFound();
        if (Convert.ToBase64String(committee.RowVersion) != rowVersion)
            throw new ConcurrencyException();
        committees.Update(committee); // before the rest is loaded, so that only the committee itself counts as changed
        return await LoadAsync(id, cancellationToken);
    }

    /// <summary>FR-EXM-03: only the present chairman of this committee assigns its duties.</summary>
    public async Task RequireChairmanAsync(ExamCommittee committee, CancellationToken cancellationToken)
    {
        await access.RequireAsync(Permissions.ExamDutyAssign, cancellationToken);
        if (!await IsMemberAsync(committee, CommitteeRole.Chairman, cancellationToken))
            throw new AccessDeniedException("Only the chairman of this committee assigns its duties.");
    }

    public async Task<CommitteeDto> ToDtoAsync(ExamCommittee committee, CancellationToken cancellationToken)
    {
        var (batch, term) = (committee.Batch, committee.AcademicTerm);
        var at = PositionOf(batch, term);
        var current = committee.Members.Where(m => m.EndedAt is null).OrderBy(m => m.MemberRole).ThenBy(m => m.Id).ToList();
        var successors = committee.Members.Where(m => m.ReplacesId is not null).ToDictionary(m => m.ReplacesId!.Value, NameOf);
        var exam = await examinations.FindFinalAsync(term.Id, cancellationToken);
        var held = await FindDutiesAsync(committee.Id, cancellationToken);
        var rows = await courses.Query().AsNoTracking().Include(c => c.CurriculumCourse).ThenInclude(c => c.Course)
            .Where(c => c.ExamCommitteeId == committee.Id && c.CancelledAt == null && c.ExamEvent.CancelledAt == null).OrderBy(c => c.CurriculumCourse.Course.Code).ToListAsync(cancellationToken);
        var sections = await FindSectionsAsync(committee, cancellationToken);
        var chairs = await IsMemberAsync(committee, CommitteeRole.Chairman, cancellationToken) && await access.IsAllowedAsync([Permissions.ExamDutyAssign], cancellationToken);
        return new CommitteeDto(
            committee.Id, Convert.ToBase64String(committee.RowVersion), term.Id, term.CalendarYear, term.SemesterNo, batch.Program.Department.Code, batch.Program.Code, batch.AdmissionYear,
            at?.YearNo ?? 0, at?.SemesterNo ?? 0, committee.ApprovalRecord.ReferenceNo,
            [.. current.Select(m => new CommitteeMemberDto(m.Id, m.MemberRole.ToString(), NameOf(m), m.Designation.ToString(), m.Affiliation, m.AppointedAt, m.ApprovalRecord?.ReferenceNo))],
            [
                .. committee.Members.Where(m => m.EndedAt is not null).OrderByDescending(m => m.EndedAt).Select(m => new PastCommitteeMemberDto(
                    m.MemberRole.ToString(), NameOf(m), m.Affiliation, m.AppointedAt, m.EndedAt!.Value, m.EndCause!.Value.ToString(), m.EndReason!, successors.GetValueOrDefault(m.Id)))
            ],
            ExamCommitteeRule.IsComplete([.. current.Select(m => m.MemberRole)]), await access.MayAsync(Permissions.ExamCommitteeManage, batch.Program.DepartmentId, cancellationToken), chairs,
            exam?.Name, exam is not null && await examinations.IsChangedAsync(committee.Id, committee.BatchId, exam, cancellationToken),
            [
                .. rows.Select(c =>
                {
                    var own = held.Where(d => d.ExamCourseId == c.Id).ToList();
                    var type = c.CurriculumCourse.CourseType;
                    return new ExamCourseDutiesDto(c.Id, c.CurriculumCourse.Course.Code, c.CurriculumCourse.Title, type.ToString(), c.HasTwoParts, [.. ExamDutyRule.DutiesOf(type).Select(t => t.ToString())],
                        [.. own.OrderBy(d => d.DutyType).ThenBy(d => d.PaperPart).ThenBy(d => d.Section?.RollFrom).ThenBy(d => d.Id).Select(ToDto)],
                        ExamDutyRule.FindOpen(type, c.HasTwoParts, [.. sections.Where(s => s.CurriculumCourseId == c.CurriculumCourseId).Select(s => (s.Id, s.Name))], [.. own.Select(ToHeld)]));
                })
            ],
            [.. held.Where(d => d.DutyType == ExamDutyType.Tabulator).OrderBy(d => d.Id).Select(ToDto)], await TabulatorsAsync(term, cancellationToken));
    }

    public Task<int> TabulatorsAsync(AcademicTerm term, CancellationToken cancellationToken) =>
        parameters.GetIntAsync(ParameterCodes.TabulatorsPerCommittee, null, AcademicCalendarRule.Semester(term.CalendarYear, term.SemesterNo).Start, cancellationToken);

    /// <summary>The sections with an active offering of each course.</summary>
    public async Task<IReadOnlyList<CourseSection>> FindSectionsAsync(ExamCommittee committee, CancellationToken cancellationToken) =>
        await offerings.Query().AsNoTracking().Where(o => o.AcademicTermId == committee.AcademicTermId && o.Section.BatchId == committee.BatchId && o.Status == OfferingStatus.Active)
            .OrderBy(o => o.Section.RollFrom).Select(o => new CourseSection(o.CurriculumCourseId, o.SectionId, o.Section.Name, o.Id)).ToListAsync(cancellationToken);

    /// <summary>The current duties with their people, without tracking.</summary>
    public Task<List<ExamDuty>> FindDutiesAsync(int committeeId, CancellationToken cancellationToken) =>
        duties.Query().AsNoTracking().Include(d => d.Section).Include(d => d.Faculty).ThenInclude(f => f!.Employee).Include(d => d.Faculty).ThenInclude(f => f!.Department).Include(d => d.ExternalExaminer)
            .Where(d => d.ExamCommitteeId == committeeId && d.EndedAt == null).ToListAsync(cancellationToken);

    public static ExamPerson PersonOf(ExamCommitteeMember member) => new(member.FacultyId, member.ExternalExaminerId);

    public static HeldDuty ToHeld(ExamDuty duty) => new(duty.DutyType, duty.ExamCourseId, duty.PaperPart, duty.SectionId, new ExamPerson(duty.FacultyId, duty.ExternalExaminerId));

    public static YearSemester? PositionOf(Batch batch, AcademicTerm term) =>
        BatchRule.SemesterOf(batch.AdmissionYear, AcademicCalendarRule.Semester(term.CalendarYear, term.SemesterNo).Start);

    private static ExamDutyDto ToDto(ExamDuty duty) => new(duty.Id, duty.DutyType.ToString(), duty.PaperPart, duty.Section?.Name,
        duty.Faculty?.Employee.NameEnglish ?? duty.ExternalExaminer!.NameEnglish, duty.Faculty?.Department.Name ?? duty.ExternalExaminer!.University, duty.AssignedAt);

    private static string NameOf(ExamCommitteeMember member) => member.Faculty?.Employee.NameEnglish ?? member.ExternalExaminer!.NameEnglish;

    private async Task<bool> IsMemberAsync(ExamCommittee committee, CommitteeRole? role, CancellationToken cancellationToken)
    {
        var myself = await people.FindMyselfAsync(cancellationToken);
        return myself.Count > 0 && (await members.Query().AsNoTracking().Where(m => m.ExamCommitteeId == committee.Id && m.EndedAt == null && (role == null || m.MemberRole == role))
            .ToListAsync(cancellationToken)).Exists(m => myself.Contains(PersonOf(m)));
    }

    private async Task<ExamCommittee> LoadAsync(int id, CancellationToken cancellationToken) =>
        await committees.Query().AsSplitQuery().Include(c => c.AcademicTerm).Include(c => c.ApprovalRecord).Include(c => c.Batch).ThenInclude(b => b.Program).ThenInclude(p => p.Department)
            .Include(c => c.Members).ThenInclude(m => m.ApprovalRecord).Include(c => c.Members).ThenInclude(m => m.Faculty).ThenInclude(f => f!.Employee)
            .Include(c => c.Members).ThenInclude(m => m.ExternalExaminer).SingleOrDefaultAsync(c => c.Id == id, cancellationToken) ?? throw NotFound();

    private static NotFoundException NotFound() => new("This committee does not exist. Choose one from the list.");
}

/// <summary>A section that takes a course, with its offering.</summary>
internal sealed record CourseSection(int CurriculumCourseId, int Id, string Name, int OfferingId);
