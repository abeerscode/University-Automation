using UA.Entities.Students.Enums;

namespace UA.Facade.Rules.Students;

/// <summary>The letter grade of one subject.</summary>
public sealed record SubjectGrade(string Subject, string Grade);

/// <summary>Section 11.2, BR-27: the SSC and HSC results of a student, or their equivalents.</summary>
public static class PriorExamRule
{
    public const string RuleId = "BR-27";
    public const int FirstYear = 1980; // CK_StudentPriorExam_PassingYear
    private const int MaxSubject = 100;
    private const int MaxGrade = 5;

    /// <summary>Dakhil counts as SSC, Alim and an accepted Diploma as HSC; a foreign result may stand for both.</summary>
    public static bool Fits(ExamLevel level, ExamName name) => level == ExamLevel.SSC
        ? name is ExamName.SSC or ExamName.Dakhil or ExamName.OLevel or ExamName.Foreign
        : name is ExamName.HSC or ExamName.Alim or ExamName.Diploma or ExamName.ALevel or ExamName.Foreign;

    /// <summary>These give a roll and a registration number.</summary>
    public static bool IsOfBangladeshiBoard(ExamName name) => name is not (ExamName.OLevel or ExamName.ALevel or ExamName.Foreign);

    /// <summary>Returns the reason to refuse, or null.</summary>
    public static string? FindProblem(ExamLevel level, ExamName name, string? rollNo, string? registrationNo, int passingYear, decimal gpa, DateOnly today)
    {
        if (!Fits(level, name))
            return $"This examination does not count as {level}. Choose one that does.";
        if (IsOfBangladeshiBoard(name) && (rollNo is null || registrationNo is null))
            return "An examination of a Bangladeshi board has a roll and a registration number. Enter both, as on the certificate.";
        if (passingYear < FirstYear || passingYear > today.Year)
            return $"The passing year must be from {FirstYear} to {today.Year}. Correct it.";
        if (gpa is < 0 or > 5 || decimal.Round(gpa, 2) != gpa)
            return "The GPA must be from 0.00 to 5.00, with at most two decimals. Correct it.";
        return null;
    }

    /// <summary>Reads one subject per line, for example "Physics: A+".</summary>
    /// <returns>The subjects, and the first problem or null.</returns>
    public static (IReadOnlyList<SubjectGrade> Subjects, string? Problem) ReadSubjects(string? text)
    {
        var subjects = new List<SubjectGrade>();
        foreach (var line in (text ?? "").Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            var colon = line.LastIndexOf(':');
            var (subject, grade) = colon < 0 ? (line, "") : (line[..colon].Trim(), line[(colon + 1)..].Trim());
            if (subject.Length == 0 || grade.Length == 0)
                return ([], $"The line \"{line}\" is not complete. Write the subject, a colon and the grade, for example Physics: A+.");
            if (subject.Length > MaxSubject || grade.Length > MaxGrade)
                return ([], $"The line \"{line}\" is too long. A subject has at most {MaxSubject} characters and a grade at most {MaxGrade}.");
            if (subjects.Any(s => string.Equals(s.Subject, subject, StringComparison.OrdinalIgnoreCase)))
                return ([], $"The subject {subject} is there twice. Keep one of the lines.");
            subjects.Add(new SubjectGrade(subject, grade));
        }
        return (subjects, null);
    }
}
