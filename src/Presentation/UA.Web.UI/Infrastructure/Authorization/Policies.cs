using Microsoft.AspNetCore.Authorization;
using UA.Framework.Security;

namespace UA.Web.UI.Infrastructure.Authorization;

/// <summary>
/// Coarse role checks, one policy per area. The roles are those the user requirements (Section 7) and the module
/// files name. Department, assignment and own-record scope is checked in the Facade (SR-04); the configurable
/// permission matrix comes with FR-SEC-03.
/// </summary>
public static class Policies
{
    public const string Admission = "Area.Admission";
    public const string Students = "Area.Students";
    public const string Academics = "Area.Academics";
    public const string Examinations = "Area.Examinations";
    public const string Finance = "Area.Finance";
    public const string Faculty = "Area.Faculty";
    public const string Administration = "Area.Administration";
    public const string Website = "Area.Website";

    internal static IReadOnlyDictionary<string, string[]> RolesByPolicy { get; } = new Dictionary<string, string[]>
    {
        [Admission] = [Roles.Applicant, Roles.AdmissionCommittee],
        [Students] =
        [
            Roles.Student, Roles.DepartmentChairman, Roles.DepartmentCoordinator, Roles.Registrar,
            Roles.ControllerOfExaminations, Roles.ClearanceOfficer
        ],
        [Academics] =
        [
            Roles.Student, Roles.Teacher, Roles.DepartmentChairman, Roles.DepartmentCoordinator, Roles.Registrar
        ],
        [Examinations] =
        [
            Roles.Student, Roles.Teacher, Roles.DepartmentChairman, Roles.ExaminationCommitteeChairman,
            Roles.ExaminationCommitteeMember, Roles.Examiner, Roles.Tabulator, Roles.ControllerOfExaminations,
            Roles.ExamOfficeStaff
        ],
        [Finance] = [Roles.Applicant, Roles.Student, Roles.Accountant],
        [Faculty] = [Roles.Teacher, Roles.Mentor, Roles.DepartmentChairman, Roles.DepartmentCoordinator],
        [Administration] = [Roles.SystemAdministrator, Roles.Registrar],
        [Website] = [Roles.WebsiteEditor, Roles.DepartmentCoordinator]
    };

    public static IServiceCollection AddUasAuthorization(this IServiceCollection services)
    {
        var builder = services.AddAuthorizationBuilder()
            // SR-04: access is denied by default. Public pages opt out with [AllowAnonymous].
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        foreach (var (policy, roles) in RolesByPolicy)
            builder.AddPolicy(policy, p => p.RequireRole(roles));

        return services;
    }
}
