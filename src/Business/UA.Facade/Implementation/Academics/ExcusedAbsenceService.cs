using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Administration;
using UA.Facade.DTO.Academics;
using UA.Facade.DTO.Administration;
using UA.Facade.DTO.Common;
using UA.Facade.Interface.Academics;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Rules.Academics;
using UA.Facade.Rules.Common;
using UA.Framework.Common;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Academics;

/// <summary>FR-ACA-13, BR-10, BR-41, BR-43: the Coordinator asks with the certificate, the Chairman decides. Nothing changes after the attendance lock.</summary>
internal sealed class ExcusedAbsenceService(
    IRepository<ExcusedAbsence> excuses, IRepository<Registration> registrations, IRepository<UserAccount> accounts, AttendanceBook book, IDocumentService documents,
    IApprovalReferenceService approvals, IConfigurationParameterService parameters, IAccessService access, ICurrentUser currentUser, IClock clock, IUnitOfWork unitOfWork) : IExcusedAbsenceService
{
    public async Task<PagedResult<ExcusedAbsenceDto>> ListAsync(string? state, int pageNumber, CancellationToken cancellationToken = default)
    {
        var (asks, decides) = await RequireAnyAsync(cancellationToken);
        var own = asks.DepartmentIds.Concat(decides.DepartmentIds).Distinct().ToList();
        var query = Whole().Where(e => own.Contains(e.Registration.Section.Batch.Program.DepartmentId));
        if (Enum.TryParse<ExcusedAbsenceStatus>(state, out var status) && Enum.IsDefined(status))
            query = query.Where(e => e.Status == status);
        var total = await query.CountAsync(cancellationToken);
        var page = ListPaging.PageFor(pageNumber, total);
        var rows = await query.OrderBy(e => e.Status == ExcusedAbsenceStatus.Requested ? 0 : 1).ThenByDescending(e => e.Id).Skip((page - 1) * ListPaging.PageSize).Take(ListPaging.PageSize)
            .ToListAsync(cancellationToken);
        return new PagedResult<ExcusedAbsenceDto>(await ToDtosAsync(rows, asks, decides, cancellationToken), page, ListPaging.PageSize, total);
    }

    public async Task<ExcusedAbsenceDto> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        var (asks, decides) = await RequireAnyAsync(cancellationToken);
        var row = await Whole().SingleOrDefaultAsync(e => e.Id == id, cancellationToken) ?? throw NotFound();
        if (!Covers(asks, row) && !Covers(decides, row))
            throw new AccessDeniedException("This request belongs to another department.");
        return (await ToDtosAsync([row], asks, decides, cancellationToken))[0];
    }

    public async Task<int> RequestAsync(ExcuseRequest request, FileUpload certificate, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.EndorsedBy))
            throw Refuse("Enter the name of the university medical officer who endorsed the certificate.");
        if (request.EndorsedOn > clock.Today)
            throw Refuse("The day of the endorsement lies in the future. Correct it.");
        var (studentId, day) = (request.StudentId.Trim(), request.From);
        var (year, semesterNo) = (day.Year, day.Month <= 6 ? 1 : 2);
        var registration = await registrations.Query().AsNoTracking().Include(r => r.Section).ThenInclude(s => s.Batch).ThenInclude(b => b.Program)
            .SingleOrDefaultAsync(r => r.StudentId == studentId && r.AcademicTerm.CalendarYear == year && r.AcademicTerm.SemesterNo == semesterNo && r.Status != RegistrationStatus.Cancelled, cancellationToken);
        if (registration is null)
        {
            await access.RequireAsync(Permissions.ExcusedAbsenceRequest, cancellationToken);
            throw Refuse($"No student with the ID {studentId} is registered in {year}, Semester {semesterNo}. Check the ID and the dates.");
        }

        await access.RequireForAsync(Permissions.ExcusedAbsenceRequest, registration.Section.Batch.Program.DepartmentId, cancellationToken);
        await CheckAsync(registration, new DayRange(request.From, request.To), cancellationToken);
        var registrationId = registration.Id;
        if (request.CorrectsId is { } wrong && !await excuses.Query().AnyAsync(e => e.Id == wrong && e.RegistrationId == registrationId && e.Status == ExcusedAbsenceStatus.Revoked
            && !excuses.Query().Any(n => n.CorrectsId == wrong), cancellationToken))
            throw Refuse("The request that this one replaces is not a revoked one of the same student, or it is replaced already.");
        var (from, to) = (request.From, request.To);
        if (await excuses.Query().AnyAsync(e => e.RegistrationId == registrationId && e.Status == ExcusedAbsenceStatus.Requested && e.FromDate <= to && e.ToDate >= from, cancellationToken))
            throw Refuse("A request for some of these days waits for the Chairman already.");

        var row = new ExcusedAbsence
        {
            RegistrationId = registrationId, FromDate = from, ToDate = to, EndorsedBy = request.EndorsedBy.Trim(), EndorsedOn = request.EndorsedOn, Status = ExcusedAbsenceStatus.Requested,
            CorrectsId = request.CorrectsId
        };
        await documents.SaveWithAsync(certificate, DocumentCategoryCodes.MedicalCertificate, async document =>
        {
            row.CertificateDocument = document;
            await excuses.AddAsync(row, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }, cancellationToken);
        return row.Id;
    }

    public Task WithdrawAsync(int id, string rowVersion, CancellationToken cancellationToken = default) => ChangeAsync(id, rowVersion, Permissions.ExcusedAbsenceRequest, row =>
    {
        RequireState(row, ExcusedAbsenceStatus.Requested, "Only a request that waits can be withdrawn.");
        row.Status = ExcusedAbsenceStatus.Withdrawn;
        return Task.CompletedTask;
    }, cancellationToken);

    public Task ApproveAsync(int id, string rowVersion, string approvalNo, CancellationToken cancellationToken = default) => ChangeAsync(id, rowVersion, Permissions.ExcusedAbsenceApprove, async row =>
    {
        RequireDecision(row);
        await CheckAsync(row.Registration, new DayRange(row.FromDate, row.ToDate), cancellationToken);
        row.ApprovalRecordId = await approvals.RequireAsync(approvalNo, ApprovalTypeCodes.ExcusedAbsence, DepartmentOf(row), ApprovingBodyCodes.DepartmentChairman, cancellationToken);
        (row.Status, row.DecidedBy, row.DecidedAt) = (ExcusedAbsenceStatus.Approved, currentUser.UserId, clock.Now);
    }, cancellationToken);

    public Task RefuseAsync(int id, string rowVersion, string reason, CancellationToken cancellationToken = default) => ChangeAsync(id, rowVersion, Permissions.ExcusedAbsenceApprove, row =>
    {
        RequireDecision(row);
        if (string.IsNullOrWhiteSpace(reason))
            throw Refuse("The reason is missing. Say why the request is refused.");
        (row.Status, row.DecidedBy, row.DecidedAt, row.DecisionReason) = (ExcusedAbsenceStatus.Refused, currentUser.UserId, clock.Now, reason.Trim());
        return Task.CompletedTask;
    }, cancellationToken);

    public Task RevokeAsync(int id, string rowVersion, string reason, CancellationToken cancellationToken = default) => ChangeAsync(id, rowVersion, Permissions.ExcusedAbsenceApprove, async row =>
    {
        RequireState(row, ExcusedAbsenceStatus.Approved, "Only an approved request can be taken back.");
        if (string.IsNullOrWhiteSpace(reason))
            throw Refuse("The reason is missing. Say why the approval was wrong.");
        var term = await book.FindTermAsync(row.Registration.AcademicTermId, cancellationToken) ?? throw NotFound();
        var registrationId = row.RegistrationId;
        var which = registrations.Query().Where(book.Counts(term)).Where(r => r.Id == registrationId);
        var before = await book.ComputeAsync(term, which, cancellationToken);
        (row.Status, row.RevokedBy, row.RevokedAt, row.RevocationReason) = (ExcusedAbsenceStatus.Revoked, currentUser.UserId, clock.Now, reason.Trim());
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await book.TellAsync(term, before, await book.ComputeAsync(term, which, cancellationToken), cancellationToken); // the absences count again
    }, cancellationToken);

    public async Task<FileDownload> OpenCertificateAsync(int id, CancellationToken cancellationToken = default)
    {
        var row = await GetAsync(id, cancellationToken);
        var documentId = await excuses.Query().Where(e => e.Id == id).Select(e => e.CertificateDocumentId).SingleAsync(cancellationToken);
        return await documents.OpenAsync(documentId, $"Medical certificate of student {row.StudentId}, from {DateText.Show(row.From)}", cancellationToken);
    }

    public async Task<int?> CountWaitingAsync(CancellationToken cancellationToken = default)
    {
        var own = (await access.FindScopeAsync(Permissions.ExcusedAbsenceApprove, cancellationToken)).DepartmentIds.ToList();
        return own.Count == 0 ? null
            : await excuses.Query().CountAsync(e => e.Status == ExcusedAbsenceStatus.Requested && own.Contains(e.Registration.Section.Batch.Program.DepartmentId), cancellationToken);
    }

    private Task ChangeAsync(int id, string rowVersion, string permission, Func<ExcusedAbsence, Task> change, CancellationToken cancellationToken) => unitOfWork.ExecuteInTransactionAsync(async () =>
    {
        var row = await excuses.Query().Include(e => e.Registration).ThenInclude(r => r.Section).ThenInclude(s => s.Batch).ThenInclude(b => b.Program)
            .SingleOrDefaultAsync(e => e.Id == id, cancellationToken) ?? throw NotFound();
        await access.RequireForAsync(permission, DepartmentOf(row), cancellationToken);
        if (Convert.ToBase64String(row.RowVersion) != rowVersion)
            throw new ConcurrencyException();
        await RequireOpenAsync(row.Registration, cancellationToken);
        await change(row);
        // Two approvals for one student at the same moment meet here, so that together they stay within the limit (SR-12).
        registrations.Update(row.Registration);
    }, cancellationToken);

    private async Task<AttendanceTerm> RequireOpenAsync(Registration registration, CancellationToken cancellationToken)
    {
        var term = await book.FindTermAsync(registration.AcademicTermId, cancellationToken) ?? throw NotFound();
        return term.IsLockedOn(clock.Today) ? throw Refuse($"The attendance was locked after {DateText.Show(term.LockOn!.Value)}. Nothing can be changed any more.") : term;
    }

    /// <summary>The dates against the semester, the approved days and the limit (BR-10).</summary>
    private async Task CheckAsync(Registration registration, DayRange days, CancellationToken cancellationToken)
    {
        var term = await RequireOpenAsync(registration, cancellationToken);
        var id = registration.Id;
        var approved = await excuses.Query().Where(e => e.RegistrationId == id && e.Status == ExcusedAbsenceStatus.Approved).Select(e => new DayRange(e.FromDate, e.ToDate)).ToListAsync(cancellationToken);
        var weeks = await parameters.GetIntAsync(ParameterCodes.ExcusedAbsenceWeeks, null, term.Start, cancellationToken);
        if (AttendanceRule.FindExcuseProblem(days, approved, AcademicCalendarRule.Semester(term.Term.CalendarYear, term.Term.SemesterNo), weeks) is { } problem)
            throw Refuse(problem);
    }

    private void RequireDecision(ExcusedAbsence row)
    {
        RequireState(row, ExcusedAbsenceStatus.Requested, "This request is decided already, or it was withdrawn.");
        if (SeparationOfDuties.FindApprovalProblem(currentUser.UserId, row.CreatedBy) is { } problem)
            throw new BusinessRuleException(SeparationOfDuties.RuleId, problem);
    }

    private static void RequireState(ExcusedAbsence row, ExcusedAbsenceStatus status, string problem)
    {
        if (row.Status != status)
            throw Refuse(problem);
    }

    private async Task<(AccessScopeDto Asks, AccessScopeDto Decides)> RequireAnyAsync(CancellationToken cancellationToken)
    {
        var (asks, decides) = (await access.FindScopeAsync(Permissions.ExcusedAbsenceRequest, cancellationToken), await access.FindScopeAsync(Permissions.ExcusedAbsenceApprove, cancellationToken));
        if (asks.DepartmentIds.Count + decides.DepartmentIds.Count == 0)
            await access.RequireAsync(Permissions.ExcusedAbsenceApprove, cancellationToken);
        return (asks, decides);
    }

    private IQueryable<ExcusedAbsence> Whole() => excuses.Query().AsNoTracking().Include(e => e.ApprovalRecord).Include(e => e.DecidedByUser).Include(e => e.Registration).ThenInclude(r => r.Student)
        .Include(e => e.Registration).ThenInclude(r => r.AcademicTerm).Include(e => e.Registration).ThenInclude(r => r.Section).ThenInclude(s => s.Batch).ThenInclude(b => b.Program);

    private async Task<List<ExcusedAbsenceDto>> ToDtosAsync(List<ExcusedAbsence> rows, AccessScopeDto asks, AccessScopeDto decides, CancellationToken cancellationToken)
    {
        var authors = rows.Select(e => e.CreatedBy).OfType<int>().Distinct().ToList();
        var names = await accounts.Query().Where(a => authors.Contains(a.Id)).ToDictionaryAsync(a => a.Id, a => a.DisplayName, cancellationToken);
        var ids = rows.ConvertAll(e => e.Id);
        var replaced = (await excuses.Query().Where(e => e.CorrectsId != null && ids.Contains(e.CorrectsId.Value)).Select(e => e.CorrectsId!.Value).ToListAsync(cancellationToken)).ToHashSet();
        var terms = new Dictionary<int, AttendanceTerm?>();
        foreach (var termId in rows.Select(e => e.Registration.AcademicTermId).Distinct())
            terms[termId] = await book.FindTermAsync(termId, cancellationToken);
        return rows.ConvertAll(e =>
        {
            var term = terms[e.Registration.AcademicTermId];
            var isOpen = term?.IsLockedOn(clock.Today) == false;
            return new ExcusedAbsenceDto(e.Id, e.Registration.StudentId, e.Registration.Student.NameEnglish, RoutineBook.NameOf(e.Registration.Section), e.Registration.AcademicTerm.CalendarYear,
                e.Registration.AcademicTerm.SemesterNo, e.FromDate, e.ToDate, e.ToDate.DayNumber - e.FromDate.DayNumber + 1, e.EndorsedBy, e.EndorsedOn, e.Status.ToString(),
                e.CreatedBy is { } by ? names.GetValueOrDefault(by, "Unknown") : "System", e.CreatedAt, e.DecidedByUser?.DisplayName, e.DecidedAt, e.DecisionReason, e.ApprovalRecord?.ReferenceNo,
                e.RevocationReason, term?.LockOn, isOpen && e.Status == ExcusedAbsenceStatus.Requested && Covers(asks, e),
                isOpen && e.Status == ExcusedAbsenceStatus.Requested && Covers(decides, e) && e.CreatedBy != currentUser.UserId, isOpen && e.Status == ExcusedAbsenceStatus.Approved && Covers(decides, e),
                isOpen && e.Status == ExcusedAbsenceStatus.Revoked && Covers(asks, e) && !replaced.Contains(e.Id), Convert.ToBase64String(e.RowVersion));
        });
    }

    private static bool Covers(AccessScopeDto scope, ExcusedAbsence row) => scope.Covers(DepartmentOf(row));

    private static int DepartmentOf(ExcusedAbsence row) => row.Registration.Section.Batch.Program.DepartmentId;

    private static BusinessRuleException Refuse(string problem) => new(AttendanceRule.RuleId, problem);

    private static NotFoundException NotFound() => new("This request does not exist. Choose one from the list.");
}
