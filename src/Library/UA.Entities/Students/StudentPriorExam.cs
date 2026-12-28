using UA.Entities.Common;
using UA.Entities.Students.Enums;

namespace UA.Entities.Students;

/// <summary>The SSC or HSC result of a student, or its equivalent. (FR-STU-01, Section 11.2, BR-27)</summary>
public class StudentPriorExam : AuditableEntity
{
    public string StudentId { get; set; } = "";

    public Student Student { get; set; } = null!;

    public ExamLevel ExamLevel { get; set; }

    public ExamName ExamName { get; set; }

    /// <summary>The board or examining body.</summary>
    public string Board { get; set; } = "";

    /// <summary>Required for an examination of a Bangladeshi board; the Facade checks this.</summary>
    public string? RollNo { get; set; }

    /// <summary>Required for an examination of a Bangladeshi board; the Facade checks this.</summary>
    public string? RegistrationNo { get; set; }

    public short PassingYear { get; set; }

    public string? GroupName { get; set; }

    /// <summary>For O and A Level and foreign results the equivalent under BR-27.</summary>
    public decimal Gpa { get; set; }

    public ICollection<StudentPriorExamSubject> Subjects { get; } = [];
}
