using UA.Entities.Students.Enums;

namespace UA.Facade.Rules.Students;

/// <summary>The words of BR-44 for a status.</summary>
public static class StudentStatusText
{
    public static string Of(StudentStatus status) => status switch
    {
        StudentStatus.AwaitingReadmission => "Awaiting readmission",
        StudentStatus.StudentshipCancelled => "Studentship cancelled",
        _ => status.ToString()
    };
}
