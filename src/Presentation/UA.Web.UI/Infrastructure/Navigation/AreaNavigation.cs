using UA.Web.UI.Infrastructure.Authorization;

namespace UA.Web.UI.Infrastructure.Navigation;

public sealed record AreaLink(string Area, string Policy);

/// <summary>The eight module areas (ADR-0006) in menu order. The layout shows those the user's roles allow.</summary>
public static class AreaNavigation
{
    public static IReadOnlyList<AreaLink> Links { get; } =
    [
        new("Admission", Policies.Admission),
        new("Students", Policies.Students),
        new("Academics", Policies.Academics),
        new("Examinations", Policies.Examinations),
        new("Finance", Policies.Finance),
        new("Faculty", Policies.Faculty),
        new("Administration", Policies.Administration),
        new("Website", Policies.Website)
    ];
}
