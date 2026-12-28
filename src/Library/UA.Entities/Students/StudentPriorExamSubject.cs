using UA.Entities.Common;

namespace UA.Entities.Students;

/// <summary>The grade of one subject of an earlier examination. (FR-STU-01, Section 11.2)</summary>
public class StudentPriorExamSubject : AuditableEntity
{
    public int StudentPriorExamId { get; set; }

    public StudentPriorExam StudentPriorExam { get; set; } = null!;

    public string SubjectName { get; set; } = "";

    /// <summary>As on the certificate, for example A+ or A*.</summary>
    public string LetterGrade { get; set; } = "";

    /// <summary>Off for a line entered by mistake.</summary>
    public bool IsActive { get; set; } = true;
}
