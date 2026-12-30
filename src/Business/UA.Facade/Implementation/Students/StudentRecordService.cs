using System.Globalization;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Entities.Students;
using UA.Entities.Students.Enums;
using UA.Facade.DTO.Administration;
using UA.Facade.DTO.Common;
using UA.Facade.DTO.Students;
using UA.Facade.Implementation.Common;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Interface.Integration;
using UA.Facade.Interface.Students;
using UA.Facade.Rules.Administration;
using UA.Facade.Rules.Common;
using UA.Facade.Rules.Students;
using UA.Framework.Common;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Students;

/// <summary>
/// FR-STU-01, FR-STU-02 and FR-STU-17. The row of the student carries the RowVersion of the whole record: every change writes it, so
/// that two changes at the same moment conflict (SR-12).
/// </summary>
internal sealed class StudentRecordService(
    IRepository<Student> students, IRepository<StudentStatusHistory> statuses, IRepository<StudentPlacement> placements,
    IRepository<StudentPriorExam> exams, IRepository<StudentPriorExamSubject> subjects, IRepository<StudentDocument> files, IRepository<StudentRecordChange> changes,
    IRepository<UserAccount> accounts, IRepository<Batch> batches, IRepository<Section> sections, IReferenceDataService reference,
    IConfigurationParameterService parameters, StudentRecordApproval approval, IDocumentService documents, IPersonalDataCipher cipher,
    IAuditLogWriter auditLog, IRepository<AuditEntry> auditEntries, Exporter exporter, IAccessService access, IClock clock, IUnitOfWork unitOfWork) : IStudentRecordService
{
    private const string RuleId = "FR-STU-01";
    private const string Table = "stu.Student";

    public async Task<PagedResult<StudentListItemDto>> SearchAsync(StudentSearchRequest request, CancellationToken cancellationToken = default)
    {
        var query = await FilterAsync(request, await access.RequireAsync(Permissions.StudentView, cancellationToken), cancellationToken);
        var total = await query.CountAsync(cancellationToken);
        var page = ListPaging.PageFor(request.PageNumber, total);
        var edit = await access.FindScopeAsync(Permissions.StudentEdit, cancellationToken);
        var see = await access.FindScopeAsync(Permissions.StudentPersonalDataView, cancellationToken); // the forms show the personal data
        var change = await access.FindScopeAsync(Permissions.StudentStatusChange, Roles.Registrar, cancellationToken);
        var move = await access.FindScopeAsync(Permissions.StudentSectionChange, Roles.DepartmentCoordinator, cancellationToken);
        var items = await ToItemsAsync(Sort(query, request.Sort).Skip((page - 1) * ListPaging.PageSize).Take(ListPaging.PageSize),
            mayEdit: id => edit.Covers(id) && see.Covers(id), mayChangeStatus: id => change.Covers(id), mayMove: id => move.Covers(id), cancellationToken);
        return new PagedResult<StudentListItemDto>(items, page, ListPaging.PageSize, total);
    }

    public async Task<FileDownload> ExportAsync(StudentSearchRequest request, ExportFormat format, CancellationToken cancellationToken = default)
    {
        await access.RequireAsync(Permissions.StudentView, cancellationToken);
        var scope = await access.RequireAsync(Permissions.StudentExport, cancellationToken);
        var query = await FilterAsync(request, scope, cancellationToken);
        await exporter.CheckAsync(Permissions.StudentExport, request.DepartmentId ?? (scope.IsUniversityWide ? null : scope.DepartmentIds.Cast<int?>().FirstOrDefault()), format,
            await query.CountAsync(cancellationToken), cancellationToken);

        var items = await ToItemsAsync(query.OrderBy(s => s.StudentId), mayEdit: _ => false, mayChangeStatus: _ => false, mayMove: _ => false, cancellationToken);
        var filters = await FiltersInWordsAsync(request, scope, cancellationToken);
        var table = new ExportTable("Students", "students", [filters, exporter.ExportedOn()],
            [
                new ExportColumn("Student ID"), new ExportColumn("Name"), new ExportColumn("Program"), new ExportColumn("Batch"), new ExportColumn("Section"),
                new ExportColumn("Year-semester"), new ExportColumn("Status"), new ExportColumn("Expected return")
            ],
            [
                .. items.Select(s => (IReadOnlyList<object?>)
                    [s.StudentId, s.Name, s.Program, s.Batch.ToString(CultureInfo.InvariantCulture), s.Section, s.YearSemester, s.Status, s.ExpectedReturn])
            ]);
        return await exporter.WriteAsync(table, format, ModuleCodes.Students, ReportCodes.Students, filters, hasPersonalData: true, cancellationToken);
    }

    public async Task<StudentFilterChoicesDto> GetChoicesAsync(CancellationToken cancellationToken = default)
    {
        var scope = await access.RequireAsync(Permissions.StudentView, cancellationToken);
        var own = scope.DepartmentIds.ToList();
        var departments = await reference.GetDepartmentsAsync(cancellationToken);
        var years = await batches.Query().Where(b => b.ArchivedAt == null && (scope.IsUniversityWide || own.Contains(b.Program.DepartmentId)))
            .Select(b => (int)b.AdmissionYear).Distinct().OrderByDescending(y => y).ToListAsync(cancellationToken);
        var names = await sections.Query().Where(s => s.Batch.ArchivedAt == null && (scope.IsUniversityWide || own.Contains(s.Batch.Program.DepartmentId)))
            .Select(s => s.Name).Distinct().OrderBy(n => n).ToListAsync(cancellationToken);
        return new StudentFilterChoicesDto([.. departments.Where(d => scope.Covers(d.Id))], years, names,
            Reaches(await access.FindScopeAsync(Permissions.StudentPersonalDataView, cancellationToken)),
            Reaches(await access.FindScopeAsync(Permissions.StudentExport, cancellationToken)));

        static bool Reaches(AccessScopeDto scope) => scope.IsUniversityWide || scope.DepartmentIds.Count > 0;
    }

    public async Task<StudentDto> GetAsync(string studentId, CancellationToken cancellationToken = default)
    {
        var student = await students.Query().AsNoTracking().Include(s => s.UserAccount).Include(s => s.AdmissionBatch)
            .Include(s => s.Section).ThenInclude(s => s.Batch).ThenInclude(b => b.Program).ThenInclude(p => p.Department)
            .Include(s => s.PriorExams).ThenInclude(e => e.Subjects)
            .AsSplitQuery().SingleOrDefaultAsync(s => s.StudentId == studentId, cancellationToken) ?? throw StudentQueries.NotFound();
        var batch = student.Section.Batch;
        var departmentId = batch.Program.DepartmentId;
        await access.RequireForAsync(Permissions.StudentView, departmentId, cancellationToken);

        var statusRows = await statuses.Query().AsNoTracking().Include(h => h.ApprovalRecord).Where(h => h.StudentId == studentId).ToListAsync(cancellationToken);
        var placementRows = await placements.Query().AsNoTracking().Include(p => p.ApprovalRecord).Include(p => p.Section).ThenInclude(s => s.Batch)
            .Where(p => p.StudentId == studentId).ToListAsync(cancellationToken);
        var maySee = await access.MayAsync(Permissions.StudentPersonalDataView, departmentId, cancellationToken);
        var changeRows = maySee
            ? await changes.Query().AsNoTracking().Include(c => c.ApprovalRecord).Where(c => c.StudentId == studentId).OrderByDescending(c => c.Id).ToListAsync(cancellationToken)
            : [];
        var writerIds = statusRows.Select(r => r.CreatedBy).Concat(placementRows.Select(r => r.CreatedBy)).Concat(changeRows.Select(r => r.CreatedBy))
            .OfType<int>().Distinct().ToList();
        var writers = await accounts.Query().AsNoTracking().Where(a => writerIds.Contains(a.Id)).ToDictionaryAsync(a => a.Id, a => a.DisplayName, cancellationToken);

        // A new maximum counts from the next batch on, so the one of the batch of the admission holds (BR-02).
        var admissionYear = student.AdmissionBatch.AdmissionYear;
        var maximumYears = await parameters.GetIntAsync(ParameterCodes.MaximumDurationYears, departmentId, new DateOnly(admissionYear, 1, 1), cancellationToken);
        var isRegistrar = (await access.FindScopeAsync(Permissions.StudentIdentityNumberView, Roles.Registrar, cancellationToken)).Covers(departmentId);
        var mayEdit = maySee && await access.MayAsync(Permissions.StudentEdit, departmentId, cancellationToken);
        var inForce = StudentHistory.StatusInForce(statusRows);
        return new StudentDto(
            student.StudentId, Convert.ToBase64String(student.RowVersion), student.NameEnglish, batch.Program.Department.Name, batch.Program.Code,
            admissionYear, batch.AdmissionYear, student.Section.Name, student.Status.ToString(),
            YearSemesterOf(student.Status, batch.AdmissionYear), ReturnOf(inForce), inForce?.SuspendedUntil,
            StudyLimit.LastDay(admissionYear, maximumYears), student.PhotoDocumentId is not null, student.ImportBatchId is not null,
            maySee ? await ToPersonalAsync(student, changeRows, WriterOf, cancellationToken) : null,
            [.. HistoryOf(statusRows, placementRows, maySee, WriterOf)],
            await RightsAsync());

        async Task<StudentRightsDto> RightsAsync()
        {
            var byRegistrar = (await access.FindScopeAsync(Permissions.StudentStatusChange, Roles.Registrar, cancellationToken)).Covers(departmentId);
            var byController = (await access.FindScopeAsync(Permissions.StudentStatusChange, Roles.ControllerOfExaminations, cancellationToken)).Covers(departmentId);
            var byCoordinator = (await access.FindScopeAsync(Permissions.StudentSectionChange, Roles.DepartmentCoordinator, cancellationToken)).Covers(departmentId);
            var isMigrated = student.ImportBatchId is not null;
            return new StudentRightsDto(
                mayEdit, isRegistrar && student.IdentityNumberCiphertext is not null, mayEdit && isRegistrar,
                byRegistrar && StudentStatusRule.NextByDecision(student.Status).Count > 0,
                statusRows.Any(r => StudentStatusRule.IsCorrectable(statusRows, r, isMigrated)
                    && (IsOfUser(r.NewStatus) || ((byRegistrar || byController) && StudentStatusRule.MayCorrectStatusItself(statusRows, r, isMigrated)))),
                inForce is not null && StudentStatusRule.FindReversalProblem(statusRows) is null && IsOfUser(inForce.NewStatus),
                byCoordinator && SectionChangeRule.MayMove(student.Status),
                byCoordinator && placementRows.Any(p => SectionChangeRule.IsCorrectable(placementRows, p)));

            bool IsOfUser(StudentStatus status) => StudentStatusRule.OfficeFor(status) == Roles.Registrar ? byRegistrar : byController;
        }

        string WriterOf(int? id) => id is { } writer ? writers.GetValueOrDefault(writer, "System") : "System";
    }

    public async Task<string> ShowIdentityNumberAsync(string studentId, CancellationToken cancellationToken = default)
    {
        await RequireRegistrarAsync(cancellationToken);
        var student = await students.Query().AsNoTracking().SingleOrDefaultAsync(s => s.StudentId == studentId, cancellationToken) ?? throw StudentQueries.NotFound();
        if (student.IdentityNumberCiphertext is not { } encrypted)
            throw new NotFoundException("This student has no NID or birth registration number in the system yet.");

        await auditLog.AddAsync(AuditAction.Viewed, ModuleCodes.Students, Table, studentId, "NID or birth registration number shown", cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken); // nothing is shown that is not logged
        return cipher.Decrypt(encrypted, OwnerOf(studentId));
    }

    public async Task UpdatePersonAsync(UpdatePersonRequest request, CancellationToken cancellationToken = default)
    {
        var (student, departmentId) = await LoadForChangeAsync(request.Change, cancellationToken);
        var gender = Enum.TryParse<Gender>(request.Gender, out var chosen) && Enum.IsDefined(chosen)
            ? chosen : throw Refuse("This gender does not exist. Choose one from the list.");
        if (request.DateOfBirth >= student.AdmissionDate)
            throw Refuse("The date of birth must be before the admission. Correct it.");
        var blood = Clean(request.BloodGroup);
        if (blood is not null && BloodGroups.FindProblem(blood) is { } wrongGroup)
            throw Refuse(wrongGroup);
        var (name, bangla) = (Text(request.NameEnglish, 200, "name in English"), OptionalText(request.NameBangla, 200, "name in Bangla"));
        var (father, mother) = (Text(request.FatherName, 200, "father's name"), Text(request.MotherName, 200, "mother's name"));
        var nationality = Text(request.Nationality, 50, "nationality");

        await ApproveAsync(student, departmentId, request.Change,
            [
                new("name in English", student.NameEnglish, name, IsRequired: true), new("name in Bangla", student.NameBangla, bangla, IsRequired: true),
                new("father's name", student.FatherName, father, IsRequired: true), new("mother's name", student.MotherName, mother, IsRequired: true),
                new("date of birth", Show(student.DateOfBirth), Show(request.DateOfBirth), IsRequired: true),
                new("gender", student.Gender.ToString(), gender.ToString(), IsRequired: true), new("nationality", student.Nationality, nationality, IsRequired: true),
                new("blood group", student.BloodGroup, blood)
            ], cancellationToken);

        if (student.NameEnglish != name)
            (await accounts.Query().SingleAsync(a => a.Id == student.UserAccountId, cancellationToken)).DisplayName = name; // SEC1, open point 3
        (student.NameEnglish, student.NameBangla, student.FatherName, student.MotherName) = (name, bangla, father, mother);
        (student.DateOfBirth, student.Gender, student.Nationality, student.BloodGroup) = (request.DateOfBirth, gender, nationality, blood);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task CorrectAdmissionAsync(CorrectAdmissionRequest request, CancellationToken cancellationToken = default)
    {
        var (student, departmentId) = await LoadForChangeAsync(request.Change, cancellationToken);
        if (student.ImportBatchId is null)
            throw new BusinessRuleException(StudentRecordRule.RuleId, "Only the admission of a student from the old records can be corrected here. This student was admitted in the system.");
        if (request.AdmissionDate <= student.DateOfBirth)
            throw new BusinessRuleException(StudentRecordRule.RuleId, "The admission must be after the date of birth. Correct it.");
        var admissionYear = await batches.Query().Where(b => b.Id == student.AdmissionBatchId).Select(b => b.AdmissionYear).SingleAsync(cancellationToken);
        var placementRows = await placements.Query().AsNoTracking().Include(p => p.Section).ThenInclude(s => s.Batch)
            .Where(p => p.StudentId == student.StudentId).ToListAsync(cancellationToken);
        var statusRows = await statuses.Query().AsNoTracking().Where(h => h.StudentId == student.StudentId).ToListAsync(cancellationToken);
        var maximum = await parameters.GetIntAsync(ParameterCodes.ReadmissionsAllowed, departmentId, cancellationToken: cancellationToken);
        if (AdmissionCorrectionRule.FindProblem(admissionYear, request.AdmissionDate, request.EarlierReadmissions,
                placementRows, statusRows, maximum, clock.Today) is { } problem)
            throw new BusinessRuleException(StudentRecordRule.RuleId, problem);

        await ApproveAsync(student, departmentId, request.Change,
            [
                new("date of the admission", Show(student.AdmissionDate), Show(request.AdmissionDate), IsRequired: true),
                new("number of earlier readmissions", Show(student.EarlierReadmissions), Show(request.EarlierReadmissions), IsRequired: true)
            ], cancellationToken);
        (student.AdmissionDate, student.EarlierReadmissions) = (request.AdmissionDate, (byte)request.EarlierReadmissions);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAddressesAsync(UpdateAddressesRequest request, CancellationToken cancellationToken = default)
    {
        var (student, departmentId) = await LoadForChangeAsync(request.Change, cancellationToken);
        var (present, permanent) = (OptionalText(request.PresentAddress, 500, "present address"), OptionalText(request.PermanentAddress, 500, "permanent address"));

        await ApproveAsync(student, departmentId, request.Change,
            [
                new("present address", student.PresentAddress, present, IsRequired: true),
                new("permanent address", student.PermanentAddress, permanent, IsRequired: true)
            ], cancellationToken);
        (student.PresentAddress, student.PermanentAddress) = (present, permanent);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateContactsAsync(UpdateContactsRequest request, CancellationToken cancellationToken = default)
    {
        var (student, departmentId) = await LoadForChangeAsync(request.Change, cancellationToken);
        var guardian = ReadContact(request.Guardian, "guardian");
        var emergency = ReadContact(request.EmergencyContact, "emergency contact");
        if (emergency is not ({ Name: null, Relation: null, Mobile: null } or { Name: not null, Relation: not null, Mobile: not null }))
            throw Refuse("The emergency contact needs a name, a relation and a mobile number. Enter all three, or none.");

        await ApproveAsync(student, departmentId, request.Change,
            [
                new("guardian's name", student.GuardianName, guardian.Name, IsRequired: true), new("guardian's relation", student.GuardianRelation, guardian.Relation, IsRequired: true),
                new("guardian's mobile number", student.GuardianMobile, guardian.Mobile, IsRequired: true),
                new("name of the emergency contact", student.EmergencyContactName, emergency.Name, IsRequired: true, IsEmergencyContact: true),
                new("relation of the emergency contact", student.EmergencyContactRelation, emergency.Relation, IsRequired: true, IsEmergencyContact: true),
                new("mobile number of the emergency contact", student.EmergencyContactMobile, emergency.Mobile, IsRequired: true, IsEmergencyContact: true)
            ], cancellationToken);
        (student.GuardianName, student.GuardianRelation, student.GuardianMobile) = (guardian.Name, guardian.Relation, guardian.Mobile);
        (student.EmergencyContactName, student.EmergencyContactRelation, student.EmergencyContactMobile) = (emergency.Name, emergency.Relation, emergency.Mobile);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task SetIdentityNumberAsync(SetIdentityNumberRequest request, CancellationToken cancellationToken = default)
    {
        await RequireRegistrarAsync(cancellationToken);
        var (student, departmentId) = await LoadForChangeAsync(request.Change, cancellationToken);
        var type = Enum.TryParse<IdentityNumberType>(request.Type, out var chosen) && Enum.IsDefined(chosen)
            ? chosen : throw Refuse("Choose which number it is: NID or birth registration.");
        var number = string.Concat(request.Number.Where(c => !char.IsWhiteSpace(c)));
        if (IdentityNumberRule.FindProblem(number) is { } problem)
            throw Refuse(problem);

        await ApproveAsync(student, departmentId, request.Change,
            [new("identity number", student.IdentityNumberCiphertext is null ? null : "the old number", "the new number")], cancellationToken);
        student.IdentityNumberType = type;
        student.IdentityNumberCiphertext = cipher.Encrypt(number, OwnerOf(student.StudentId));
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task SavePriorExamAsync(SavePriorExamRequest request, CancellationToken cancellationToken = default)
    {
        var (student, departmentId) = await LoadForChangeAsync(request.Change, cancellationToken);
        var given = request.Exam;
        if (!Enum.TryParse<ExamLevel>(given.Level, out var level) || !Enum.IsDefined(level) || !Enum.TryParse<ExamName>(given.Name, out var name) || !Enum.IsDefined(name))
            throw new BusinessRuleException(PriorExamRule.RuleId, "This examination does not exist. Choose one from the list.");
        var board = Text(given.Board, 150, "board or examining body");
        var (roll, registration) = (OptionalText(given.RollNo, 30, "roll"), OptionalText(given.RegistrationNo, 30, "registration number"));
        var group = OptionalText(given.GroupName, 50, "group");
        if (PriorExamRule.FindProblem(level, name, roll, registration, given.PassingYear, given.Gpa, clock.Today) is { } problem)
            throw new BusinessRuleException(PriorExamRule.RuleId, problem);
        var (grades, wrongLine) = PriorExamRule.ReadSubjects(given.Subjects);
        if (wrongLine is not null || grades.Count == 0)
            throw new BusinessRuleException(PriorExamRule.RuleId, wrongLine ?? "Enter the grade of each subject, one on a line, for example Physics: A+.");

        var exam = await exams.Query().Include(e => e.Subjects).SingleOrDefaultAsync(e => e.StudentId == student.StudentId && e.ExamLevel == level, cancellationToken);
        var isNew = exam is null;
        await ApproveAsync(student, departmentId, request.Change,
            [
                new("examination", exam?.ExamName.ToString(), name.ToString()), new("board", exam?.Board, board),
                new("roll", exam?.RollNo, roll), new("registration number", exam?.RegistrationNo, registration),
                new("year", exam is null ? null : Show(exam.PassingYear), Show(given.PassingYear)), new("group", exam?.GroupName, group),
                new("GPA", exam is null ? null : Show(exam.Gpa), Show(given.Gpa)),
                new("subject grades", exam is null ? null : TextOf(exam.Subjects), TextOf(grades))
            ], cancellationToken);

        exam ??= new StudentPriorExam { StudentId = student.StudentId, ExamLevel = level };
        (exam.ExamName, exam.Board, exam.RollNo, exam.RegistrationNo) = (name, board, roll, registration);
        (exam.PassingYear, exam.GroupName, exam.Gpa) = ((short)given.PassingYear, group, given.Gpa);
        if (isNew)
            await exams.AddAsync(exam, cancellationToken);

        // A line is switched off and on, never deleted (BR-42).
        foreach (var line in exam.Subjects)
            line.IsActive = grades.Any(g => IsSame(g.Subject, line.SubjectName));
        foreach (var grade in grades)
        {
            var line = exam.Subjects.FirstOrDefault(s => IsSame(grade.Subject, s.SubjectName));
            if (line is null)
                await subjects.AddAsync(new StudentPriorExamSubject { StudentPriorExam = exam, SubjectName = grade.Subject, LetterGrade = grade.Grade }, cancellationToken);
            else
                (line.SubjectName, line.LetterGrade) = (grade.Subject, grade.Grade);
        }
        await unitOfWork.SaveChangesAsync(cancellationToken);

        static bool IsSame(string one, string other) => string.Equals(one, other, StringComparison.OrdinalIgnoreCase);
    }

    public async Task SavePictureAsync(RecordChangeRequest change, StudentPicture picture, FileUpload file, CancellationToken cancellationToken = default)
    {
        var (student, departmentId) = await LoadForChangeAsync(change, cancellationToken);
        var isPhoto = picture == StudentPicture.Photo;
        await ApproveAsync(student, departmentId, change,
            [new(isPhoto ? "photo" : "signature", (isPhoto ? student.PhotoDocumentId : student.SignatureDocumentId) is null ? null : "the old file", "the new file")],
            cancellationToken);
        await documents.SaveWithAsync(file, isPhoto ? DocumentCategoryCodes.Photo : DocumentCategoryCodes.Signature, async document =>
        {
            if (isPhoto)
                student.PhotoDocument = document;
            else
                student.SignatureDocument = document;
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }, cancellationToken);
    }

    public async Task AddDocumentAsync(RecordChangeRequest change, string title, FileUpload file, CancellationToken cancellationToken = default)
    {
        var (student, departmentId) = await LoadForChangeAsync(change, cancellationToken);
        var name = Text(title, 200, "title of the document");
        await ApproveAsync(student, departmentId, change, [new("document", null, name)], cancellationToken);
        await documents.SaveWithAsync(file, DocumentCategoryCodes.CertificateScan, async document =>
        {
            await files.AddAsync(new StudentDocument { StudentId = student.StudentId, UploadedDocument = document, Title = name }, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }, cancellationToken);
    }

    public async Task HideDocumentAsync(RecordChangeRequest change, int documentId, CancellationToken cancellationToken = default)
    {
        var (student, departmentId) = await LoadForChangeAsync(change, cancellationToken);
        var file = await files.Query().SingleOrDefaultAsync(d => d.Id == documentId && d.StudentId == student.StudentId && d.IsActive, cancellationToken)
            ?? throw new NotFoundException("This document is not on the record. Open the student again.");
        await ApproveAsync(student, departmentId, change, [new("document", file.Title, null)], cancellationToken);
        file.IsActive = false;
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<FileDownload> OpenPictureAsync(string studentId, StudentPicture picture, CancellationToken cancellationToken = default)
    {
        // The photo is on the header of the record; the signature belongs to the personal data.
        var student = await RequireVisibleAsync(studentId, picture == StudentPicture.Photo ? Permissions.StudentView : Permissions.StudentPersonalDataView, cancellationToken);
        var id = picture == StudentPicture.Photo ? student.PhotoDocumentId : student.SignatureDocumentId;
        return await documents.OpenAsync(id ?? throw new NotFoundException($"This student has no {picture.ToString().ToLowerInvariant()} yet."),
            $"{picture} of {student.NameEnglish} ({studentId})", cancellationToken);
    }

    public async Task<FileDownload> OpenDocumentAsync(string studentId, int documentId, CancellationToken cancellationToken = default)
    {
        var student = await RequireVisibleAsync(studentId, Permissions.StudentPersonalDataView, cancellationToken);
        var file = await files.Query().AsNoTracking().SingleOrDefaultAsync(d => d.Id == documentId && d.StudentId == studentId && d.IsActive, cancellationToken)
            ?? throw new NotFoundException("This document is not on the record. Open the student again.");
        return await documents.OpenAsync(file.UploadedDocumentId, $"{file.Title} of {student.NameEnglish} ({studentId})", cancellationToken);
    }

    /// <summary>The students that the filters select within the scope (SR-04).</summary>
    private async Task<IQueryable<Student>> FilterAsync(StudentSearchRequest request, AccessScopeDto scope, CancellationToken cancellationToken)
    {
        var query = Within(students.Query().AsNoTracking(), scope);
        if (Clean(request.Text) is { } text)
            query = query.Where(s => s.StudentId.Contains(text) || s.NameEnglish.Contains(text) || s.NameBangla!.Contains(text));
        if (request.DepartmentId is { } departmentId)
            query = query.Where(s => s.Section.Batch.Program.DepartmentId == departmentId);
        if (request.Batch is { } batch)
            query = query.Where(s => s.Section.Batch.AdmissionYear == batch);
        if (Clean(request.Section) is { } section)
            query = query.Where(s => s.Section.Name == section);
        if (Clean(request.YearSemester) is { } semester)
        {
            var year = StudentSemester.BatchYearFor(semester, clock.Today) ?? 0;
            query = query.Where(s => s.Status == StudentStatus.Active && s.Section.Batch.AdmissionYear == year);
        }
        if (Enum.TryParse<StudentStatus>(request.Status, out var status) && Enum.IsDefined(status))
            query = query.Where(s => s.Status == status);
        if (request.OnlyWithGaps) // what is missing tells something about the personal data
            query = Within(query, await access.RequireAsync(Permissions.StudentPersonalDataView, cancellationToken)).Where(StudentRecordGaps.Any);
        return query;
    }

    private static IQueryable<Student> Sort(IQueryable<Student> query, SortOrder? sort) => sort?.Column switch
    {
        StudentSort.Id => query.SortBy(s => s.StudentId, sort),
        StudentSort.Name => query.SortBy(s => s.NameEnglish, sort).ThenBy(s => s.StudentId),
        StudentSort.Batch => query.SortBy(s => s.Section.Batch.AdmissionYear, sort).ThenBy(s => s.StudentId),
        StudentSort.Status => query.SortBy(s => s.Status, sort).ThenBy(s => s.StudentId),
        _ => query.OrderBy(s => s.StudentId)
    };

    private static IQueryable<Student> Within(IQueryable<Student> query, AccessScopeDto scope)
    {
        if (scope.IsUniversityWide)
            return query;
        var own = scope.DepartmentIds.ToList();
        return query.Where(s => own.Contains(s.Section.Batch.Program.DepartmentId));
    }

    private async Task<List<StudentListItemDto>> ToItemsAsync(
        IQueryable<Student> query, Func<int, bool> mayEdit, Func<int, bool> mayChangeStatus, Func<int, bool> mayMove, CancellationToken cancellationToken)
    {
        var rows = await query.Select(s => new
        {
            s.StudentId, s.NameEnglish, s.Section.Batch.Program.Code, s.Section.Batch.Program.DepartmentId, s.Section.Batch.AdmissionYear, s.Section.Name, s.Status
        }).ToListAsync(cancellationToken);
        var away = query.Where(s => s.Status == StudentStatus.AwaitingReadmission || s.Status == StudentStatus.Suspended).Select(s => s.StudentId);
        var returns = (await statuses.Query().AsNoTracking().Where(h => away.Contains(h.StudentId)).ToListAsync(cancellationToken)).ToLookup(h => h.StudentId);
        return
        [
            .. rows.Select(s => new StudentListItemDto(s.StudentId, s.NameEnglish, s.Code, s.AdmissionYear, s.Name, YearSemesterOf(s.Status, s.AdmissionYear),
                s.Status.ToString(), ReturnOf(StudentHistory.StatusInForce([.. returns[s.StudentId]])), mayEdit(s.DepartmentId),
                StudentStatusRule.NextByDecision(s.Status).Count > 0 && mayChangeStatus(s.DepartmentId), SectionChangeRule.MayMove(s.Status) && mayMove(s.DepartmentId)))
        ];
    }

    private async Task<string> FiltersInWordsAsync(StudentSearchRequest request, AccessScopeDto scope, CancellationToken cancellationToken)
    {
        var codes = (await reference.GetDepartmentsAsync(cancellationToken)).Where(d => request.DepartmentId is { } id ? d.Id == id : !scope.IsUniversityWide && scope.Covers(d.Id))
            .Select(d => d.Code).ToList();
        var parts = new List<string> { codes.Count == 0 ? "All departments" : "Department " + string.Join(", ", codes) };
        if (request.Batch is { } batch)
            parts.Add(string.Create(CultureInfo.InvariantCulture, $"batch {batch}"));
        if (Clean(request.Section) is { } section)
            parts.Add("section " + section);
        if (Clean(request.YearSemester) is { } semester)
            parts.Add("year-semester " + semester);
        if (Clean(request.Status) is { } status)
            parts.Add("status " + status);
        if (Clean(request.Text) is { } text)
            parts.Add($"name or ID \"{text}\"");
        if (request.OnlyWithGaps)
            parts.Add("only records with missing data");
        return string.Join(", ", parts) + ".";
    }

    private async Task<(Student Student, int DepartmentId)> LoadForChangeAsync(RecordChangeRequest change, CancellationToken cancellationToken)
    {
        var departmentId = await students.DepartmentOfAsync(change.StudentId, cancellationToken);
        await access.RequireForAsync(Permissions.StudentPersonalDataView, departmentId, cancellationToken);
        await access.RequireForAsync(Permissions.StudentEdit, departmentId, cancellationToken);
        return (await students.LoadForChangeAsync(change.StudentId, change.RowVersion, cancellationToken), departmentId);
    }

    private async Task<Student> RequireVisibleAsync(string studentId, string permission, CancellationToken cancellationToken)
    {
        await access.RequireForAsync(permission, await students.DepartmentOfAsync(studentId, cancellationToken), cancellationToken);
        return await students.Query().AsNoTracking().SingleAsync(s => s.StudentId == studentId, cancellationToken);
    }

    /// <summary>NFR-PRV-02: the permission matrix alone is not enough here, the office of the Registrar itself is needed.</summary>
    private Task RequireRegistrarAsync(CancellationToken cancellationToken) =>
        access.RequireRoleForAsync(Permissions.StudentIdentityNumberView, Roles.Registrar, null, cancellationToken);

    private Task ApproveAsync(Student student, int departmentId, RecordChangeRequest change, IReadOnlyList<RecordValue> values, CancellationToken cancellationToken) =>
        approval.ApproveAsync(new ChangedRecord(student.StudentId, student.ImportBatchId is not null, departmentId),
            change.ApprovalReferenceNo, change.Reason, values, cancellationToken);

    private async Task<StudentPersonalDto> ToPersonalAsync(
        Student student, List<StudentRecordChange> changeRows, Func<int?, string> writerOf, CancellationToken cancellationToken)
    {
        var added = await files.Query().AsNoTracking().Where(d => d.StudentId == student.StudentId && d.IsActive).OrderBy(d => d.Id)
            .Select(d => new StudentDocumentDto(d.Id, d.Title, d.CreatedAt)).ToListAsync(cancellationToken);
        var values = await ValuesOfAsync(student, changeRows, cancellationToken);
        return new StudentPersonalDto(
            student.NameBangla, student.FatherName, student.MotherName, student.DateOfBirth, student.Gender.ToString(), student.Nationality, student.BloodGroup,
            student.IdentityNumberType?.ToString(), student.AdmissionDate, student.EarlierReadmissions, student.UserAccount.Email, student.UserAccount.MobileNumber,
            student.PresentAddress, student.PermanentAddress, new ContactPersonDto(student.GuardianName, student.GuardianRelation, student.GuardianMobile),
            new ContactPersonDto(student.EmergencyContactName, student.EmergencyContactRelation, student.EmergencyContactMobile), student.SignatureDocumentId is not null,
            [
                .. student.PriorExams.OrderBy(e => e.ExamLevel).Select(e => new PriorExamDto(
                    e.ExamLevel.ToString(), e.ExamName.ToString(), e.Board, e.RollNo, e.RegistrationNo, e.PassingYear, e.GroupName, e.Gpa, TextOf(e.Subjects)))
            ],
            added, [.. changeRows.Select(c => new RecordChangeDto(c.CreatedAt, writerOf(c.CreatedBy), c.ApprovalRecord.ReferenceNo, c.Reason, [.. values[c.Id]]))],
            StudentRecordGaps.Find(student));
    }

    /// <summary>UI-60: the old and new values of each approved change, which only the audit log keeps (STU1).</summary>
    private async Task<ILookup<int, ChangedValueDto>> ValuesOfAsync(Student student, List<StudentRecordChange> changeRows, CancellationToken cancellationToken)
    {
        if (changeRows.Count == 0)
            return Enumerable.Empty<ChangedValueDto>().ToLookup(_ => 0);

        var names = new Dictionary<(string Table, string Key), string?> { [(Table, student.StudentId)] = null, [(ApprovedValues.AccountTable, Show(student.UserAccountId))] = null };
        foreach (var exam in student.PriorExams)
        {
            names[("stu.StudentPriorExam", Show(exam.Id))] = exam.ExamLevel.ToString();
            foreach (var line in exam.Subjects)
                names[("stu.StudentPriorExamSubject", Show(line.Id))] = $"{exam.ExamLevel}, {line.SubjectName}";
        }
        foreach (var file in await files.Query().AsNoTracking().Where(d => d.StudentId == student.StudentId).Select(d => new { d.Id, d.Title }).ToListAsync(cancellationToken))
            names[("stu.StudentDocument", Show(file.Id))] = file.Title;

        const string changeTable = "stu.StudentRecordChange";
        var changeKeys = changeRows.Select(c => Show(c.Id)).ToList();
        var keys = names.Keys.Select(n => n.Key).Concat(changeKeys).Distinct().ToList();
        var tables = names.Keys.Select(n => n.Table).Append(changeTable).Distinct().ToList();
        var entries = await auditEntries.Query().AsNoTracking().Include(e => e.Changes)
            .Where(e => tables.Contains(e.EntityName) && keys.Contains(e.EntityKey!) && e.Summary != null).OrderBy(e => e.Id).AsSplitQuery().ToListAsync(cancellationToken);
        return entries.Where(e => e.EntityName == changeTable && changeKeys.Contains(e.EntityKey!))
            .SelectMany(change => entries.Where(e => names.ContainsKey((e.EntityName, e.EntityKey!)) && ApprovedValues.AreOfOneSave(change, e))
                .SelectMany(e => ApprovedValues.Read(e, names[(e.EntityName, e.EntityKey!)]))
                .Select(v => (Id: int.Parse(change.EntityKey!, CultureInfo.InvariantCulture), Value: new ChangedValueDto(v.Of, v.Field, v.Old, v.New))))
            .ToLookup(v => v.Id, v => v.Value);
    }

    /// <summary>FR-STU-05: every status, batch and section with its date, the newest first. The reason may be personal, so not everybody sees it.</summary>
    private static IEnumerable<StudentHistoryEntryDto> HistoryOf(
        List<StudentStatusHistory> statusRows, List<StudentPlacement> placementRows, bool showReason, Func<int?, string> writerOf)
    {
        var ofStatus = statusRows.Select(h => new StudentHistoryEntryDto(h.CreatedAt, writerOf(h.CreatedBy), h.EffectiveDate,
            h.OldStatus is null ? null : h.OldStatus.ToString(), h.NewStatus.ToString(), showReason ? h.Reason : null, h.ApprovalRecord?.ReferenceNo,
            statusRows.Any(o => o.CorrectsId == h.Id || o.ReversesId == h.Id), h.SuspendedUntil, ReturnOf(h)));
        var ofPlacement = placementRows.Select(p => new StudentHistoryEntryDto(p.CreatedAt, writerOf(p.CreatedBy), p.StartDate,
            placementRows.Where(o => o.Id < p.Id && o.CorrectsId is null).MaxBy(o => o.Id) is { } before && p.CorrectsId is null ? PlaceOf(before) : null, PlaceOf(p),
            showReason ? p.Reason : null, p.ApprovalRecord?.ReferenceNo, placementRows.Any(o => o.CorrectsId == p.Id)));
        return ofStatus.Concat(ofPlacement).OrderByDescending(e => e.From).ThenByDescending(e => e.EnteredAt);

        static string PlaceOf(StudentPlacement placement) =>
            string.Create(CultureInfo.InvariantCulture, $"Batch {placement.Section.Batch.AdmissionYear}, section {placement.Section.Name}");
    }

    private string? YearSemesterOf(StudentStatus status, int batchYear) =>
        status == StudentStatus.Active ? StudentSemester.Of(batchYear, clock.Today) : null;

    private static string? ReturnOf(StudentStatusHistory? inForce) => inForce is { ReturnYear: { } year, ReturnSemester: { } semester }
        ? string.Create(CultureInfo.InvariantCulture, $"{year}, semester {semester}") : null;

    private static ContactPersonDto ReadContact(ContactPersonDto contact, string who)
    {
        var mobile = Clean(contact.Mobile);
        if (mobile is not null && ContactFormat.FindMobileProblem(mobile) is not null)
            throw Refuse($"The mobile number of the {who} is not a mobile number. Use digits only, for example 01712345678.");
        return new ContactPersonDto(OptionalText(contact.Name, 200, $"name of the {who}"), OptionalText(contact.Relation, 50, $"relation of the {who}"), mobile);
    }

    private static string TextOf(IEnumerable<StudentPriorExamSubject> lines) =>
        TextOf(lines.Where(s => s.IsActive).OrderBy(s => s.Id).Select(s => new SubjectGrade(s.SubjectName, s.LetterGrade)));

    private static string TextOf(IEnumerable<SubjectGrade> lines) => string.Join('\n', lines.Select(s => $"{s.Subject}: {s.Grade}"));

    private static string OwnerOf(string studentId) => $"{Table}:{studentId}";

    private static string Show(IFormattable value) => value.ToString(value is DateOnly ? "yyyy-MM-dd" : value is decimal ? "0.00" : null, CultureInfo.InvariantCulture);

    private static string Text(string? text, int max, string what) => OptionalText(text, max, what) ?? throw Refuse($"The {what} is missing. Enter it.");

    private static string? OptionalText(string? text, int max, string what)
    {
        var clean = Clean(text);
        return clean?.Length > max ? throw Refuse($"The {what} is too long. Use at most {max} characters.") : clean;
    }

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    private static BusinessRuleException Refuse(string message) => new(RuleId, message);
}
