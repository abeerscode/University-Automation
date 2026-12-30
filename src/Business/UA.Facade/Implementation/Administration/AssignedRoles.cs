using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Administration;
using UA.Entities.Faculty;
using UA.Framework.Security;

namespace UA.Facade.Implementation.Administration;

/// <summary>
/// The roles that nobody gives by hand: they are held while an assignment is current (SEC1, FR-FAC-10, FR-EXM-02). They carry no
/// department, because each page checks the assignment itself (SR-04).
/// </summary>
internal sealed class AssignedRoles(IRepository<MentorAssignment> mentors, IRepository<Role> roles)
{
    public async Task<IReadOnlyList<Role>> FindAsync(int accountId, CancellationToken cancellationToken)
    {
        // TODO FR-EXM-02, FR-EXM-03: the chairman and members of an examination committee, the examiners and the tabulators.
        List<string> codes = [];
        if (await mentors.Query().AnyAsync(m => m.EndedAt == null && m.Faculty.Employee.UserAccountId == accountId, cancellationToken))
            codes.Add(Roles.Mentor);
        return codes.Count == 0 ? [] : await roles.Query().AsNoTracking().Where(r => codes.Contains(r.Code)).ToListAsync(cancellationToken);
    }
}
