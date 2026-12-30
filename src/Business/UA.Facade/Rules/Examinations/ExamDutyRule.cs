using UA.Entities.Academics.Enums;
using UA.Entities.Examinations.Enums;

namespace UA.Facade.Rules.Examinations;

/// <summary>Who does a duty: a teacher of this university or an external examiner.</summary>
public readonly record struct ExamPerson(int? FacultyId, int? ExternalExaminerId);

/// <summary>A current duty of a committee.</summary>
/// <param name="CourseId">The course of the examination; null for a tabulator.</param>
/// <param name="Part">A or B for a paper with two parts.</param>
/// <param name="SectionId">The scripts of one section; null for all of them.</param>
public sealed record HeldDuty(ExamDutyType Type, int? CourseId, string? Part, int? SectionId, ExamPerson Person);

/// <summary>What the rules need to know about the course and the committee.</summary>
/// <param name="CourseTeachers">Who teaches all the scripts that the duty is about.</param>
/// <param name="Members">The current members of the committee.</param>
/// <param name="TabulatorsAllowed">The parameter EXM.TabulatorsPerCommittee.</param>
public sealed record DutyContext(
    CourseType? CourseType, bool HasTwoParts, IReadOnlyCollection<int> SectionIds, IReadOnlyCollection<ExamPerson> CourseTeachers, IReadOnlyCollection<ExamPerson> Members,
    IReadOnlyCollection<HeldDuty> Held, int TabulatorsAllowed);

/// <summary>FR-EXM-03, BR-31, BR-32, BR-43: who may set, examine and tabulate.</summary>
public static class ExamDutyRule
{
    public const string RuleId = "FR-EXM-03";
    public const string ExamineRuleId = "BR-31";
    public const string TabulateRuleId = "BR-32";
    public const string SeparationRuleId = "BR-43";
    public const int SettersPerCourse = 2;

    public static bool Examines(ExamDutyType type) =>
        type is ExamDutyType.FirstExaminer or ExamDutyType.SecondExaminer or ExamDutyType.ThirdExaminer or ExamDutyType.VivaExaminer;

    /// <summary>The duties that a kind of course needs. The others of BR-15 are assigned per student with their marks.</summary>
    public static IReadOnlyList<ExamDutyType> DutiesOf(CourseType type) => type switch
    {
        CourseType.Theory => [ExamDutyType.QuestionSetter, ExamDutyType.FirstExaminer, ExamDutyType.SecondExaminer, ExamDutyType.ThirdExaminer],
        CourseType.VivaVoce => [ExamDutyType.VivaExaminer],
        _ => []
    };

    /// <summary>The rule and the reason to refuse a new duty, or null.</summary>
    public static (string RuleId, string Message)? FindProblem(HeldDuty duty, DutyContext context)
    {
        if (context.Held.Contains(duty))
            return (RuleId, "This person has this duty already. Nothing needs to be done.");
        return duty.Type == ExamDutyType.Tabulator ? FindTabulatorProblem(duty, context) : FindShapeProblem(duty, context) ?? FindPersonProblem(duty, context);
    }

    /// <summary>What still has to be assigned for a course, in words. A third examiner is only needed when two marks differ too much (BR-31).</summary>
    /// <param name="sections">The sections that take the course.</param>
    /// <param name="held">The current duties of the course.</param>
    public static IReadOnlyList<string> FindOpen(CourseType type, bool hasTwoParts, IReadOnlyList<(int Id, string Name)> sections, IReadOnlyCollection<HeldDuty> held)
    {
        if (type == CourseType.VivaVoce)
            return held.Any(d => d.Type == ExamDutyType.VivaExaminer) ? [] : ["Viva examiner"];
        if (type != CourseType.Theory)
            return [];
        List<string> open = [];
        foreach (var part in hasTwoParts ? new[] { "A", "B" } : new string?[] { null })
        {
            var of = part is null ? "" : $" of Part {part}";
            var setters = (hasTwoParts ? 1 : SettersPerCourse) - held.Count(d => d.Type == ExamDutyType.QuestionSetter && d.Part == part);
            if (setters > 0)
                open.Add(setters == 1 ? $"1 question setter{of}" : $"{setters} question setters{of}");
            foreach (var (examiner, name) in new[] { (ExamDutyType.FirstExaminer, "First examiner"), (ExamDutyType.SecondExaminer, "Second examiner") })
            {
                var scripts = held.Where(d => d.Type == examiner && d.Part == part).Select(d => d.SectionId).ToList();
                if (scripts.Contains(null))
                    continue;
                List<string> missing = [.. sections.Where(s => !scripts.Contains(s.Id)).Select(s => s.Name)];
                if (missing.Count > 0)
                    open.Add(missing.Count == sections.Count ? $"{name}{of}" : $"{name}{of} for section {string.Join(", ", missing)}");
            }
        }

        return open;
    }

