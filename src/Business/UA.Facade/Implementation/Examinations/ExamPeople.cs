using System.Globalization;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Administration;
using UA.Entities.Faculty;
using UA.Entities.Faculty.Enums;
using UA.Facade.DTO.Examinations;
using UA.Facade.Rules.Administration;
using UA.Facade.Rules.Examinations;
using UA.Facade.Rules.Faculty;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;
using FacultyMember = UA.Entities.Faculty.Faculty;

namespace UA.Facade.Implementation.Examinations;

/// <summary>A teacher or an external examiner, as the committees and duties need them.</summary>
/// <param name="DepartmentId">Null for an external examiner.</param>
/// <param name="Affiliation">The name of the department or the university.</param>
internal sealed record ExamPersonRow(ExamPerson Id, string Name, Designation Designation, int? DepartmentId, string Affiliation, UserAccount Account)
{
    public ExamPersonDto ToDto() => new(ExamPeople.KeyOf(Id), Name, Designation.ToString(), Affiliation, Id.ExternalExaminerId is not null);
}

/// <summary>EXM1: a duty or seat is held by a <c>fac.Faculty</c> or a <c>fac.ExternalExaminer</c>, exactly one of the two.</summary>
internal sealed class ExamPeople(
    IRepository<FacultyMember> teachers, IRepository<ExternalExaminer> externals, IRepository<UserRole> userRoles, ICurrentUser currentUser, IClock clock)
{
    public static string KeyOf(ExamPerson person) => person.FacultyId is { } teacher
        ? string.Create(CultureInfo.InvariantCulture, $"F{teacher}") : string.Create(CultureInfo.InvariantCulture, $"E{person.ExternalExaminerId}");

    /// <summary>Everybody who can get a new duty today: at work, or offered for duties, with an account that can be used.</summary>
    public async Task<IReadOnlyList<ExamPersonRow>> ListAsync(CancellationToken cancellationToken)
    {
        var own = await teachers.Query().AsNoTracking().Include(t => t.Department).Include(t => t.Employee).ThenInclude(e => e.UserAccount)
            .Where(t => t.IsActive && t.Employee.Status == EmployeeStatus.Active).OrderBy(t => t.Department.Name).ThenBy(t => t.Employee.NameEnglish).ToListAsync(cancellationToken);
        var others = await externals.Query().AsNoTracking().Include(e => e.UserAccount).Where(e => e.IsActive)
            .OrderBy(e => e.University).ThenBy(e => e.NameEnglish).ToListAsync(cancellationToken);
        return
        [
            .. own.Where(t => OfferingTeacherRule.FindTeacherProblem(t, clock.Today, clock.Today) is null).Select(ToRow),
            .. others.Where(e => AccountStanding.IsUsable(e.UserAccount, clock.Today)).Select(ToRow)
        ];
    }

    /// <summary>The person behind a choice on a form.</summary>
    public async Task<ExamPersonRow> RequireAsync(string key, CancellationToken cancellationToken) =>
        (await ListAsync(cancellationToken)).FirstOrDefault(p => KeyOf(p.Id) == key)
        ?? throw new BusinessRuleException(ExamDutyRule.RuleId, "This person cannot get a duty now: on leave, gone, or without an active account. Choose somebody else from the list.");

    /// <summary>The Chairman of a department today, for the chair of a committee (BR-30).</summary>
    public Task<List<int>> FindHeadAccountsAsync(int departmentId, CancellationToken cancellationToken) =>
        userRoles.Query().Where(RoleInForce.On(clock.Today)).Where(r => r.Role.Code == Roles.DepartmentChairman && r.DepartmentId == departmentId)
            .Select(r => r.UserAccountId).ToListAsync(cancellationToken);

    /// <summary>The user as a teacher and as an external examiner. Empty for everybody else.</summary>
    public async Task<IReadOnlyList<ExamPerson>> FindMyselfAsync(CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
            return [];
        var teacher = await teachers.Query().Where(t => t.Employee.UserAccountId == userId).Select(t => t.Id).ToListAsync(cancellationToken);
        var external = await externals.Query().Where(e => e.UserAccountId == userId).Select(e => e.Id).ToListAsync(cancellationToken);
        return [.. teacher.Select(id => new ExamPerson(id, null)), .. external.Select(id => new ExamPerson(null, id))];
    }

    private static ExamPersonRow ToRow(FacultyMember teacher) =>
        new(new ExamPerson(teacher.Id, null), teacher.Employee.NameEnglish, teacher.Designation, teacher.DepartmentId, teacher.Department.Name, teacher.Employee.UserAccount);

    private static ExamPersonRow ToRow(ExternalExaminer external) =>
        new(new ExamPerson(null, external.Id), external.NameEnglish, external.Designation, null, external.University, external.UserAccount);
}
