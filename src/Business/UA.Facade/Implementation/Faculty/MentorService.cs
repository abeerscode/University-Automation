using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Faculty;
using UA.Entities.Faculty.Enums;
using UA.Facade.DTO.Faculty;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Faculty;
using UA.Facade.Rules.Faculty;
using UA.Framework.Common;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;
using FacultyMember = UA.Entities.Faculty.Faculty;

namespace UA.Facade.Implementation.Faculty;

/// <summary>
/// FR-FAC-10. The role Mentor is held while an assignment is current (SEC1). A mentor is a full-time teacher of the section's own
/// department (Q-49). Every change writes the row of the section, whose RowVersion finds a second person (SR-12).
/// </summary>
internal sealed class MentorService(
    IRepository<Section> sections, IRepository<MentorAssignment> mentors, IRepository<FacultyMember> teachers, IAccessService access, IClock clock,
    IUnitOfWork unitOfWork) : IMentorService
{
    private const string RuleId = "FR-FAC-10";

    public async Task<PagedResult<SectionMentorDto>> ListAsync(int pageNumber, CancellationToken cancellationToken = default)
    {
        var scope = await access.RequireAsync(Permissions.MentorManage, cancellationToken);
        var own = scope.DepartmentIds.ToList();
        var query = sections.Query().AsNoTracking().Where(s => s.Batch.ArchivedAt == null && (scope.IsUniversityWide || own.Contains(s.Batch.Program.DepartmentId)));
        var total = await query.CountAsync(cancellationToken);
        var page = ListPaging.PageFor(pageNumber, total);
        var rows = await query.AsSplitQuery().Include(s => s.Batch).ThenInclude(b => b.Program)
            .Include(s => s.Mentors.Where(m => m.EndedAt == null)).ThenInclude(m => m.Faculty).ThenInclude(f => f.Employee)
            .OrderBy(s => s.Batch.Program.Code).ThenByDescending(s => s.Batch.AdmissionYear).ThenBy(s => s.RollFrom).ThenBy(s => s.Id)
            .Skip((page - 1) * ListPaging.PageSize).Take(ListPaging.PageSize).ToListAsync(cancellationToken);
        return new PagedResult<SectionMentorDto>([.. rows.Select(s => ToDto(s, canChange: true))], page, ListPaging.PageSize, total);
    }

    public async Task<MentorDto> GetAsync(int sectionId, CancellationToken cancellationToken = default)
    {
        var section = await LoadAsync(sectionId, cancellationToken);
        var departmentId = section.Batch.Program.DepartmentId;
        var current = section.Mentors.SingleOrDefault(m => m.EndedAt is null);
        var choices = await teachers.Query().AsNoTracking().Include(t => t.Employee).ThenInclude(e => e.UserAccount).Include(t => t.Department)
            .Where(t => t.DepartmentId == departmentId && t.FacultyType == FacultyType.FullTime && t.IsActive).OrderBy(t => t.Employee.NameEnglish)
            .ToListAsync(cancellationToken);
        return new MentorDto(ToDto(section, section.Batch.ArchivedAt is null),
            [.. choices.Where(t => t.Id != current?.FacultyId && OfferingTeacherRule.FindTeacherProblem(t, clock.Today, clock.Today) is null)
                .Select(t => new TeacherChoiceDto(t.Id, t.Employee.NameEnglish, t.Designation.ToString(), t.Department.Code))],
            [.. section.Mentors.Where(m => m.EndedAt is not null).OrderByDescending(m => m.AssignedAt)
                .Select(m => new PastTeacherDto(m.Faculty.Employee.NameEnglish, m.AssignedAt, m.EndedAt!.Value, m.EndReason!, null))]);
    }

    public Task AssignAsync(int sectionId, string rowVersion, int facultyId, string? reason, CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var section = await LoadForChangeAsync(sectionId, rowVersion, cancellationToken);
            var teacher = await teachers.Query().Include(t => t.Employee).ThenInclude(e => e.UserAccount).SingleOrDefaultAsync(t => t.Id == facultyId, cancellationToken);
            if (teacher is null || teacher.DepartmentId != section.Batch.Program.DepartmentId || TeacherAccess.IsLimited(teacher.FacultyType))
                throw Refuse("A mentor is a full-time teacher of the department of the section. Choose one from the list.");
            if (OfferingTeacherRule.FindTeacherProblem(teacher, clock.Today, clock.Today) is { } problem)
                throw new BusinessRuleException(OfferingTeacherRule.StatusRuleId, problem);
            if (section.Mentors.SingleOrDefault(m => m.EndedAt is null) is { } current)
            {
                if (current.FacultyId == facultyId)
                    throw Refuse("This teacher is the mentor of the section already. Nothing needs to be done.");
                End(current, reason);
                await unitOfWork.SaveChangesAsync(cancellationToken); // the unique index allows one current mentor
            }

            await mentors.AddAsync(new MentorAssignment { SectionId = sectionId, FacultyId = facultyId, AssignedAt = clock.Now }, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }, cancellationToken);

    public async Task EndAsync(int sectionId, string rowVersion, string reason, CancellationToken cancellationToken = default)
    {
        var section = await LoadForChangeAsync(sectionId, rowVersion, cancellationToken);
        End(section.Mentors.SingleOrDefault(m => m.EndedAt is null) ?? throw Refuse("This section has no mentor. Nothing needs to be done."), reason);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private void End(MentorAssignment assignment, string? reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw Refuse("The reason is missing. Say why the mentor changes.");
        assignment.EndedAt = clock.Now;
        assignment.EndReason = reason.Trim();
    }

    private async Task<Section> LoadForChangeAsync(int id, string rowVersion, CancellationToken cancellationToken)
    {
        var section = await LoadAsync(id, cancellationToken);
        if (Convert.ToBase64String(section.RowVersion) != rowVersion)
            throw new ConcurrencyException();
        if (section.Batch.ArchivedAt is not null)
            throw Refuse("This batch is archived, so its mentors are part of the academic history.");
        sections.Update(section);
        return section;
    }

    private async Task<Section> LoadAsync(int id, CancellationToken cancellationToken)
    {
        var section = await sections.Query().AsSplitQuery().Include(s => s.Batch).ThenInclude(b => b.Program)
            .Include(s => s.Mentors).ThenInclude(m => m.Faculty).ThenInclude(f => f.Employee).SingleOrDefaultAsync(s => s.Id == id, cancellationToken)
            ?? throw new NotFoundException("This section does not exist. Choose one from the list.");
        await access.RequireForAsync(Permissions.MentorManage, section.Batch.Program.DepartmentId, cancellationToken);
        return section;
    }

    private static SectionMentorDto ToDto(Section section, bool canChange)
    {
        var current = section.Mentors.SingleOrDefault(m => m.EndedAt is null);
        return new SectionMentorDto(section.Id, section.Batch.Program.Code, section.Batch.AdmissionYear, section.Name, current?.Faculty.Employee.NameEnglish,
            current is null ? null : (current.Faculty.IsActive ? current.Faculty.Employee.Status : EmployeeStatus.Left).ToString(), current?.AssignedAt, canChange,
            Convert.ToBase64String(section.RowVersion));
    }

    private static BusinessRuleException Refuse(string message) => new(RuleId, message);
}
