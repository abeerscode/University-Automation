using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Administration;
using UA.Entities.Examinations;
using UA.Entities.Examinations.Enums;
using UA.Facade.DTO.Common;
using UA.Facade.DTO.Examinations;
using UA.Facade.Implementation.Academics;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Interface.Examinations;
using UA.Facade.Rules.Academics;
using UA.Facade.Rules.Examinations;
using UA.Framework.Common;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Examinations;

/// <summary>FR-EXM-02, BR-30. Members are never overwritten: who leaves is ended with a cause, and the successor is a new row (BR-42).</summary>
internal sealed class ExamCommitteeService(
    IRepository<ExamCommittee> committees, IRepository<ExamCommitteeMember> members, IRepository<ExamDuty> duties, IRepository<Batch> batches, IRepository<AcademicTerm> terms,
    IRepository<ApprovalRecord> records, ExamCommitteeBook book, ExamCourseBook examinations, ExamPeople people, AttendanceBook semesters, IApprovalReferenceService approvals,
    IAccessService access, IClock clock, IUnitOfWork unitOfWork) : IExamCommitteeService
{
    public async Task<CommitteeListDto> SearchAsync(int? termId, int? departmentId, int pageNumber, CancellationToken cancellationToken = default)
    {
        var scope = await access.RequireAsync(Permissions.ExamCommitteeView, cancellationToken);
        var manage = await access.FindScopeAsync(Permissions.ExamCommitteeManage, cancellationToken);
        var (choices, chosen) = await semesters.FindTermsAsync(termId, cancellationToken);
        if (chosen is null)
            return new CommitteeListDto(choices, null, new PagedResult<CommitteeListItemDto>([], 1, ListPaging.PageSize, 0));
        var term = await terms.Query().AsNoTracking().SingleAsync(t => t.Id == chosen.Id, cancellationToken);
        var formed = await committees.Query().AsNoTracking().AsSplitQuery().Include(c => c.Members.Where(m => m.EndedAt == null)).ThenInclude(m => m.Faculty).ThenInclude(f => f!.Employee)
            .Where(c => c.AcademicTermId == term.Id).ToDictionaryAsync(c => c.BatchId, cancellationToken);
        var rows = (await batches.Query().AsNoTracking().Include(b => b.Program).ThenInclude(p => p.Department).Where(b => departmentId == null || b.Program.DepartmentId == departmentId)
                .OrderBy(b => b.Program.Department.Code).ThenBy(b => b.Program.Code).ThenByDescending(b => b.AdmissionYear).ToListAsync(cancellationToken))
            .Where(b => scope.Covers(b.Program.DepartmentId)).Select(b => (Batch: b, At: ExamCommitteeBook.PositionOf(b, term))).Where(b => b.At is not null).ToList();
        var page = ListPaging.PageFor(pageNumber, rows.Count);
        return new CommitteeListDto(choices, chosen, new PagedResult<CommitteeListItemDto>(
        [
            .. rows.Skip((page - 1) * ListPaging.PageSize).Take(ListPaging.PageSize).Select(b =>
            {
                var committee = formed.GetValueOrDefault(b.Batch.Id);
                return new CommitteeListItemDto(b.Batch.Id, b.Batch.Program.Department.Code, b.Batch.Program.Code, b.Batch.AdmissionYear, b.At!.YearNo, b.At.SemesterNo, committee?.Id,
                    committee?.Members.SingleOrDefault(m => m.MemberRole == CommitteeRole.Chairman)?.Faculty!.Employee.NameEnglish, committee?.Members.Count ?? 0,
                    committee is not null && ExamCommitteeRule.IsComplete([.. committee.Members.Select(m => m.MemberRole)]), committee is null && manage.Covers(b.Batch.Program.DepartmentId));
            })
        ], page, ListPaging.PageSize, rows.Count));
    }

    public async Task<IReadOnlyList<OpenOfferingsDto>?> FindMissingAsync(CancellationToken cancellationToken = default)
    {
        var scope = await access.FindScopeAsync(Permissions.ExamCommitteeManage, cancellationToken);
        if (!scope.IsUniversityWide && scope.DepartmentIds.Count == 0)
            return null;
        List<OpenOfferingsDto> open = [];
        var studying = (await batches.Query().AsNoTracking().Include(b => b.Program).ToListAsync(cancellationToken)).Where(b => scope.Covers(b.Program.DepartmentId)).ToList();
        foreach (var term in (await terms.Query().AsNoTracking().Where(t => t.PublishedAt != null).ToListAsync(cancellationToken))
            .Where(t => clock.Today <= AcademicCalendarRule.Semester(t.CalendarYear, t.SemesterNo).End).OrderBy(t => t.CalendarYear).ThenBy(t => t.SemesterNo))
        {
            var formed = await committees.Query().Where(c => c.AcademicTermId == term.Id).Select(c => c.BatchId).ToListAsync(cancellationToken);
            if (studying.Count(b => !formed.Contains(b.Id) && ExamCommitteeBook.PositionOf(b, term) is not null) is > 0 and var count)
                open.Add(new OpenOfferingsDto(term.Id, term.CalendarYear, term.SemesterNo, count));
        }

        return open;
    }

    public async Task<CommitteeDto> GetAsync(int id, CancellationToken cancellationToken = default) =>
        await book.ToDtoAsync(await book.FindAsync(id, cancellationToken), cancellationToken);

    public async Task<CommitteeFormDto> GetFormAsync(int batchId, int termId, CancellationToken cancellationToken = default)
    {
        var (batch, term) = await FindBatchAsync(batchId, termId, cancellationToken);
        var at = ExamCommitteeBook.PositionOf(batch, term)!;
        return new CommitteeFormDto(batchId, termId, term.CalendarYear, term.SemesterNo, batch.Program.Department.Code, batch.Program.Code, batch.AdmissionYear, at.YearNo, at.SemesterNo,
            [.. (await people.ListAsync(cancellationToken)).OrderBy(p => p.DepartmentId == batch.Program.DepartmentId ? 0 : 1).Select(p => p.ToDto())]);
    }

    public async Task<int> FormAsync(FormCommitteeRequest request, CancellationToken cancellationToken = default)
    {
        var (batch, _) = await FindBatchAsync(request.BatchId, request.TermId, cancellationToken);
        var departmentId = batch.Program.DepartmentId;
        List<(CommitteeRole Role, string Key)> seats = [(CommitteeRole.Chairman, request.Chairman), .. request.Internal.Select(key => (CommitteeRole.Internal, key)), (CommitteeRole.External, request.External)];
        if (request.Internal.Count != ExamCommitteeRule.InternalMembers || seats.Exists(s => string.IsNullOrWhiteSpace(s.Key)))
            throw Refuse($"A committee has a chairman, {ExamCommitteeRule.InternalMembers} internal members and 1 external member. Choose a person for every seat.");
        if (seats.DistinctBy(s => s.Key).Count() != seats.Count)
            throw Refuse("The same person has two seats. Choose five different people.");

        ExamCommittee committee = null!;
        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            if (await committees.Query().AnyAsync(c => c.BatchId == request.BatchId && c.AcademicTermId == request.TermId, cancellationToken))
                throw Refuse("This batch has a committee for the semester already. Open it, and replace a member where needed.");
            var approvalId = await RequireApprovalAsync(request.ReferenceNo, departmentId, cancellationToken);
            committee = new ExamCommittee { BatchId = request.BatchId, AcademicTermId = request.TermId, ApprovalRecordId = approvalId };
            foreach (var (role, key) in seats)
                committee.Members.Add(await NewMemberAsync(role, key, departmentId, approvalId, cancellationToken));
            await committees.AddAsync(committee, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken); // the courses need the ID of the committee
            if (await examinations.FindFinalAsync(request.TermId, cancellationToken) is { } exam)
                await examinations.RefreshAsync(committee.Id, committee.BatchId, exam, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }, cancellationToken);
        return committee.Id;
    }

    public async Task<IReadOnlyList<ExamPersonDto>> GetSuccessorsAsync(int committeeId, int memberId, CancellationToken cancellationToken = default)
    {
        var committee = await book.FindAsync(committeeId, cancellationToken);
        var departmentId = committee.Batch.Program.DepartmentId;
        await access.RequireForAsync(Permissions.ExamCommitteeManage, departmentId, cancellationToken);
        var seat = Find(committee, memberId);
        var seated = committee.Members.Where(m => m.EndedAt is null).Select(ExamCommitteeBook.PersonOf).ToList();
        var heads = await people.FindHeadAccountsAsync(departmentId, cancellationToken);
        return [.. (await people.ListAsync(cancellationToken))
            .Where(p => !seated.Contains(p.Id) && ExamCommitteeRule.FindSeatProblem(seat.MemberRole, ToCandidate(p, departmentId, heads), allowsLecturers: true) is null).Select(p => p.ToDto())];
    }

    public Task ReplaceAsync(ReplaceMemberRequest request, CancellationToken cancellationToken = default) => unitOfWork.ExecuteInTransactionAsync(async () =>
    {
        var committee = await book.FindForChangeAsync(request.CommitteeId, request.RowVersion, cancellationToken);
        var departmentId = committee.Batch.Program.DepartmentId;
        await access.RequireForAsync(Permissions.ExamCommitteeManage, departmentId, cancellationToken);
        var old = Find(committee, request.MemberId);
        if (!Enum.TryParse<CommitteeEndCause>(request.Cause, out var cause) || !Enum.IsDefined(cause))
            throw Refuse("The cause is missing. Choose why the member leaves.");
        if (string.IsNullOrWhiteSpace(request.Reason))
            throw Refuse("The reason is missing. Say why the member leaves.");
        if (committee.Members.Any(m => m.EndedAt is null && ExamPeople.KeyOf(ExamCommitteeBook.PersonOf(m)) == request.Person))
            throw Refuse("This person has a seat in the committee already. Choose somebody else.");

        var approvalId = await RequireApprovalAsync(request.ReferenceNo, departmentId, cancellationToken);
        var successor = await NewMemberAsync(old.MemberRole, request.Person, departmentId, approvalId, cancellationToken);
        var person = ExamCommitteeBook.PersonOf(successor);
        var held = await duties.Query().Where(d => d.ExamCommitteeId == committee.Id && d.EndedAt == null
            && (d.DutyType == ExamDutyType.ThirdExaminer || d.DutyType == ExamDutyType.VivaExaminer)).ToListAsync(cancellationToken);
        if (held.Exists(d => d.DutyType == ExamDutyType.ThirdExaminer && new ExamPerson(d.FacultyId, d.ExternalExaminerId) == person))
            throw new BusinessRuleException(ExamDutyRule.ExamineRuleId, "This person is a third examiner of this committee, who cannot be a member. Choose somebody else, or let the chairman of the committee end that duty first.");

        (old.EndedAt, old.EndCause, old.EndReason) = (clock.Now, cause, request.Reason.Trim());
        // Only members mark a viva voce (BR-15), so that work ends with the seat. The other duties do not depend on it.
        foreach (var viva in held.Where(d => d.DutyType == ExamDutyType.VivaExaminer && new ExamPerson(d.FacultyId, d.ExternalExaminerId) == ExamCommitteeBook.PersonOf(old)))
            (viva.EndedAt, viva.EndReason) = (clock.Now, "No longer a member of the committee.");
        await unitOfWork.SaveChangesAsync(cancellationToken); // the unique indexes allow the new row only after the old one has ended

        successor.ExamCommitteeId = committee.Id;
        successor.ReplacesId = old.Id;
        successor.ApprovalRecordId = approvalId;
        await members.AddAsync(successor, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }, cancellationToken);

    /// <summary>The Academic Committee of the department recommends the members; the Chairman records its decision (BR-30, BR-41).</summary>
    private Task<int> RequireApprovalAsync(string referenceNo, int departmentId, CancellationToken cancellationToken) =>
        approvals.RequireAsync(referenceNo, ApprovalTypeCodes.ExaminationCommittee, departmentId, ApprovingBodyCodes.AcademicCommittee, cancellationToken);

    private async Task<ExamCommitteeMember> NewMemberAsync(CommitteeRole role, string key, int departmentId, int approvalId, CancellationToken cancellationToken)
    {
        var person = await people.RequireAsync(key, cancellationToken);
        var subject = await records.Query().Where(r => r.Id == approvalId).Select(r => r.Subject).SingleAsync(cancellationToken);
        var heads = await people.FindHeadAccountsAsync(departmentId, cancellationToken);
        if (ExamCommitteeRule.FindSeatProblem(role, ToCandidate(person, departmentId, heads), ExamCommitteeRule.AllowsLecturers(subject)) is { } problem)
            throw Refuse(problem);
        return new ExamCommitteeMember
        {
            MemberRole = role, FacultyId = person.Id.FacultyId, ExternalExaminerId = person.Id.ExternalExaminerId, Designation = person.Designation, Affiliation = person.Affiliation, AppointedAt = clock.Now
        };
    }

    private static CommitteeCandidate ToCandidate(ExamPersonRow person, int departmentId, List<int> heads) =>
        new(person.Name, person.Designation, person.DepartmentId == departmentId, heads.Contains(person.Account.Id));

    private async Task<(Batch Batch, AcademicTerm Term)> FindBatchAsync(int batchId, int termId, CancellationToken cancellationToken)
    {
        var batch = await batches.Query().AsNoTracking().Include(b => b.Program).ThenInclude(p => p.Department).SingleOrDefaultAsync(b => b.Id == batchId, cancellationToken)
            ?? throw new NotFoundException("This batch does not exist. Choose one from the list.");
        await access.RequireForAsync(Permissions.ExamCommitteeManage, batch.Program.DepartmentId, cancellationToken);
        var term = await terms.Query().AsNoTracking().SingleOrDefaultAsync(t => t.Id == termId && t.PublishedAt != null, cancellationToken)
            ?? throw new NotFoundException("This semester has no published calendar yet. Choose one from the list.");
        return ExamCommitteeBook.PositionOf(batch, term) is null ? throw Refuse("This batch does not study in that semester. Choose another semester.") : (batch, term);
    }

    private static ExamCommitteeMember Find(ExamCommittee committee, int memberId) => committee.Members.SingleOrDefault(m => m.Id == memberId && m.EndedAt is null)
        ?? throw Refuse("This person has left the committee already. Open the committee again.");

    private static BusinessRuleException Refuse(string message) => new(ExamCommitteeRule.RuleId, message);
}
