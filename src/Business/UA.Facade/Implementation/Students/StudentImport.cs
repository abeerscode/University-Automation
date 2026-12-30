using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Interface.Common;
using UA.Entities.Academics;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Entities.Finance;
using UA.Entities.Students;
using UA.Entities.Students.Enums;
using UA.Facade.DTO.Administration;
using UA.Facade.Implementation.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Rules.Administration;
using UA.Facade.Rules.Common;
using UA.Facade.Rules.Students;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;
using UA.Framework.Time;

namespace UA.Facade.Implementation.Students;

/// <summary>
/// IMPORT-2 (FR-SEC-14): the students of the running batches, one per row, each with an account whose user name is the student ID
/// (FR-SEC-04). The ID gives the batch of the admission (BR-04). No message is sent: a student sets the first password with
/// "Forgot password". The file has no column for the NID (NFR-PRV-02; STU1, open point 6).
/// </summary>
/// <remarks>Placing students writes their batch, so that two changes at the same moment cannot both take the last seat (SR-12).</remarks>
internal sealed class StudentImport(
    IRepository<Student> students, IRepository<StudentStatusHistory> statuses, IRepository<StudentPlacement> placements,
    IRepository<UserAccount> accounts, IRepository<Role> roles, IRepository<Batch> batches, IRepository<Section> sections,
    IRepository<Program> programs, IRepository<Department> departments, IConfigurationParameterService parameters,
    IApprovalReferenceService approvals, IRepository<LedgerAccount> ledgers, IClock clock) : IImportHandler
{
    private const string Id = "Student ID";
    private const string CurrentBatch = "Batch";
    private const string SectionName = "Section";
    private const string English = "Name in English";
    private const string Bangla = "Name in Bangla";
    private const string Father = "Father's name";
    private const string Mother = "Mother's name";
    private const string Born = "Date of birth";
    private const string GenderName = "Gender";
    private const string Admitted = "Admission date";
    private const string Joined = "Joined the batch on";
    private const string Readmissions = "Earlier readmissions";
    private const string StatusName = "Status";
    private const string Since = "Status since";
    private const string Reference = "Approval reference";
    private const string Until = "Suspended until";
    private const string ReturnYear = "Return year";
    private const string ReturnSemester = "Return semester";
    private const string Email = "Email";
    private const string Mobile = "Mobile";
    private const string Nationality = "Nationality";
    private const string Blood = "Blood group";
    private const string Present = "Present address";
    private const string Permanent = "Permanent address";
    private const string Guardian = "Guardian's name";
    private const string Relation = "Guardian's relation";
    private const string GuardianMobile = "Guardian's mobile";

    public ImportType Type => ImportType.Student;

    public string Name => "Students";

    public string Description => "One row for each student of an imported batch. Import the sections before, and record the approvals of all statuses other than Active.";

    public IReadOnlyList<ImportColumn> Columns { get; } =
    [
        new(Id, "The student ID with 8 digits. It gives the batch of the admission.", "24101041"),
        new(CurrentBatch, "The admission year of the batch the student belongs to now.", "2024"),
        new(SectionName, "The present section, as imported.", "B"),
        new(English, "As on the SSC certificate.", "Tahsin Ahmed"),
        new(Bangla, "The name in Bangla.", "তাহসিন আহমেদ", false),
        new(Father, "In full.", "Kamal Ahmed"),
        new(Mother, "In full.", "Salma Begum"),
        new(Born, "Year-month-day.", "2005-03-14"),
        new(GenderName, "Male, Female or Other.", "Male"),
        new(Admitted, "Year-month-day.", "2024-01-08"),
        new(Joined, "Only after a readmission: the day the student joined the present batch.", "2025-01-05", false),
        new(Readmissions, "How often the student was readmitted so far; 0 for never.", "0"),
        new(StatusName, "Active, Awaiting readmission, Suspended, Withdrawn, Studentship cancelled, Expelled, Graduated or Alumni.", "Active"),
        new(Since, "Not for Active: the day the status began.", "2026-07-01", false),
        new(Reference, "Not for Active: the reference of the approval (type STAT), recorded in the system before.", "REG-STAT-2026-0001", false),
        new(Until, "Only for Suspended: the last day of the suspension.", "2027-06-30", false),
        new(ReturnYear, "Only for Awaiting readmission and Suspended: the year of the expected return.", "2027", false),
        new(ReturnSemester, "Only for Awaiting readmission and Suspended: 1 or 2.", "1", false),
        new(Email, "Without an email address or mobile number the student cannot set a password.", "tahsin@example.com", false),
        new(Mobile, "Digits only.", "01712345678", false),
        new(Nationality, "Bangladeshi when empty.", "Bangladeshi", false),
        new(Blood, "For example A+ or O-.", "B+", false),
        new(Present, "The address now.", "12 Lake Road, Mirpur, Dhaka", false),
        new(Permanent, "The home address.", "Kotwali, Cumilla", false),
        new(Guardian, "In full.", "Kamal Ahmed", false),
        new(Relation, "For example Father.", "Father", false),
        new(GuardianMobile, "Digits only.", "01812345678", false)
    ];

    public async Task<Func<ImportBatch, Task>> CheckAsync(IReadOnlyList<ImportRow> rows, CancellationToken cancellationToken)
    {
        var today = clock.Today;
        var studentRole = await roles.Query().AsNoTracking().SingleAsync(r => r.Code == Roles.Student, cancellationToken);
        var idCodes = await departments.Query().AsNoTracking().ToDictionaryAsync(d => d.Id, d => d.IdCode, cancellationToken);
        var programsById = await programs.Query().AsNoTracking().ToDictionaryAsync(p => p.Id, cancellationToken);
        var known = await batches.Query().Where(b => b.ArchivedAt == null).ToListAsync(cancellationToken);
        var sectionsByBatch = (await sections.Query().AsNoTracking().ToListAsync(cancellationToken)).ToLookup(s => s.BatchId);
        var seated = await students.Query().Where(s => s.Status == StudentStatus.Active || s.Status == StudentStatus.Suspended)
            .GroupBy(s => s.SectionId).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.Count, cancellationToken);
        var limits = new Dictionary<int, (int Tolerance, int Readmissions)>();
        var orders = new Dictionary<(string, int), (int? Id, string? Problem)>();
        var inFile = new Dictionary<string, int>();
        var made = new List<(Batch Batch, Student Student, StudentStatusHistory Status, StudentPlacement Placement)>();

        var ids = rows.ToDictionary(r => r.RowNo, r => r.Text(Id) ?? "");
        var named = ids.Values.Distinct().ToList();
        var taken = (await accounts.Query().Where(a => named.Contains(a.UserName)).Select(a => a.UserName).ToListAsync(cancellationToken)).ToHashSet();

        foreach (var row in rows)
        {
            var student = ReadPerson(row, ids[row.RowNo], today);
            var status = new MigratedStatus(row.OneOf<StudentStatus>(StatusName) ?? default, row.Date(Since), row.Text(Reference), row.Date(Until),
                row.Whole(ReturnYear, 2000, 2100), row.Whole(ReturnSemester, 1, 2));
            var readmissions = row.Whole(Readmissions, 0, 9);
            var joined = row.Date(Joined);
            var currentYear = row.Whole(CurrentBatch, 2000, 2099);
            var sectionName = row.Text(SectionName);

            if (student.StudentId.Length == 0) // reported while the text was read
                continue;
            if (StudentNumber.Parse(student.StudentId) is not { } number)
            {
                row.Refuse(Id, "A student ID has 8 digits: admission year (2), intake (1), department (2) and roll (3), for example 24101041. Correct it.");
                continue;
            }
            if (!inFile.TryAdd(student.StudentId, row.RowNo))
                row.Refuse(Id, $"Row {inFile[student.StudentId]} has this student already. Remove one of the two rows.");
            else if (taken.Contains(student.StudentId))
                row.Refuse(Id, "This student is in the system already. Leave this row out.");

            var ofDepartment = known.Where(b => idCodes[programsById[b.ProgramId].DepartmentId] == number.DepartmentIdCode).ToList();
            var admission = ofDepartment.FirstOrDefault(b => b.AdmissionYear == number.AdmissionYear && b.IntakeNo == number.IntakeNo);
            if (!row.Check(Id, admission is null
                    ? $"There is no batch of {number.AdmissionYear}, intake {number.IntakeNo}, in the department with the code {number.DepartmentIdCode}. Correct the ID, or import the batch first."
                    : null)
                || currentYear is null || sectionName is null)
                continue;

            var batch = currentYear == admission!.AdmissionYear ? admission
                : ofDepartment.FirstOrDefault(b => b.ProgramId == admission.ProgramId && b.AdmissionYear == currentYear);
            if (!row.Check(CurrentBatch, batch is null ? $"{programsById[admission.ProgramId].Code} has no batch of {currentYear}. Correct the year, or import the batch first." : null))
                continue;
            var ofBatch = sectionsByBatch[batch!.Id].ToList();
            var section = ofBatch.FirstOrDefault(s => string.Equals(s.Name, sectionName, StringComparison.OrdinalIgnoreCase));
            if (!row.Check(SectionName, section is null
                    ? $"The batch has no section {sectionName}. Its sections are: {string.Join(", ", ofBatch.Select(s => s.Name).Order(StringComparer.Ordinal))}."
                    : null)
                || row.Problems.Count > 0)
                continue; // the checks below need every value

            var departmentId = programsById[batch.ProgramId].DepartmentId;
            if (!limits.TryGetValue(departmentId, out var limit))
                limits[departmentId] = limit = (
                    await parameters.GetIntAsync(ParameterCodes.SectionOverflowTolerance, departmentId, null, cancellationToken),
                    await parameters.GetIntAsync(ParameterCodes.ReadmissionsAllowed, departmentId, null, cancellationToken));
            if (!row.Check(CurrentBatch, StudentImportRule.FindBatchProblem(
                    new MigratedStudent(admission.AdmissionYear, batch.AdmissionYear, student.AdmissionDate, joined, readmissions!.Value), limit.Readmissions, today))
                || !row.Check(StatusName, StudentImportRule.FindStatusProblem(status, joined ?? student.AdmissionDate, today)))
                continue;

            int? orderId = null;
            if (status.ApprovalReference is { } reference)
            {
                if (!orders.TryGetValue((reference, departmentId), out var order))
                    orders[(reference, departmentId)] = order = await FindOrderAsync(reference, departmentId, cancellationToken);
                if (!row.Check(Reference, order.Problem))
                    continue;
                orderId = order.Id;
            }
            if (SectionSeats.Counts(status.Status))
            {
                seated[section!.Id] = seated.GetValueOrDefault(section.Id) + 1;
                row.Check(SectionName, SectionSeats.FindProblem(section.Name, section.Capacity, limit.Tolerance, seated[section.Id]));
            }

            student.AdmissionBatchId = admission.Id;
            student.SectionId = section!.Id;
            student.Status = status.Status;
            student.EarlierReadmissions = (byte)readmissions.Value;
            student.UserAccount.Roles.Add(new UserRole { RoleId = studentRole.Id, StartDate = today });
            made.Add((batch, student,
                new StudentStatusHistory
                {
                    Student = student, NewStatus = status.Status, EffectiveDate = status.Since ?? joined ?? student.AdmissionDate, ApprovalRecordId = orderId,
                    SuspendedUntil = status.SuspendedUntil, ReturnYear = (short?)status.ReturnYear, ReturnSemester = (byte?)status.ReturnSemester
                },
                new StudentPlacement { Student = student, SectionId = section.Id, Cause = PlacementCause.Migration, StartDate = joined ?? student.AdmissionDate }));
        }

        return async import =>
        {
            foreach (var batch in made.Select(m => m.Batch).Distinct())
                batches.Update(batch);
            foreach (var (_, student, status, placement) in made)
            {
                student.ImportBatch = import;
                await students.AddAsync(student, cancellationToken);
                await statuses.AddAsync(status, cancellationToken);
                await placements.AddAsync(placement, cancellationToken);
                await ledgers.AddAsync(new LedgerAccount { Student = student }, cancellationToken); // FR-FIN-09
            }
        };
    }

    public async Task<IReadOnlyList<ImportedGroupDto>> FindImportedAsync(int importBatchId, CancellationToken cancellationToken)
    {
        var found = await students.Query().AsNoTracking().Where(s => s.ImportBatchId == importBatchId)
            .GroupBy(s => new { s.Section.Batch.Program.Code, s.Section.Batch.AdmissionYear, s.Section.Name })
            .Select(g => new { g.Key.Code, g.Key.AdmissionYear, g.Key.Name, Count = g.Count() }).ToListAsync(cancellationToken);
        return
        [
            .. found.GroupBy(s => (s.Code, s.AdmissionYear)).OrderBy(g => g.Key.Code, StringComparer.Ordinal).ThenBy(g => g.Key.AdmissionYear)
                .Select(g => new ImportedGroupDto($"{g.Key.Code}, batch of {g.Key.AdmissionYear}", g.Sum(s => s.Count),
                    string.Join("; ", g.OrderBy(s => s.Name, StringComparer.Ordinal).Select(s => $"section {s.Name}: {s.Count}"))))
        ];
    }

    /// <summary>The personal data of the row, with the account.</summary>
    private static Student ReadPerson(ImportRow row, string id, DateOnly today)
    {
        var name = Text(row, English, 200) ?? "";
        var email = row.Text(Email);
        var mobile = row.Text(Mobile);
        var guardianMobile = row.Text(GuardianMobile);
        if (email is not null)
            row.Check(Email, ContactFormat.FindEmailProblem(email));
        if (mobile is not null)
            row.Check(Mobile, ContactFormat.FindMobileProblem(mobile) ?? StudentImportRule.FindLostZeroProblem(mobile));
        if (guardianMobile is not null)
            row.Check(GuardianMobile, ContactFormat.FindMobileProblem(guardianMobile) ?? StudentImportRule.FindLostZeroProblem(guardianMobile));
        var blood = row.Text(Blood)?.ToUpperInvariant();
        if (blood is not null)
            row.Check(Blood, BloodGroups.FindProblem(blood));
        var born = row.Date(Born);
        var admitted = row.Date(Admitted);
        if (born is not null)
            row.Check(Born, born >= (admitted ?? today) ? "The date of birth must be before the admission. Correct it." : null);
        return new Student
        {
            StudentId = id,
            UserAccount = new UserAccount
            {
                UserName = id, DisplayName = name, Email = email, MobileNumber = mobile, Status = UserAccountStatus.Active, SecurityStamp = Guid.NewGuid()
            },
            EarlierReadmissions = 0,
            NameEnglish = name,
            NameBangla = Text(row, Bangla, 200),
            FatherName = Text(row, Father, 200) ?? "",
            MotherName = Text(row, Mother, 200) ?? "",
            DateOfBirth = born ?? default,
            Gender = row.OneOf<Gender>(GenderName) ?? default,
            AdmissionDate = admitted ?? default,
            Nationality = Text(row, Nationality, 50) ?? "Bangladeshi",
            BloodGroup = blood,
            PresentAddress = Text(row, Present, 500),
            PermanentAddress = Text(row, Permanent, 500),
            GuardianName = Text(row, Guardian, 200),
            GuardianRelation = Text(row, Relation, 50),
            GuardianMobile = guardianMobile
        };
    }

    private static string? Text(ImportRow row, string column, int max)
    {
        var text = row.Text(column);
        if (text?.Length > max)
            row.Refuse(column, $"This text has at most {max} characters. Shorten it.");
        return text;
    }

    private async Task<(int? Id, string? Problem)> FindOrderAsync(string reference, int departmentId, CancellationToken cancellationToken)
    {
        try
        {
            return (await approvals.RequireAsync(reference, ApprovalTypeCodes.StudentStatusChange, departmentId, cancellationToken: cancellationToken), null);
        }
        catch (BusinessRuleException problem)
        {
            return (null, problem.Message);
        }
    }
}
