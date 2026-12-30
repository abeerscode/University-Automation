using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Entities.Faculty;
using UA.Entities.Faculty.Enums;
using UA.Facade.DTO.Common;
using UA.Facade.DTO.Faculty;
using UA.Facade.Implementation.Common;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Interface.Faculty;
using UA.Facade.Rules.Administration;
using UA.Facade.Rules.Common;
using UA.Facade.Rules.Faculty;
using UA.Framework.Common;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;
using FacultyMember = UA.Entities.Faculty.Faculty;

namespace UA.Facade.Implementation.Faculty;

/// <summary>
/// FR-FAC-01 to FR-FAC-04. The employee row carries the RowVersion of the whole profile: every change writes it, so that two
/// changes at the same moment conflict (SR-12).
/// </summary>
/// <remarks>
/// Who changes what (FAC1): a post by those who keep that kind of profile where the post is; the reference, names, photo and
/// status by those who may change every post the person holds, so for a person with two posts by the Registrar.
/// </remarks>
internal sealed class EmployeeService(
    IRepository<Employee> employees, IRepository<EmployeeStatusHistory> history, IRepository<FacultyMember> teachers,
    IRepository<FacultyQualification> qualifications, IRepository<Staff> staff, IRepository<Office> offices,
    IRepository<ExternalExaminer> externals, IRepository<UserAccount> accounts, IRepository<UserRole> userRoles,
    IRepository<Department> departments, IReferenceDataService reference, IApprovalReferenceService approvals,
    IDocumentService documents, IAccessService access, ICurrentUser currentUser, IClock clock, IUnitOfWork unitOfWork) : IEmployeeService
{
    private const string FacultyRule = "FR-FAC-01";
    private const string ReferenceRule = "FR-FAC-03";
    private const string StaffRule = "FR-FAC-04";
    private const int MaxAccounts = 20;
    private const int FirstYear = 1950; // CK_FacultyQualification_AwardedYear

    private static IQueryable<Employee> Sort(IQueryable<Employee> query, SortOrder? sort) => sort?.Column switch
    {
        EmployeeSort.Name => query.SortBy(e => e.NameEnglish, sort).ThenBy(e => e.Id),
        EmployeeSort.Reference => query.SortBy(e => e.EmployeeReference, sort),
        EmployeeSort.Status => query.SortBy(e => e.Status, sort).ThenBy(e => e.NameEnglish).ThenBy(e => e.Id),
        _ => query.OrderBy(e => e.NameEnglish).ThenBy(e => e.Id)
    };

    public async Task<PagedResult<EmployeeListItemDto>> SearchAsync(EmployeeSearchRequest request, CancellationToken cancellationToken = default)
    {
        var scope = await access.RequireAsync(Permissions.ProfileView, cancellationToken);
        var teaching = teachers.Query().Where(t => t.IsActive);
        var working = staff.Query().Where(s => s.IsActive);
        var query = employees.Query().AsNoTracking();
        if (!scope.IsUniversityWide)
        {
            var own = scope.DepartmentIds.ToList();
            query = query.Where(e => teaching.Any(t => t.EmployeeId == e.Id && own.Contains(t.DepartmentId))
                || working.Any(s => s.EmployeeId == e.Id && s.DepartmentId != null && own.Contains(s.DepartmentId.Value)));
        }

        if (Clean(request.Text) is { } text)
            query = query.Where(e => e.NameEnglish.Contains(text) || e.NameBangla!.Contains(text) || e.EmployeeReference.Contains(text));
        if (request.Post == "Teacher")
            query = query.Where(e => teaching.Any(t => t.EmployeeId == e.Id));
        else if (request.Post == "Staff")
            query = query.Where(e => working.Any(s => s.EmployeeId == e.Id));
        if (request.DepartmentId is { } departmentId)
            query = query.Where(e => teaching.Any(t => t.EmployeeId == e.Id && t.DepartmentId == departmentId)
                || working.Any(s => s.EmployeeId == e.Id && s.DepartmentId == departmentId));
        if (Find<FacultyType>(request.FacultyType) is { } type)
            query = query.Where(e => teaching.Any(t => t.EmployeeId == e.Id && t.FacultyType == type));
        if (Find<EmployeeStatus>(request.Status) is { } status)
            query = query.Where(e => e.Status == status);

        var total = await query.CountAsync(cancellationToken);
        var page = ListPaging.PageFor(request.PageNumber, total);
        var rows = await Sort(query, request.Sort)
            .Skip((page - 1) * ListPaging.PageSize).Take(ListPaging.PageSize)
            .Select(e => new { e.Id, e.EmployeeReference, e.NameEnglish, e.Status }).ToListAsync(cancellationToken);

        var ids = rows.Select(e => e.Id).ToList();
        var teacherPosts = (await teaching.AsNoTracking().Where(t => ids.Contains(t.EmployeeId))
            .Select(t => new { t.EmployeeId, t.Designation, t.FacultyType, t.DepartmentId, t.Department.Code }).ToListAsync(cancellationToken))
            .ToDictionary(t => t.EmployeeId);
        var staffPosts = (await working.AsNoTracking().Where(s => ids.Contains(s.EmployeeId))
            .Select(s => new { s.EmployeeId, s.Designation, s.DepartmentId, Code = s.Department != null ? s.Department.Code : s.Office!.Code })
            .ToListAsync(cancellationToken)).ToDictionary(s => s.EmployeeId);
        var facultyScope = await access.FindScopeAsync(Permissions.FacultyManage, cancellationToken);
        var staffScope = await access.FindScopeAsync(Permissions.StaffManage, cancellationToken);
        return new PagedResult<EmployeeListItemDto>(
            [.. rows.Select(e =>
            {
                var teacher = teacherPosts.GetValueOrDefault(e.Id);
                var post = staffPosts.GetValueOrDefault(e.Id);
                return new EmployeeListItemDto(e.Id, e.EmployeeReference, e.NameEnglish, teacher?.Designation.ToString(),
                    teacher?.FacultyType.ToString(), post?.Designation,
                    [.. new[] { teacher?.Code, post?.Code }.OfType<string>().Distinct()], e.Status.ToString(),
                    (teacher is null || facultyScope.Covers(teacher.DepartmentId)) && (post is null || staffScope.Covers(post.DepartmentId)));
            })],
            page, ListPaging.PageSize, total);
    }

    public async Task<EmployeeDto> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        var employee = await employees.Query().AsNoTracking().SingleOrDefaultAsync(e => e.Id == id, cancellationToken) ?? throw NotFound();
        await RequireVisibleAsync(employee, await LoadPostsAsync(id, cancellationToken), cancellationToken);
        return await ToDtoAsync(employee, cancellationToken);
    }

    public async Task<EmployeeDto?> GetOwnAsync(CancellationToken cancellationToken = default)
    {
        if (currentUser.UserId is not { } userId)
            return null;
        var employee = await employees.Query().AsNoTracking().SingleOrDefaultAsync(e => e.UserAccountId == userId, cancellationToken);
        return employee is null ? null : await ToDtoAsync(employee, cancellationToken);
    }

    public async Task<EmployeeChoicesDto> GetChoicesAsync(CancellationToken cancellationToken = default)
    {
        var view = await access.RequireAsync(Permissions.ProfileView, cancellationToken);
        var teaching = await access.FindScopeAsync(Permissions.FacultyManage, cancellationToken);
        var working = await access.FindScopeAsync(Permissions.StaffManage, cancellationToken);
        var all = await reference.GetDepartmentsAsync(cancellationToken);
        List<OfficeChoiceDto> officeRows = working.IsUniversityWide
            ? await offices.Query().AsNoTracking().Where(o => o.IsActive).OrderBy(o => o.Name)
                .Select(o => new OfficeChoiceDto(o.Id, o.Code, o.Name)).ToListAsync(cancellationToken)
            : [];
        return new EmployeeChoicesDto(
            [.. all.Where(d => teaching.Covers(d.Id))], [.. all.Where(d => working.Covers(d.Id))], officeRows, [.. all.Where(d => view.Covers(d.Id))]);
    }

    public async Task<IReadOnlyList<AccountChoiceDto>> FindAccountsAsync(string? text, CancellationToken cancellationToken = default)
    {
        await RequireKeeperAsync(cancellationToken);
        if (Clean(text) is not { } part)
            return [];
        return await FreeAccounts().AsNoTracking().Where(a => a.UserName.Contains(part) || a.DisplayName.Contains(part))
            .OrderBy(a => a.DisplayName).ThenBy(a => a.Id).Take(MaxAccounts)
            .Select(a => new AccountChoiceDto(a.Id, a.UserName, a.DisplayName)).ToListAsync(cancellationToken);
    }

    public async Task<AccountChoiceDto> GetAccountAsync(int accountId, CancellationToken cancellationToken = default)
    {
        await RequireKeeperAsync(cancellationToken);
        var account = await RequireFreeAccountAsync(accountId, cancellationToken);
        return new AccountChoiceDto(account.Id, account.UserName, account.DisplayName);
    }

    public async Task<int> CreateAsync(CreateEmployeeRequest request, CancellationToken cancellationToken = default)
    {
        if (request.Teacher is null == request.Staff is null)
            throw new BusinessRuleException(StaffRule, "A new profile starts with one post: as a teacher or as a staff member. Add the other post later.");
        if (request.Teacher is { } teaching)
            await access.RequireForAsync(Permissions.FacultyManage, teaching.DepartmentId, cancellationToken);
        else
            await access.RequireForAsync(Permissions.StaffManage, request.Staff!.DepartmentId, cancellationToken);
        RequireOther(request.AccountId);

        var account = await RequireFreeAccountAsync(request.AccountId, cancellationToken);
        var employee = new Employee { UserAccountId = account.Id, Status = EmployeeStatus.Active };
        await SetIdentityAsync(employee, account, request.EmployeeReference, request.NameEnglish, request.NameBangla, request.Teacher is not null,
            cancellationToken);
        employee.StatusHistory.Add(new EmployeeStatusHistory { NewStatus = EmployeeStatus.Active, EffectiveDate = clock.Today });
        if (request.Teacher is not null)
        {
            var teacher = new FacultyMember { Employee = employee };
            await SetTeacherAsync(teacher, request.Teacher, cancellationToken);
            await employees.AddAsync(employee, cancellationToken);
            await teachers.AddAsync(teacher, cancellationToken);
        }
        else
        {
            var post = new Staff { Employee = employee };
            await SetStaffAsync(post, request.Staff!, cancellationToken);
            await employees.AddAsync(employee, cancellationToken);
            await staff.AddAsync(post, cancellationToken);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return employee.Id;
    }

    public async Task UpdateAsync(UpdateEmployeeRequest request, CancellationToken cancellationToken = default)
    {
        var employee = await LoadForChangeAsync(request.Id, request.RowVersion, cancellationToken);
        var posts = await LoadPostsAsync(employee.Id, cancellationToken);
        await RequireWholeProfileAsync(posts, cancellationToken);
        var account = await accounts.Query().SingleAsync(a => a.Id == employee.UserAccountId, cancellationToken);
        await SetIdentityAsync(employee, account, request.EmployeeReference, request.NameEnglish, request.NameBangla,
            posts.Teacher is { IsActive: true }, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task SaveTeacherPostAsync(int id, string rowVersion, TeacherPostRequest post, CancellationToken cancellationToken = default)
    {
        var employee = await LoadForChangeAsync(id, rowVersion, cancellationToken);
        var posts = await LoadPostsAsync(id, cancellationToken);
        await RequireVisibleAsync(employee, posts, cancellationToken);
        if (posts.Teacher is not null)
            await access.RequireForAsync(Permissions.FacultyManage, posts.Teacher.DepartmentId, cancellationToken);
        await access.RequireForAsync(Permissions.FacultyManage, post.DepartmentId, cancellationToken);

        var teacher = posts.Teacher ?? new FacultyMember { EmployeeId = id };
        var isActive = posts.Teacher is null || post.IsActive;
        if (posts.Teacher is null || teacher.DepartmentId != post.DepartmentId || teacher.Designation.ToString() != post.Designation
            || teacher.FacultyType.ToString() != post.FacultyType || teacher.IsActive != isActive)
            RequireOther(employee.UserAccountId);
        if (isActive && string.IsNullOrWhiteSpace(employee.NameBangla))
            throw new BusinessRuleException(FacultyRule, "A teacher needs a name in Bangla. Enter it under Edit names and reference first.");
        if (!isActive && posts.Staff is not { IsActive: true })
            throw LastPost();

        await SetTeacherAsync(teacher, post, cancellationToken);
        teacher.IsActive = isActive;
        if (posts.Teacher is null)
            await teachers.AddAsync(teacher, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task SaveStaffPostAsync(int id, string rowVersion, StaffPostRequest post, CancellationToken cancellationToken = default)
    {
        var employee = await LoadForChangeAsync(id, rowVersion, cancellationToken);
        var posts = await LoadPostsAsync(id, cancellationToken);
        await RequireVisibleAsync(employee, posts, cancellationToken);
        if (posts.Staff is not null)
            await access.RequireForAsync(Permissions.StaffManage, posts.Staff.DepartmentId, cancellationToken);
        await access.RequireForAsync(Permissions.StaffManage, post.DepartmentId, cancellationToken);
        RequireOther(employee.UserAccountId);
        var isActive = posts.Staff is null || post.IsActive;
        if (!isActive && posts.Teacher is not { IsActive: true })
            throw LastPost();

        var row = posts.Staff ?? new Staff { EmployeeId = id };
        await SetStaffAsync(row, post, cancellationToken);
        row.IsActive = isActive;
        if (posts.Staff is null)
            await staff.AddAsync(row, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task SaveQualificationAsync(SaveQualificationRequest request, CancellationToken cancellationToken = default)
    {
        var employee = await LoadForChangeAsync(request.EmployeeId, request.RowVersion, cancellationToken);
        var posts = await LoadPostsAsync(employee.Id, cancellationToken);
        await RequireVisibleAsync(employee, posts, cancellationToken);
        var teacher = posts.Teacher ?? throw new BusinessRuleException(FacultyRule, "Only teachers have qualifications here. Add the post as a teacher first.");
        await access.RequireForAsync(Permissions.FacultyManage, teacher.DepartmentId, cancellationToken);

        var degree = Text(request.Degree, 100, FacultyRule, "degree");
        var institution = Text(request.Institution, 200, FacultyRule, "institution");
        var subject = OptionalText(request.Subject, 200, FacultyRule, "subject");
        if (request.AwardedYear is { } year && (year < FirstYear || year > clock.Today.Year))
            throw new BusinessRuleException(FacultyRule, $"The year of the degree must be from {FirstYear} to {clock.Today.Year}. Correct it, or leave it empty.");
        if (await qualifications.Query().AnyAsync(q => q.FacultyId == teacher.Id && q.Id != request.QualificationId
                && q.Degree == degree && q.Institution == institution && q.Subject == subject, cancellationToken))
            throw new BusinessRuleException(FacultyRule, "This degree is in the list already, perhaps as a line that is not shown. Change that line.");

        FacultyQualification line;
        if (request.QualificationId is { } lineId)
        {
            line = await qualifications.Query().SingleOrDefaultAsync(q => q.Id == lineId && q.FacultyId == teacher.Id, cancellationToken)
                ?? throw new NotFoundException("This qualification does not exist. Open the profile again.");
            line.IsActive = request.IsActive;
        }
        else
        {
            line = new FacultyQualification { FacultyId = teacher.Id };
            await qualifications.AddAsync(line, cancellationToken);
        }

        line.Degree = degree;
        line.Subject = subject;
        line.Institution = institution;
        line.AwardedYear = (short?)request.AwardedYear;
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task ChangeStatusAsync(ChangeStatusRequest request, CancellationToken cancellationToken = default)
    {
        var (employee, posts, rows) = await LoadForStatusAsync(request.EmployeeId, request.RowVersion, cancellationToken);
        var status = Find<EmployeeStatus>(request.Status)
            ?? throw new BusinessRuleException(EmployeeStatusRule.RuleId, "This status does not exist. Choose one from the list.");
        var reason = OptionalText(request.Reason, 500, EmployeeStatusRule.RuleId, "reason");
        if (EmployeeStatusRule.FindChangeProblem(rows, status, request.EffectiveDate, reason, clock.Today) is { } problem)
            throw new BusinessRuleException(EmployeeStatusRule.RuleId, problem);

        int? orderId = Clean(request.OrderReferenceNo) is { } referenceNo
            ? await approvals.RequireAsync(referenceNo, ApprovalTypeCodes.OtherOrder, posts.DepartmentId, cancellationToken: cancellationToken)
            : null;
        await history.AddAsync(new EmployeeStatusHistory
        {
            EmployeeId = employee.Id, OldStatus = employee.Status, NewStatus = status, EffectiveDate = request.EffectiveDate, Reason = reason,
            ApprovalRecordId = orderId
        }, cancellationToken);
        employee.Status = status;
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task CorrectStatusDateAsync(CorrectStatusDateRequest request, CancellationToken cancellationToken = default)
    {
        var (employee, _, rows) = await LoadForStatusAsync(request.EmployeeId, request.RowVersion, cancellationToken);
        var wrong = rows.SingleOrDefault(r => r.Id == request.EntryId)
            ?? throw new NotFoundException("This entry does not exist. Open the profile again.");
        var reason = OptionalText(request.Reason, 500, EmployeeStatusRule.RuleId, "reason");
        if (EmployeeStatusRule.FindCorrectionProblem(rows, wrong, request.EffectiveDate, reason, clock.Today) is { } problem)
            throw new BusinessRuleException(EmployeeStatusRule.RuleId, problem);

        await history.AddAsync(new EmployeeStatusHistory
        {
            EmployeeId = employee.Id, OldStatus = wrong.OldStatus, NewStatus = wrong.NewStatus, EffectiveDate = request.EffectiveDate,
            Reason = reason, ApprovalRecordId = wrong.ApprovalRecordId, CorrectsId = wrong.Id
        }, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task SavePhotoAsync(int id, string rowVersion, FileUpload photo, CancellationToken cancellationToken = default)
    {
        var employee = await LoadForChangeAsync(id, rowVersion, cancellationToken);
        await RequireWholeProfileAsync(await LoadPostsAsync(id, cancellationToken), cancellationToken);
        await documents.SaveWithAsync(photo, DocumentCategoryCodes.Photo, async document =>
        {
            employee.PhotoDocument = document;
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }, cancellationToken);
    }

    public async Task<FileDownload> OpenPhotoAsync(int id, CancellationToken cancellationToken = default)
    {
        var employee = await employees.Query().AsNoTracking().SingleOrDefaultAsync(e => e.Id == id, cancellationToken) ?? throw NotFound();
        await RequireVisibleAsync(employee, await LoadPostsAsync(id, cancellationToken), cancellationToken);
        return await documents.OpenAsync(employee.PhotoDocumentId ?? throw new NotFoundException("This profile has no photo yet."),
            $"Photo of {employee.NameEnglish} ({employee.EmployeeReference})", cancellationToken);
    }

    /// <summary>The posts of one person. A person who gave up a post keeps the row.</summary>
    private sealed record Posts(FacultyMember? Teacher, Staff? Staff)
    {
        /// <summary>The department of the person, for the scope of a paper order; null for office staff.</summary>
        public int? DepartmentId => Teacher is { IsActive: true } ? Teacher.DepartmentId : Staff?.DepartmentId;
    }

    private async Task<Posts> LoadPostsAsync(int employeeId, CancellationToken cancellationToken) => new(
        await teachers.Query().SingleOrDefaultAsync(t => t.EmployeeId == employeeId, cancellationToken),
        await staff.Query().SingleOrDefaultAsync(s => s.EmployeeId == employeeId, cancellationToken));

    /// <summary>The tracked row, marked as changed so that its RowVersion moves with every change of the profile.</summary>
    private async Task<Employee> LoadForChangeAsync(int id, string rowVersion, CancellationToken cancellationToken)
    {
        var employee = await employees.Query().SingleOrDefaultAsync(e => e.Id == id, cancellationToken) ?? throw NotFound();
        if (Convert.ToBase64String(employee.RowVersion) != rowVersion)
            throw new ConcurrencyException();
        employees.Update(employee);
        return employee;
    }

    private async Task<(Employee Employee, Posts Posts, List<EmployeeStatusHistory> Rows)> LoadForStatusAsync(
        int id, string rowVersion, CancellationToken cancellationToken)
    {
        var employee = await LoadForChangeAsync(id, rowVersion, cancellationToken);
        var posts = await LoadPostsAsync(id, cancellationToken);
        await RequireWholeProfileAsync(posts, cancellationToken);
        RequireOther(employee.UserAccountId);
        return (employee, posts, await history.Query().AsNoTracking().Where(h => h.EmployeeId == id).ToListAsync(cancellationToken));
    }

    /// <summary>SR-04: the own profile, or one with a post in the user's scope.</summary>
    private async Task RequireVisibleAsync(Employee employee, Posts posts, CancellationToken cancellationToken)
    {
        if (employee.UserAccountId == currentUser.UserId)
            return;
        var scope = await access.RequireAsync(Permissions.ProfileView, cancellationToken);
        if (!scope.IsUniversityWide && !(posts.Teacher is { IsActive: true } teacher && scope.Covers(teacher.DepartmentId))
            && !(posts.Staff is { IsActive: true } post && scope.Covers(post.DepartmentId)))
            throw new AccessDeniedException("This person has no post in a department of your roles.");
    }

    /// <summary>What belongs to the person and not to one post needs the right to change every post the person holds.</summary>
    private async Task RequireWholeProfileAsync(Posts posts, CancellationToken cancellationToken)
    {
        if (posts.Teacher is { IsActive: true })
            await access.RequireForAsync(Permissions.FacultyManage, posts.Teacher.DepartmentId, cancellationToken);
        if (posts.Staff is { IsActive: true })
            await access.RequireForAsync(Permissions.StaffManage, posts.Staff.DepartmentId, cancellationToken);
    }

    private async Task RequireKeeperAsync(CancellationToken cancellationToken)
    {
        if (!await access.IsAllowedAsync([Permissions.FacultyManage, Permissions.StaffManage], cancellationToken))
            throw new AccessDeniedException("No role of the user keeps profiles.");
    }

    /// <summary>BR-43.</summary>
    private void RequireOther(int accountId)
    {
        if (SeparationOfDuties.FindOwnPostProblem(currentUser.UserId, accountId) is { } problem)
            throw new BusinessRuleException(SeparationOfDuties.RuleId, problem);
    }

    /// <summary>Active accounts without a profile. Applicants and students are left out: they are not employed.</summary>
    private IQueryable<UserAccount> FreeAccounts()
    {
        var taken = employees.Query().Select(e => e.UserAccountId);
        var external = externals.Query().Select(e => e.UserAccountId);
        var notEmployed = userRoles.Query().Where(RoleInForce.On(clock.Today))
            .Where(r => r.Role.Code == Roles.Applicant || r.Role.Code == Roles.Student).Select(r => r.UserAccountId);
        return accounts.Query().Where(a => a.Status == UserAccountStatus.Active
            && !taken.Contains(a.Id) && !external.Contains(a.Id) && !notEmployed.Contains(a.Id));
    }

    private async Task<UserAccount> RequireFreeAccountAsync(int accountId, CancellationToken cancellationToken) =>
        await FreeAccounts().SingleOrDefaultAsync(a => a.Id == accountId, cancellationToken)
        ?? throw new BusinessRuleException(ReferenceRule,
            "This account cannot get a profile: it has one already, is not active, or belongs to an applicant or student. Search for the account again.");

    private async Task SetIdentityAsync(Employee employee, UserAccount account, string employeeReference, string nameEnglish, string? nameBangla,
        bool isTeacher, CancellationToken cancellationToken)
    {
        var number = Text(employeeReference, 30, ReferenceRule, "employee reference");
        if (await employees.Query().AnyAsync(e => e.Id != employee.Id && e.EmployeeReference == number, cancellationToken))
            throw new BusinessRuleException(ReferenceRule, $"The employee reference {number} belongs to another person. Check the number.");
        var rule = isTeacher ? FacultyRule : StaffRule;
        var name = Text(nameEnglish, 200, rule, "name in English");
        var bangla = OptionalText(nameBangla, 200, rule, "name in Bangla");
        if (isTeacher && bangla is null)
            throw new BusinessRuleException(rule, "A teacher needs a name in Bangla. Enter it.");

        employee.EmployeeReference = number;
        employee.NameEnglish = name;
        employee.NameBangla = bangla;
        account.DisplayName = name; // SEC1, open point 3
    }

    private async Task SetTeacherAsync(FacultyMember teacher, TeacherPostRequest post, CancellationToken cancellationToken)
    {
        if (teacher.DepartmentId != post.DepartmentId)
            await RequireDepartmentAsync(post.DepartmentId, cancellationToken);
        teacher.DepartmentId = post.DepartmentId;
        teacher.Designation = Find<Designation>(post.Designation)
            ?? throw new BusinessRuleException(FacultyRule, "This designation does not exist. Choose one from the list.");
        teacher.FacultyType = Find<FacultyType>(post.FacultyType)
            ?? throw new BusinessRuleException("FR-FAC-02", "This faculty type does not exist. Choose full-time, part-time or guest.");
        teacher.Specialisation = OptionalText(post.Specialisation, 500, FacultyRule, "specialisation");
    }

    private async Task SetStaffAsync(Staff row, StaffPostRequest post, CancellationToken cancellationToken)
    {
        if (post.DepartmentId is null == post.OfficeId is null)
            throw new BusinessRuleException(StaffRule, "A staff member works in a department or in an office. Choose one of them.");
        if (post.DepartmentId is { } departmentId && row.DepartmentId != departmentId)
            await RequireDepartmentAsync(departmentId, cancellationToken);
        if (post.OfficeId is { } officeId && row.OfficeId != officeId
            && !await offices.Query().AnyAsync(o => o.Id == officeId && o.IsActive, cancellationToken))
            throw new NotFoundException("This office does not exist or is not in use. Choose one from the list.");
        row.Designation = Text(post.Designation, 100, StaffRule, "designation");
        row.DepartmentId = post.DepartmentId;
        row.OfficeId = post.OfficeId;
    }

    private async Task RequireDepartmentAsync(int id, CancellationToken cancellationToken)
    {
        if (!await departments.Query().AnyAsync(d => d.Id == id && d.IsActive, cancellationToken))
            throw new NotFoundException("This department does not exist or is not active. Choose one from the list.");
    }

    private async Task<EmployeeDto> ToDtoAsync(Employee employee, CancellationToken cancellationToken)
    {
        var teacher = await teachers.Query().AsNoTracking().Include(t => t.Department).Include(t => t.Qualifications)
            .SingleOrDefaultAsync(t => t.EmployeeId == employee.Id, cancellationToken);
        var post = await staff.Query().AsNoTracking().Include(s => s.Department).Include(s => s.Office)
            .SingleOrDefaultAsync(s => s.EmployeeId == employee.Id, cancellationToken);
        var contact = await accounts.Query().AsNoTracking().Where(a => a.Id == employee.UserAccountId)
            .Select(a => new { a.Email, a.MobileNumber }).SingleAsync(cancellationToken);
        var rows = await history.Query().AsNoTracking().Include(h => h.ApprovalRecord).Where(h => h.EmployeeId == employee.Id)
            .ToListAsync(cancellationToken);
        var writerIds = rows.Select(r => r.CreatedBy).OfType<int>().Distinct().ToList();
        var writers = await accounts.Query().AsNoTracking().Where(a => writerIds.Contains(a.Id)).Select(a => new { a.Id, a.DisplayName })
            .ToDictionaryAsync(a => a.Id, a => a.DisplayName, cancellationToken);

        var facultyScope = await access.FindScopeAsync(Permissions.FacultyManage, cancellationToken);
        var staffScope = await access.FindScopeAsync(Permissions.StaffManage, cancellationToken);
        var isOwn = employee.UserAccountId == currentUser.UserId;
        var mayTeaching = teacher is null ? facultyScope.IsUniversityWide || facultyScope.DepartmentIds.Count > 0 : facultyScope.Covers(teacher.DepartmentId);
        var mayStaffPost = post is null ? staffScope.IsUniversityWide || staffScope.DepartmentIds.Count > 0 : staffScope.Covers(post.DepartmentId);
        var mayAll = (teacher is not { IsActive: true } || mayTeaching) && (post is not { IsActive: true } || mayStaffPost);
        var rights = new EmployeeRightsDto(isOwn, mayAll, mayTeaching, mayStaffPost && !isOwn, mayAll && !isOwn);

        var standing = EmployeeStatusRule.Standing(rows).Select(r => r.Id).ToHashSet();
        return new EmployeeDto(
            employee.Id, Convert.ToBase64String(employee.RowVersion), employee.EmployeeReference, employee.NameEnglish, employee.NameBangla,
            contact.Email, contact.MobileNumber, employee.PhotoDocumentId is not null, employee.Status.ToString(),
            teacher is null ? null : new TeacherPostDto(
                teacher.DepartmentId, teacher.Department.Name, teacher.Designation.ToString(), teacher.FacultyType.ToString(),
                teacher.Specialisation, teacher.IsActive, TeacherAccess.IsLimited(teacher.FacultyType),
                [.. teacher.Qualifications.Where(q => q.IsActive || mayTeaching)
                    .OrderByDescending(q => q.IsActive).ThenByDescending(q => q.AwardedYear).ThenByDescending(q => q.Id)
                    .Select(q => new QualificationDto(q.Id, q.Degree, q.Subject, q.Institution, q.AwardedYear, q.IsActive))]),
            post is null ? null : new StaffPostDto(
                post.Designation, post.DepartmentId, post.Department?.Name, post.OfficeId, post.Office?.Name, post.IsActive),
            [.. rows.OrderByDescending(r => r.EffectiveDate).ThenByDescending(r => r.Id).Select(r => new StatusEntryDto(
                r.Id, r.OldStatus?.ToString(), r.NewStatus.ToString(), r.EffectiveDate, isOwn || mayAll ? r.Reason : null,
                r.ApprovalRecord?.ReferenceNo, r.CreatedBy is { } writer ? writers.GetValueOrDefault(writer, "System") : "System", r.CreatedAt,
                !standing.Contains(r.Id)))],
            rights);
    }

    private static T? Find<T>(string? text)
        where T : struct, Enum => Enum.TryParse<T>(text, out var value) && Enum.IsDefined(value) ? value : null;

    private static string Text(string text, int max, string rule, string what) => OptionalText(text, max, rule, what)
        ?? throw new BusinessRuleException(rule, $"The {what} is missing. Enter it.");

    private static string? OptionalText(string? text, int max, string rule, string what)
    {
        var clean = Clean(text);
        return clean?.Length > max ? throw new BusinessRuleException(rule, $"The {what} is too long. Use at most {max} characters.") : clean;
    }

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    private static NotFoundException NotFound() => new("This profile does not exist. Search for the person in the list.");

    private static BusinessRuleException LastPost() => new(StaffRule,
        "This is the only post of the person, so it cannot end here. When the person leaves the university, change the status to Left.");
}
