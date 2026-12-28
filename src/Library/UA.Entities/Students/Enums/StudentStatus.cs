namespace UA.Entities.Students.Enums;

/// <summary>The status of a student (BR-44, Section 6).</summary>
public enum StudentStatus
{
    Active,
    AwaitingReadmission,
    Suspended,
    Withdrawn,
    StudentshipCancelled,
    Expelled,
    Graduated,
    Alumni
}
