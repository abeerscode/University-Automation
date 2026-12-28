namespace UA.Facade.Rules.Students;

/// <summary>BR-02: a student completes the degree by 31 December of the admission year + 6, at the maximum of 7 academic years.</summary>
public static class StudyLimit
{
    /// <param name="admissionYear">The year of the admission, also after a readmission.</param>
    /// <param name="maximumYears">The parameter ACA.MaximumDurationYears.</param>
    public static DateOnly LastDay(int admissionYear, int maximumYears) => new(admissionYear + maximumYears - 1, 12, 31);
}
