using UA.Entities.Students;

namespace UA.Facade.Rules.Students;

/// <summary>
/// NFR-PRV-01, STU1 "Audit log": the values of these fields are personal data of a student, which the audit log shows only to a
/// reader who may see them in the student record.
/// </summary>
public static class StudentPersonalData
{
    private static readonly HashSet<string> StudentFields =
    [
        nameof(Student.DateOfBirth), nameof(Student.FatherName), nameof(Student.MotherName), nameof(Student.PresentAddress),
        nameof(Student.PermanentAddress), nameof(Student.GuardianName), nameof(Student.GuardianRelation), nameof(Student.GuardianMobile),
        nameof(Student.EmergencyContactName), nameof(Student.EmergencyContactRelation), nameof(Student.EmergencyContactMobile),
        nameof(Student.BloodGroup)
    ];

    /// <param name="table">As the audit log names it, for example stu.Student.</param>
    /// <param name="field">The column.</param>
    public static bool IsPersonal(string table, string field) => table switch
    {
        "stu.Student" => StudentFields.Contains(field),
        "stu.StudentPriorExam" or "stu.StudentPriorExamSubject" => true,
        _ => false
    };
}