    private static (string, string)? FindTabulatorProblem(HeldDuty duty, DutyContext context)
    {
        if (duty.Person.FacultyId is null)
            return (TabulateRuleId, "A tabulator is a teacher of this university. Choose one from the list.");
        if (context.Held.Count(d => d.Type == ExamDutyType.Tabulator) >= context.TabulatorsAllowed)
            return (TabulateRuleId, $"The committee has its {context.TabulatorsAllowed} tabulators. End the duty of one before you name another.");
        return context.Held.Any(d => Examines(d.Type) && d.Person == duty.Person)
            ? (SeparationRuleId, "This person examines a course of this committee, so this person cannot tabulate its results. Choose another teacher.")
            : null;
    }

    private static (string, string)? FindShapeProblem(HeldDuty duty, DutyContext context)
    {
        if (context.CourseType is not { } type || !DutiesOf(type).Contains(duty.Type))
            return (RuleId, "This kind of course does not have this duty. Open the committee again and choose from its list.");
        var isScript = duty.Type != ExamDutyType.VivaExaminer;
        if (isScript && (duty.Part is not (null or "A" or "B") || context.HasTwoParts != duty.Part is not null))
            return (ExamineRuleId, context.HasTwoParts ? "This paper has Part A and Part B. Choose the part." : "This paper has no parts. Leave the part out.");
        if (!isScript && duty.Part is not null)
            return (ExamineRuleId, "A viva voce has no parts. Leave the part out.");
        if (duty.SectionId is { } section && (duty.Type is not (ExamDutyType.FirstExaminer or ExamDutyType.SecondExaminer) || !context.SectionIds.Contains(section)))
            return (RuleId, "This section does not belong to the scripts of this duty. Choose one from the list.");

        var same = context.Held.Where(d => d.CourseId == duty.CourseId && d.Type == duty.Type).ToList();
        return duty.Type switch
        {
            ExamDutyType.QuestionSetter when context.HasTwoParts && same.Exists(d => d.Part == duty.Part) =>
                (ExamineRuleId, $"Part {duty.Part} has its question setter. End that duty before you name another."),
            ExamDutyType.QuestionSetter when context.HasTwoParts && same.Exists(d => d.Person == duty.Person) =>
                (RuleId, "This person sets the other part already, and a course has two question setters. Choose another person."),
            ExamDutyType.QuestionSetter when same.Count >= SettersPerCourse =>
                (ExamineRuleId, $"The course has its {SettersPerCourse} question setters. End the duty of one before you name another."),
            ExamDutyType.FirstExaminer or ExamDutyType.SecondExaminer when same.Exists(d => Overlaps(d, duty)) =>
                (ExamineRuleId, "These scripts have this examiner already. End that duty before you name another."),
            ExamDutyType.ThirdExaminer when same.Exists(d => d.Part == duty.Part) =>
                (ExamineRuleId, "The course has its third examiner. End that duty before you name another."),
            _ => null
        };
    }

    private static (string, string)? FindPersonProblem(HeldDuty duty, DutyContext context)
    {
        if (!Examines(duty.Type))
            return null;
        if (context.Held.Any(d => d.Type == ExamDutyType.Tabulator && d.Person == duty.Person))
            return (SeparationRuleId, "This person tabulates the results of this committee, so this person cannot examine its courses. Choose another person.");
        switch (duty.Type)
        {
            case ExamDutyType.FirstExaminer when !context.CourseTeachers.Contains(duty.Person):
                return (ExamineRuleId, "The first examiner is the course teacher of these scripts. Choose the section, and the part, that this person teaches.");
            case ExamDutyType.ThirdExaminer when context.Members.Contains(duty.Person):
                return (ExamineRuleId, "The third examiner is not a member of the committee. Choose another person.");
            case ExamDutyType.VivaExaminer when !context.Members.Contains(duty.Person):
                return ("BR-15", "The examination committee marks the viva voce. Choose one of its members.");
        }

        return context.Held.Any(d => d.CourseId == duty.CourseId && d.Type != duty.Type && Examines(d.Type) && d.Person == duty.Person && Overlaps(d, duty))
            ? (ExamineRuleId, "This person examines the same scripts already. The first, the second and the third examiner are three different persons.")
            : null;
    }

    /// <summary>Whether two duties are about the same scripts. No section means all sections.</summary>
    private static bool Overlaps(HeldDuty one, HeldDuty other) =>
        one.Part == other.Part && (one.SectionId is null || other.SectionId is null || one.SectionId == other.SectionId);
}
