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

    /// <summary>The first of each pair is never more than the second.</summary>
    private static readonly (string Lower, string Upper)[] Pairs =
    [
        (ParameterCodes.SemesterCreditsMin, ParameterCodes.SemesterCreditsMax),
        (ParameterCodes.DisCollegiateThreshold, ParameterCodes.CollegiateThreshold),
        (ParameterCodes.ClassTestsCounted, ParameterCodes.ClassTestsHeld),
        (ParameterCodes.ClassTestsCountedSmallCourse, ParameterCodes.ClassTestsHeldSmallCourse),
        (ParameterCodes.MakeUpDaysMin, ParameterCodes.MakeUpDaysMax),
        (ParameterCodes.GraduationCgpa, ParameterCodes.DistinctionCgpa)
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
        var minimum = parameter.MinValue ?? 0;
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

    /// <summary>
    /// Whether a change is unusually large, so that the user confirms it first (Q-26): to more than double the present value,
    /// or to less than half of it. A present value below 1 counts as 1.
    /// </summary>
    public static bool IsLargeChange(ParameterDataType dataType, string present, string value)
    {
        if (dataType == ParameterDataType.Text)
            return false;
        var (before, after) = (decimal.Parse(present, CultureInfo.InvariantCulture), decimal.Parse(value, CultureInfo.InvariantCulture));
        return after > Math.Max(before, 1) * 2 || after < before / 2;
    }

    /// <summary>The three parameters of BR-09, which must fit each other.</summary>
    public static IReadOnlyList<string> RegistrationCodes { get; } =
        [ParameterCodes.RegistrationDays, ParameterCodes.LateRegistrationDays, ParameterCodes.LastRegistrationDay];

    /// <summary>BR-09: the late registration ends by the last registration day. Returns the reason to refuse, or null.</summary>
    public static string? FindRegistrationProblem(int registrationDays, int lateRegistrationDays, int lastRegistrationDay)
    {
        if (registrationDays < 1 || lateRegistrationDays < 1)
            return "The registration and the late registration need at least 1 working day each. Use 1 or more.";
        return registrationDays + lateRegistrationDays <= lastRegistrationDay
            ? null
            : $"The registration ({registrationDays}) and the late registration ({lateRegistrationDays}) together take longer than the last registration day ({lastRegistrationDay}) allows. Use a value that fits, or change the others first.";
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
