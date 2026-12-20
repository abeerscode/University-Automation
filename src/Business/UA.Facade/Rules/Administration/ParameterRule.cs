using System.Globalization;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Framework.Constants;

namespace UA.Facade.Rules.Administration;

/// <summary>FR-SEC-08, SR-03: when a changed parameter applies and which values it may have.</summary>
public static class ParameterRule
{
    /// <summary>BR-20: the grades of a passed course (BR-18).</summary>
    private static readonly string[] PassedGrades = ["A+", "A", "A-", "B+", "B", "B-", "C+", "C", "D"];

    /// <summary>With zero nobody could sign in, or no section could have a student.</summary>
    private static readonly string[] AtLeastOne =
    [
        ParameterCodes.SectionSize, ParameterCodes.SessionTimeoutMinutes, ParameterCodes.LockoutFailedAttempts, ParameterCodes.LockoutMinutes
    ];

    /// <summary>The first of each pair is never more than the second.</summary>
    private static readonly (string Lower, string Upper)[] Pairs =
    [
        (ParameterCodes.SemesterCreditsMin, ParameterCodes.SemesterCreditsMax),
        (ParameterCodes.DisCollegiateThreshold, ParameterCodes.CollegiateThreshold),
        (ParameterCodes.ClassTestsCounted, ParameterCodes.ClassTestsHeld),
        (ParameterCodes.ClassTestsCountedSmallCourse, ParameterCodes.ClassTestsHeldSmallCourse),
        (ParameterCodes.MakeUpDaysMin, ParameterCodes.MakeUpDaysMax)
    ];

    /// <summary>
    /// The first day of a change made today. Semesters start on 1 January and 1 July, and a batch is admitted each January;
    /// the semester or batch that starts today has started.
    /// </summary>
    public static DateOnly EffectiveFrom(ParameterAppliesFrom appliesFrom, DateOnly today) => appliesFrom switch
    {
        ParameterAppliesFrom.Immediately => today,
        ParameterAppliesFrom.NextSemester when today.Month < 7 => new DateOnly(today.Year, 7, 1),
        _ => new DateOnly(today.Year + 1, 1, 1)
    };

    /// <summary>Writes a value in one way: "07" and "7.0" are 7. Null when it is not a value of this type.</summary>
    public static string? Normalize(ParameterDataType dataType, string value)
    {
        value = value.Trim();
        return dataType switch
        {
            ParameterDataType.Integer => int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number)
                ? number.ToString(CultureInfo.InvariantCulture) : null,
            ParameterDataType.Decimal => decimal.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number)
                && number == decimal.Round(number, 2) && number < 1_000_000
                ? number.ToString("0.##", CultureInfo.InvariantCulture) : null,
            _ => value.Length is > 0 and <= 200 ? value.Replace('–', '-') : null
        };
    }

    /// <summary>Returns the reason to refuse, or null.</summary>
    /// <param name="parameter">The parameter to change.</param>
    /// <param name="value">The normalized value.</param>
    /// <param name="partner">The value, on the same day, of the parameter from <see cref="PartnerOf"/>.</param>
    public static string? FindProblem(ConfigurationParameter parameter, string value, decimal? partner)
    {
        if (parameter.DataType == ParameterDataType.Text)
            return parameter.Unit != "grade" || PassedGrades.Contains(value)
                ? null
                : $"{value} is not a grade of a passed course. Use one of these: {string.Join(", ", PassedGrades)}.";

        var number = decimal.Parse(value, CultureInfo.InvariantCulture);
        var minimum = parameter.MinValue ?? (AtLeastOne.Contains(parameter.Code) ? 1 : 0);
        var maximum = parameter.MaxValue ?? parameter.Unit switch { "%" => 100m, "GPA" or "CGPA" => 4m, _ => null as decimal? };
        if (number < minimum)
            return $"The value is too low. Use {Show(minimum)} or more.";
        if (number > maximum)
            return $"The value is too high. Use {Show(maximum.Value)} or less.";

        return FindPair(parameter.Code) switch
        {
            (var lower, _) when lower == parameter.Code && number > partner =>
                $"The value is higher than {Show(partner.Value)}, the upper value that it belongs to. Change the upper value first, or use a lower one.",
            (_, var upper) when upper == parameter.Code && number < partner =>
                $"The value is lower than {Show(partner.Value)}, the lower value that it belongs to. Change the lower value first, or use a higher one.",
            _ => null
        };
    }

    /// <summary>The other parameter of a pair, for example the maximum for a minimum; null when there is none.</summary>
    public static string? PartnerOf(string code) =>
        FindPair(code) is not { } pair ? null : pair.Lower == code ? pair.Upper : pair.Lower;

    private static (string Lower, string Upper)? FindPair(string code)
    {
        foreach (var pair in Pairs)
        {
            if (pair.Lower == code || pair.Upper == code)
                return pair;
        }

        return null;
    }

    private static string Show(decimal number) => number.ToString("0.##", CultureInfo.InvariantCulture);
}
