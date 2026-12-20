using System.Globalization;
using System.Text.RegularExpressions;
using UA.Facade.DTO.Administration;

namespace UA.Web.UI.Infrastructure.Text;

/// <summary>One way to write dates, times, amounts and codes on every page (SR-21, UI-61).</summary>
public static partial class DisplayText
{
    /// <summary>"21 Dec 2026".</summary>
    public static string Show(DateOnly? date) => date?.ToString("d MMM yyyy", CultureInfo.InvariantCulture) ?? "";

    /// <summary>"21 Dec 2026, 9:14 AM".</summary>
    public static string Show(DateTimeOffset? time) => time?.ToString("d MMM yyyy, h:mm tt", CultureInfo.InvariantCulture) ?? "";

    /// <summary>"2:30 PM".</summary>
    public static string Show(TimeOnly? time) => time?.ToString("h:mm tt", CultureInfo.InvariantCulture) ?? "";

    /// <summary>Money in Taka: "৳ 12,500.00".</summary>
    public static string Money(decimal? amount) =>
        amount is null ? "" : "৳ " + amount.Value.ToString("#,##0.00", CultureInfo.InvariantCulture);

    /// <summary>Marks: "78.50".</summary>
    public static string Marks(decimal? marks) => marks?.ToString("0.00", CultureInfo.InvariantCulture) ?? "";

    /// <summary>GPA and CGPA: "3.75".</summary>
    public static string Gpa(decimal? gpa) => gpa?.ToString("0.00", CultureInfo.InvariantCulture) ?? "";

    /// <summary>A count: "4,812".</summary>
    public static string Count(int count) => count.ToString("#,##0", CultureInfo.InvariantCulture);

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
