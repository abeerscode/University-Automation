using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Administration;
using UA.Entities.Examinations;
using UA.Entities.Examinations.Enums;
using UA.Entities.Students;
using UA.Facade.DTO.Administration;
using UA.Facade.DTO.Common;
using UA.Facade.DTO.Examinations;
using UA.Facade.Implementation.Academics;
using UA.Facade.Implementation.Common;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Interface.Examinations;
using UA.Facade.Rules.Common;
using UA.Facade.Rules.Examinations;
using UA.Framework.Common;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Examinations;

/// <summary>BR-16, BR-41, BR-43, FR-EXM-12: the Coordinator asks for a make-up test, the Chairman decides before the semester-final examination starts.</summary>
internal sealed class MakeUpTestService(
    IRepository<MakeUpTest> makeUps, IRepository<InCourseAssessment> assessments, IRepository<InCourseMark> marks, IRepository<RegistrationCourse> lines, IRepository<Student> students,
    IRepository<UserAccount> accounts, InCourseMarkBook book, AttendanceBook attendance, IDocumentService documents, IApprovalReferenceService approvals, IAccessService access,
    ICurrentUser currentUser, IClock clock, IUnitOfWork unitOfWork) : IMakeUpTestService
{
    public async Task<PagedResult<MakeUpTestDto>> ListAsync(string? state, int pageNumber, CancellationToken cancellationToken = default)
    {
        var (asks, decides) = await RequireAnyAsync(cancellationToken);
        var own = asks.DepartmentIds.Concat(decides.DepartmentIds).Distinct().ToList();
        var query = Whole().Where(m => own.Contains(m.InCourseAssessment.Offering.Section.Batch.Program.DepartmentId));
        if (Enum.TryParse<MakeUpTestStatus>(state, out var status) && Enum.IsDefined(status))
            query = query.Where(m => m.Status == status);
        var total = await query.CountAsync(cancellationToken);
        var page = ListPaging.PageFor(pageNumber, total);
        var rows = await query.OrderBy(m => m.Status == MakeUpTestStatus.Requested ? 0 : 1).ThenByDescending(m => m.Id).Skip((page - 1) * ListPaging.PageSize).Take(ListPaging.PageSize)
            .ToListAsync(cancellationToken);
        return new PagedResult<MakeUpTestDto>(await ToDtosAsync(rows, decides, cancellationToken), page, ListPaging.PageSize, total);
    }

    public async Task<MakeUpTestDto> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        var (asks, decides) = await RequireAnyAsync(cancellationToken);
        var row = await Whole().SingleOrDefaultAsync(m => m.Id == id, cancellationToken) ?? throw NotFound();
        if (!asks.Covers(DepartmentOf(row)) && !decides.Covers(DepartmentOf(row)))
            throw new AccessDeniedException("This request belongs to another department.");
        return (await ToDtosAsync([row], decides, cancellationToken))[0];
    }

    public async Task<MissedTestsDto> FindMissedAsync(string studentId, CancellationToken cancellationToken = default)
    {
        var (id, name) = await RequireStudentAsync(studentId, cancellationToken);
        return new MissedTestsDto(id, name,
            [.. (await FindOpenAsync(id, cancellationToken)).Select(a => new MissedTestDto(a.Id, a.Offering.CurriculumCourse.Course.Code, a.Offering.CurriculumCourse.Title, InCourseMarkBook.NameOf(a), a.HeldOn))]);
    }

    public async Task<int> RequestAsync(RequestMakeUpRequest request, CancellationToken cancellationToken = default)
    {
        var (id, _) = await RequireStudentAsync(request.StudentId, cancellationToken);
        if (!Enum.TryParse<MakeUpCause>(request.Cause, out var cause) || !Enum.IsDefined(cause))
            throw Refuse("Choose the cause: an illness, an accident or a bereavement. A test that is missed for another reason scores 0.");
        var test = (await FindOpenAsync(id, cancellationToken)).Find(a => a.Id == request.AssessmentId)
            ?? throw Refuse("This test cannot be made up. The student has a mark in it, or a make-up test in this course already. Choose one from the list.");
        var row = new MakeUpTest { InCourseAssessmentId = test.Id, OfferingId = test.OfferingId, StudentId = id, Cause = cause, Status = MakeUpTestStatus.Requested };
        if (request.Evidence is null)
            await SaveAsync(null);
        else
            await documents.SaveWithAsync(request.Evidence, DocumentCategoryCodes.MedicalCertificate, SaveAsync, cancellationToken);
        return row.Id;

        async Task SaveAsync(UploadedDocument? evidence)
        {
            row.EvidenceDocument = evidence;
            await makeUps.AddAsync(row, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }

    public Task ApproveAsync(int id, string rowVersion, string approvalNo, CancellationToken cancellationToken = default) => DecideAsync(id, rowVersion, async row =>
    {
        var test = row.InCourseAssessment;
        if (InCourseMarkRule.FindMakeUpProblem(test.Kind, clock.Today, await book.FindFinalStartAsync(test.Offering.AcademicTermId, cancellationToken)) is { } problem)
            throw Refuse(problem);
        row.ApprovalRecordId = await approvals.RequireAsync(approvalNo, ApprovalTypeCodes.MakeUpTest, DepartmentOf(row), ApprovingBodyCodes.DepartmentChairman, cancellationToken);
        row.Status = MakeUpTestStatus.Approved;
    }, cancellationToken);

    public Task RefuseAsync(int id, string rowVersion, string reason, CancellationToken cancellationToken = default) => DecideAsync(id, rowVersion, row =>
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw Refuse("The reason is missing. Say why the request is refused.");
        (row.Status, row.DecisionReason) = (MakeUpTestStatus.Refused, reason.Trim());
        return Task.CompletedTask;
    }, cancellationToken);

    public async Task<FileDownload> OpenEvidenceAsync(int id, CancellationToken cancellationToken = default)
    {
        var row = await GetAsync(id, cancellationToken);
        var documentId = await makeUps.Query().Where(m => m.Id == id).Select(m => m.EvidenceDocumentId).SingleAsync(cancellationToken)
            ?? throw new NotFoundException("No evidence was attached to this request.");
        return await documents.OpenAsync(documentId, $"Evidence for the make-up test of student {row.StudentId} in {row.CourseCode}", cancellationToken);
    }

    public async Task<int?> CountWaitingAsync(CancellationToken cancellationToken = default)
    {
        var own = (await access.FindScopeAsync(Permissions.MakeUpTestApprove, cancellationToken)).DepartmentIds.ToList();
        return own.Count == 0 ? null
            : await makeUps.Query().CountAsync(m => m.Status == MakeUpTestStatus.Requested && own.Contains(m.InCourseAssessment.Offering.Section.Batch.Program.DepartmentId), cancellationToken);
    }

    private Task DecideAsync(int id, string rowVersion, Func<MakeUpTest, Task> decide, CancellationToken cancellationToken) => unitOfWork.ExecuteInTransactionAsync(async () =>
    {
        var row = await makeUps.Query().Include(m => m.InCourseAssessment).ThenInclude(a => a.Offering).ThenInclude(o => o.Section).ThenInclude(s => s.Batch).ThenInclude(b => b.Program)
            .SingleOrDefaultAsync(m => m.Id == id, cancellationToken) ?? throw NotFound();
        await access.RequireForAsync(Permissions.MakeUpTestApprove, DepartmentOf(row), cancellationToken);
        if (Convert.ToBase64String(row.RowVersion) != rowVersion)
            throw new ConcurrencyException();
        if (row.Status != MakeUpTestStatus.Requested)
            throw Refuse("This request is decided already.");
        if (SeparationOfDuties.FindApprovalProblem(currentUser.UserId, row.CreatedBy) is { } problem)
            throw new BusinessRuleException(SeparationOfDuties.RuleId, problem);
        await decide(row);
        (row.DecidedBy, row.DecidedAt) = (currentUser.UserId, clock.Now);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }, cancellationToken);

    /// <summary>The student, when they belong to a department of the Coordinator.</summary>
    private async Task<(string Id, string Name)> RequireStudentAsync(string studentId, CancellationToken cancellationToken)
    {
        await access.RequireAsync(Permissions.MakeUpTestRequest, cancellationToken);
        var id = studentId.Trim();
        var student = await students.Query().Where(s => s.StudentId == id).Select(s => new { s.StudentId, s.NameEnglish, s.Section.Batch.Program.DepartmentId }).SingleOrDefaultAsync(cancellationToken)
            ?? throw Refuse($"No student has the ID {id}. Check the 8 digits.");
        await access.RequireForAsync(Permissions.MakeUpTestRequest, student.DepartmentId, cancellationToken);
        return (student.StudentId, student.NameEnglish);
    }

    /// <summary>The missed tests of the running semester that can still be made up: absent or without a mark, in a course without another make-up test (BR-16).</summary>
    private async Task<List<InCourseAssessment>> FindOpenAsync(string studentId, CancellationToken cancellationToken)
    {
        var (_, present) = await attendance.FindTermsAsync(null, cancellationToken);
        if (present is not { IsPresent: true } || await attendance.FindTermAsync(present.Id, cancellationToken) is not { } term)
            throw Refuse("No semester is running now, so no test can be made up.");
        var (termId, today) = (present.Id, clock.Today);
        if (InCourseMarkRule.FindMakeUpProblem(AssessmentKind.ClassTest, today, await book.FindFinalStartAsync(termId, cancellationToken)) is { } problem)
            throw Refuse(problem);
        var ids = await lines.Query().Where(l => l.Registration.StudentId == studentId && l.Offering.AcademicTermId == termId && l.Offering.Status == OfferingStatus.Active).Where(attendance.OnClassList(term))
            .Select(l => l.OfferingId).ToListAsync(cancellationToken);
        return await assessments.Query().AsNoTracking().Include(a => a.Offering).ThenInclude(o => o.CurriculumCourse).ThenInclude(c => c.Course)
            .Where(a => ids.Contains(a.OfferingId) && a.CancelledAt == null && (a.Kind == AssessmentKind.ClassTest || a.Kind == AssessmentKind.MidSemesterTest) && a.HeldOn <= today
                && !marks.Query().Any(m => m.InCourseAssessmentId == a.Id && m.StudentId == studentId && !m.IsAbsent)
                && !makeUps.Query().Any(m => m.OfferingId == a.OfferingId && m.StudentId == studentId && m.Status != MakeUpTestStatus.Refused))
            .OrderBy(a => a.Offering.CurriculumCourse.Course.Code).ThenBy(a => a.HeldOn).ToListAsync(cancellationToken);
    }

    private async Task<(AccessScopeDto Asks, AccessScopeDto Decides)> RequireAnyAsync(CancellationToken cancellationToken)
    {
        var (asks, decides) = (await access.FindScopeAsync(Permissions.MakeUpTestRequest, cancellationToken), await access.FindScopeAsync(Permissions.MakeUpTestApprove, cancellationToken));
        if (asks.DepartmentIds.Count + decides.DepartmentIds.Count == 0)
            await access.RequireAsync(Permissions.MakeUpTestApprove, cancellationToken);
        return (asks, decides);
    }

    private IQueryable<MakeUpTest> Whole() => makeUps.Query().AsNoTracking().Include(m => m.Student).Include(m => m.ApprovalRecord).Include(m => m.DecidedByUser)
        .Include(m => m.InCourseAssessment).ThenInclude(a => a.Offering).ThenInclude(o => o.CurriculumCourse).ThenInclude(c => c.Course)
        .Include(m => m.InCourseAssessment).ThenInclude(a => a.Offering).ThenInclude(o => o.Section).ThenInclude(s => s.Batch).ThenInclude(b => b.Program);

    private async Task<List<MakeUpTestDto>> ToDtosAsync(List<MakeUpTest> rows, AccessScopeDto decides, CancellationToken cancellationToken)
    {
        var (ids, authors) = (rows.ConvertAll(m => m.Id), rows.Select(m => m.CreatedBy).OfType<int>().Distinct().ToList());
        var names = await accounts.Query().Where(a => authors.Contains(a.Id)).ToDictionaryAsync(a => a.Id, a => a.DisplayName, cancellationToken);
        var marked = (await marks.Query().Where(m => m.MakeUpTestId != null && ids.Contains(m.MakeUpTestId.Value)).Select(m => m.MakeUpTestId!.Value).ToListAsync(cancellationToken)).ToHashSet();
        var starts = new Dictionary<int, DateOnly?>();
        foreach (var termId in rows.Select(m => m.InCourseAssessment.Offering.AcademicTermId).Distinct())
            starts[termId] = await book.FindFinalStartAsync(termId, cancellationToken);
        return rows.ConvertAll(m =>
        {
            var offering = m.InCourseAssessment.Offering;
            return new MakeUpTestDto(m.Id, m.StudentId, m.Student.NameEnglish, RoutineBook.NameOf(offering.Section), offering.CurriculumCourse.Course.Code, offering.CurriculumCourse.Title,
                InCourseMarkBook.NameOf(m.InCourseAssessment), m.InCourseAssessment.HeldOn, m.Cause.ToString(), m.EvidenceDocumentId is not null, m.Status.ToString(),
                m.CreatedBy is { } by ? names.GetValueOrDefault(by, "Unknown") : "System", m.CreatedAt, m.DecidedByUser?.DisplayName, m.DecidedAt, m.DecisionReason, m.ApprovalRecord?.ReferenceNo,
                marked.Contains(m.Id), starts[offering.AcademicTermId], m.Status == MakeUpTestStatus.Requested && decides.Covers(DepartmentOf(m)) && m.CreatedBy != currentUser.UserId,
                Convert.ToBase64String(m.RowVersion));
        });
    }

    private static int DepartmentOf(MakeUpTest row) => row.InCourseAssessment.Offering.Section.Batch.Program.DepartmentId;

    private static BusinessRuleException Refuse(string problem) => new(InCourseMarkRule.MakeUpRuleId, problem);

    private static NotFoundException NotFound() => new("This request does not exist. Choose one from the list.");
}
