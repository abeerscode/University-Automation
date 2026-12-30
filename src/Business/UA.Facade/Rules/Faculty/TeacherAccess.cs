using UA.Entities.Faculty.Enums;

namespace UA.Facade.Rules.Faculty;

/// <summary>
/// FR-FAC-02: a part-time or guest teacher sees only the assigned offerings with their class lists, and gets no contact data of
/// students, no department lists or reports and no export. The role Teacher reaches no department (<c>RoleAccess.Covers</c>), so
/// lists and exports are closed to it already; the class list of an own offering has no export for these teachers.
/// TODO FR-EXM (EXM1): publishing the result of the last assigned offering sets the last day of the account
/// (FAC.GuestAccountExpiryDays).
/// </summary>
public static class TeacherAccess
{
    public static bool IsLimited(FacultyType type) => type != FacultyType.FullTime;
}
