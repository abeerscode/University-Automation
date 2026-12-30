using UA.Entities.Academics;
using UA.Entities.Common;
using UA.Entities.Examinations.Enums;
using UA.Entities.Faculty;
using FacultyMember = UA.Entities.Faculty.Faculty;

namespace UA.Entities.Examinations;

/// <summary>
/// Who sets, examines or tabulates, from when to when. (FR-EXM-03, FR-EXM-13 to FR-EXM-15, BR-15, BR-30 to BR-32, BR-43,
/// FR-FAC-11)
/// </summary>
public class ExamDuty : AuditableEntity
{
    /// <summary>Whose chairman assigns the duty.</summary>
    public int ExamCommitteeId { get; set; }

    public ExamCommittee ExamCommittee { get; set; } = null!;

    /// <summary>Null only for a tabulator, who works for the whole committee.</summary>
    public int? ExamCourseId { get; set; }

    public ExamCourse? ExamCourse { get; set; }

    /// <summary>QuestionSetter, FirstExaminer, SecondExaminer, ThirdExaminer, VivaExaminer, Tabulator.</summary>
    public ExamDutyType DutyType { get; set; }

    /// <summary>A or B, for a paper with two parts.</summary>
    public string? PaperPart { get; set; }

    /// <summary>The scripts of one section; null: the scripts of all sections. Only for examiners.</summary>
    public int? SectionId { get; set; }

    public Section? Section { get; set; }

    public int? FacultyId { get; set; }

    public FacultyMember? Faculty { get; set; }

    public int? ExternalExaminerId { get; set; }

    public ExternalExaminer? ExternalExaminer { get; set; }

    public DateTimeOffset AssignedAt { get; set; }

    /// <summary>Null: current.</summary>
    public DateTimeOffset? EndedAt { get; set; }

    public string? EndReason { get; set; }
}
