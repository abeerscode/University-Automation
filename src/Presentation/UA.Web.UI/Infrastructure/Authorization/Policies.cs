using Microsoft.AspNetCore.Authorization;
using UA.Framework.Security;
using UA.Web.UI.Infrastructure.Navigation;

namespace UA.Web.UI.Infrastructure.Authorization;

/// <summary>
/// The coarse checks of the web host (SR-04). A page uses the permission that opens it as its policy:
/// <c>[Authorize(Policy = Permissions.UserView)]</c>, which asks the permission matrix (FR-SEC-03). The area policies here
/// open the menu and the home page of an area. An area without pages goes by role, as the user requirements (Section 7)
/// name them; with its first pages it changes to their permissions. The Facade checks the scope again.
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

    /// <summary>The pages of a student about the student alone: own fees, own courses. The Facade finds the person, so no permission is needed.</summary>
    public const string OwnStudentPages = "Own.Student";

    /// <summary>The examination duties of the person alone. The Facade finds them through the account.</summary>
    public const string OwnExamDuties = "Own.ExamDuties";

    /// <summary>One examination committee, for the readers of the department and for its members. The Facade checks which committee.</summary>
    public const string ExamCommittee = "Page.ExamCommittee";

    /// <summary>The classes of an offering, for its teachers and for the readers of the department. The Facade checks which offering.</summary>
    public const string Classes = "Page.Classes";

    /// <summary>The class list of a course, for its teachers and the readers of the department.</summary>
    public const string ClassLists = "Page.ClassLists";

    /// <summary>The excused absences, for who asks and who decides.</summary>
    public const string ExcusedAbsences = "Page.ExcusedAbsences";

    /// <summary>The make-up tests, for who asks and who decides.</summary>
    public const string MakeUpTests = "Page.MakeUpTests";

    /// <summary>The roles that open the pages about the person alone.</summary>
    internal static IReadOnlyDictionary<string, string[]> OwnerByPolicy { get; } = new Dictionary<string, string[]>
    {
        [OwnStudentPages] = [Roles.Student],
        [OwnExamDuties] = [Roles.Teacher, Roles.ExaminationCommitteeChairman, Roles.ExaminationCommitteeMember, Roles.Examiner, Roles.Tabulator]
    };

    /// <summary>Pages that any one of several permissions opens.</summary>
    internal static IReadOnlyDictionary<string, string[]> PermissionsByPolicy { get; } = new Dictionary<string, string[]>
    {
        [ClassLists] = [Permissions.OwnOfferingView, Permissions.RegistrationView],
        [Classes] = [Permissions.AttendanceRecord, Permissions.AttendanceView],
        [ExcusedAbsences] = [Permissions.ExcusedAbsenceRequest, Permissions.ExcusedAbsenceApprove],
        [MakeUpTests] = [Permissions.MakeUpTestRequest, Permissions.MakeUpTestApprove]
    };

    internal static IReadOnlyDictionary<string, string[]> RolesByPolicy { get; } = new Dictionary<string, string[]>
    {
        [Admission] = [Roles.Applicant, Roles.AdmissionCommittee],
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
        [Website] = [Roles.WebsiteEditor, Roles.DepartmentCoordinator]
    };

    public static IServiceCollection AddUasAuthorization(this IServiceCollection services)
    {
        var builder = services.AddAuthorizationBuilder()
            // SR-04: access is denied by default. Public pages opt out with [AllowAnonymous].
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        foreach (var (policy, roles) in RolesByPolicy)
            builder.AddPolicy(policy, p => p.RequireRole(roles));

        foreach (var (policy, roles) in OwnerByPolicy)
            builder.AddPolicy(policy, p => p.RequireRole(roles));

        builder.AddPolicy(ExamCommittee, p => p.AddRequirements(new PermissionRequirement(Permissions.ExamCommitteeView)
        {
            OwnerRoles = [Roles.ExaminationCommitteeChairman, Roles.ExaminationCommitteeMember]
        }));

        foreach (var permission in Permissions.All)
            builder.AddPolicy(permission, p => p.AddRequirements(new PermissionRequirement(permission)));

        foreach (var (policy, permissions) in PermissionsByPolicy)
            builder.AddPolicy(policy, p => p.AddRequirements(new PermissionRequirement(permissions)));

        foreach (var link in AreaNavigation.Links.Where(link => link.Pages.Count > 0))
            builder.AddPolicy(link.Policy, p => p.AddRequirements(
                new PermissionRequirement([.. link.Pages.Select(page => page.Permission).Where(permission => !OwnerByPolicy.ContainsKey(permission))
                    .SelectMany(permission => PermissionsByPolicy.GetValueOrDefault(permission) ?? [permission]).Distinct()])
                {
                    OwnerRoles = [.. link.Pages.SelectMany(page => OwnerByPolicy.GetValueOrDefault(page.Permission) ?? []).Distinct()]
                }));

        services.AddScoped<IAuthorizationHandler, PermissionHandler>();
        return services;
    }
}
