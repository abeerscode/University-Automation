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

    /// <summary>The role that opens the pages about the person alone.</summary>
    internal static IReadOnlyDictionary<string, string> OwnerByPolicy { get; } = new Dictionary<string, string>
    {
        [OwnStudentPages] = Roles.Student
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

        foreach (var (policy, role) in OwnerByPolicy)
            builder.AddPolicy(policy, p => p.RequireRole(role));

        foreach (var permission in Permissions.All)
            builder.AddPolicy(permission, p => p.AddRequirements(new PermissionRequirement(permission)));

        foreach (var link in AreaNavigation.Links.Where(link => link.Pages.Count > 0))
            builder.AddPolicy(link.Policy, p => p.AddRequirements(
                new PermissionRequirement([.. link.Pages.Select(page => page.Permission).Where(permission => !OwnerByPolicy.ContainsKey(permission)).Distinct()])
                {
                    OwnerRoles = [.. link.Pages.Select(page => OwnerByPolicy.GetValueOrDefault(page.Permission)).OfType<string>().Distinct()]
                }));

        services.AddScoped<IAuthorizationHandler, PermissionHandler>();
        return services;
    }
}
