using UA.Entities.Examinations.Enums;

namespace UA.Facade.Rules.Examinations;

/// <summary>The words for the duties of FR-EXM-03 in messages and reports.</summary>
public static class ExamDutyText
{
    public static string NameOf(ExamDutyType type) => type switch
    {
        ExamDutyType.QuestionSetter => "Question setter",
        ExamDutyType.FirstExaminer => "First examiner",
        ExamDutyType.SecondExaminer => "Second examiner",
        ExamDutyType.ThirdExaminer => "Third examiner",
        ExamDutyType.VivaExaminer => "Viva examiner",
        _ => type.ToString()
    };
}
