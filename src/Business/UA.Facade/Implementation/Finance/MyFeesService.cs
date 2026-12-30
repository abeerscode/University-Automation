using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Students;
using UA.Facade.DTO.Common;
using UA.Facade.DTO.Finance;
using UA.Facade.Interface.Finance;
using UA.Framework.Exceptions;
using UA.Framework.Security;

namespace UA.Facade.Implementation.Finance;

internal sealed class MyFeesService(IRepository<Student> students, LedgerView view, ICurrentUser currentUser) : IMyFeesService
{
    public async Task<LedgerDto?> GetAsync(CancellationToken cancellationToken = default)
    {
        if (currentUser.UserId is not { } userId)
            return null;
        var studentId = await students.Query().Where(s => s.UserAccountId == userId).Select(s => s.StudentId).SingleOrDefaultAsync(cancellationToken);
        return studentId is null ? null : await view.FindAsync(studentId, LedgerRightsDto.None, cancellationToken);
    }

    public Task<FileDownload> GetReceiptAsync(int paymentId, CancellationToken cancellationToken = default) =>
        view.PrintReceiptAsync(paymentId, currentUser.UserId ?? throw new AccessDeniedException("Only a signed-in person has receipts."), cancellationToken);
}
