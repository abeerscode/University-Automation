using System.Globalization;
using UA.Entities.Academics.Enums;
using UA.Entities.Examinations.Enums;

namespace UA.Facade.Rules.Examinations;

/// <summary>A part of a mark scheme and its highest mark.</summary>
public sealed record SchemePart(MarkComponentType Type, decimal MaxMarks);

/// <summary>
/// FR-EXM-11: the parts of a mark scheme add up to 100 marks. BR-13 to BR-15 name the parts of each course type; a department
/// decides their marks and may leave parts out (BR-01, Q-71).
/// </summary>
public static class MarkSchemeRule
{
    public const string RuleId = "FR-EXM-11";
    public const decimal TotalMarks = 100m;

    /// <summary>The parts that a course of this type can have, in the order of the screens and tabulation sheets.</summary>
    public static IReadOnlyList<MarkComponentType> PartsOf(CourseType courseType) => courseType switch
    {
        CourseType.Theory => [MarkComponentType.Attendance, MarkComponentType.ContinuousAssessment, MarkComponentType.SemesterFinal], // BR-13
        CourseType.Sessional =>
            [MarkComponentType.Attendance, MarkComponentType.LabPerformance, MarkComponentType.FinalLabTest, MarkComponentType.VivaVoce], // BR-14
        CourseType.ProjectThesis or CourseType.Internship => [MarkComponentType.Report, MarkComponentType.Presentation], // BR-15
        CourseType.VivaVoce => [MarkComponentType.VivaVoce], // BR-15
        _ => throw new ArgumentOutOfRangeException(nameof(courseType))
    };

    /// <summary>What is wrong with the parts, and what to do; null when they are right.</summary>
    public static string? FindProblem(CourseType courseType, IReadOnlyCollection<SchemePart> parts)
    {
        var allowed = PartsOf(courseType);
        if (parts.Any(p => !allowed.Contains(p.Type)) || parts.Select(p => p.Type).Distinct().Count() != parts.Count)
            return "A part does not belong to this type of course, or it is there twice. Open the form again and fill in the parts it shows.";
        if (parts.Any(p => p.MaxMarks is <= 0 or > TotalMarks || decimal.Round(p.MaxMarks, 2) != p.MaxMarks))
            return "The marks of a part must be more than 0 and at most 100, with at most two decimals. Leave a part empty that the scheme does not have.";
        if (courseType == CourseType.Theory && parts.All(p => p.Type != MarkComponentType.SemesterFinal))
            return "A theory course has a semester-final examination (BR-13). Enter its marks.";
        var total = parts.Sum(p => p.MaxMarks);
        return total == TotalMarks ? null
            : string.Create(CultureInfo.InvariantCulture, $"The parts add up to {total:0.00} marks. Change them so that they add up to 100.00.");
    }

    public static bool AreSame(IEnumerable<SchemePart> one, IEnumerable<SchemePart> other) =>
        one.OrderBy(p => p.Type).SequenceEqual(other.OrderBy(p => p.Type));
}
