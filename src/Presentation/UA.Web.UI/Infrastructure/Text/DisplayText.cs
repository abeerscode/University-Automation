using System.Globalization;
using System.Text.RegularExpressions;
using UA.Facade.DTO.Administration;

namespace UA.Web.UI.Infrastructure.Text;

/// <summary>One way to write dates, times and codes on every page (SR-21).</summary>
public static partial class DisplayText
{
    public static string Show(DateOnly? date) => date?.ToString("d MMM yyyy", CultureInfo.InvariantCulture) ?? "";

    public static string Show(DateTimeOffset? time) => time?.ToString("d MMM yyyy, HH:mm", CultureInfo.InvariantCulture) ?? "";

    /// <summary>A role as the side menu shows it: "Teacher, CSE" or "Acting Registrar until 30 Jun 2027" (UI-24).</summary>
    public static string Role(MyRoleDto role)
    {
        var name = role.DepartmentCode is null ? role.RoleName : $"{role.RoleName}, {role.DepartmentCode}";
        return role.ActingUntil is { } until ? $"Acting {name} until {Show(until)}" : name;
    }

    /// <summary>"PendingVerification" becomes "Pending verification".</summary>
    public static string Words(string code) => InnerCapital().Replace(code, match => " " + match.Value.ToLowerInvariant());

    [GeneratedRegex("(?<=[a-z])[A-Z]")]
    private static partial Regex InnerCapital();
}
