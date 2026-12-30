using UA.Entities.Academics;
using UA.Entities.Common;
using UA.Entities.Examinations.Enums;
using UA.Entities.Faculty;
using UA.Entities.Students;
using FacultyMember = UA.Entities.Faculty.Faculty;

namespace UA.Entities.Examinations;

/// <summary>
/// Who supervises and examines the project, thesis or internship of one student. (FR-EXM-14, BR-15, BR-31)
/// </summary>
public class StudentWorkDuty : AuditableEntity
{
    public string StudentId { get; set; } = "";

    public Student Student { get; set; } = null!;

    /// <summary>Not the offering, because a project over two semesters has one in each.</summary>
    public int CurriculumCourseId { get; set; }

    public CurriculumCourse CurriculumCourse { get; set; } = null!;

    /// <summary>Supervisor, SecondExaminer, ThirdExaminer, BoardMember.</summary>
    public StudentWorkDutyType DutyType { get; set; }

    public int? FacultyId { get; set; }

    public FacultyMember? Faculty { get; set; }

    public int? ExternalExaminerId { get; set; }

    public ExternalExaminer? ExternalExaminer { get; set; }

    /// <summary>The title of the work; only on the row of the supervisor.</summary>
    public string? Title { get; set; }

    public DateTimeOffset AssignedAt { get; set; }

    /// <summary>Null: current.</summary>
    public DateTimeOffset? EndedAt { get; set; }

    public string? EndReason { get; set; }

    public ICollection<StudentWorkMark> Marks { get; } = [];
}
