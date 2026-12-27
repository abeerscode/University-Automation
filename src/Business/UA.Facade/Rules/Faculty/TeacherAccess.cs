using UA.Entities.Faculty.Enums;

namespace UA.Facade.Rules.Faculty;

/// <summary>
/// FR-FAC-02: a part-time or guest teacher sees only the assigned offerings with their class lists, and gets no contact data of
/// students, no department lists or reports and no export. The role Teacher reaches no department (<c>RoleAccess.Covers</c>), so
/// lists and exports are closed to it already.
/// TODO FR-FAC-05, FR-FAC-07: the class lists of these teachers show only ID, name and photo.
/// TODO FR-EXM (EXM1): publishing the result of the last assigned offering sets the last day of the account
/// (FAC.GuestAccountExpiryDays).
/// </summary>
public static class TeacherAccess
{
    public static bool IsLimited(FacultyType type) => type != FacultyType.FullTime;
}
