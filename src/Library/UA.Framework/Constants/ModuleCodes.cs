namespace UA.Framework.Constants;

/// <summary>Module codes used in requirement IDs, audit entries and configuration parameters.</summary>
public static class ModuleCodes
{
    public const string Admission = "ADM";
    public const string Students = "STU";
    public const string Academics = "ACA";
    public const string Examinations = "EXM";
    public const string Finance = "FIN";
    public const string Faculty = "FAC";
    public const string Administration = "SEC";
    public const string Website = "WEB";

    public static IReadOnlyList<string> All { get; } =
        [Admission, Students, Academics, Examinations, Finance, Faculty, Administration, Website];
}
